using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.Cash;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Tax;

namespace Orphac.Athera.IntegrationTests;

public sealed class S19ControlledManualJournalsPostgresTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record S19World(
        Guid TenantAId,
        Guid EntityA1Id,
        Guid EntityA2Id,
        Guid TenantBId,
        Guid EntityB1Id,
        Guid PreparerId,
        string PreparerEmail,
        Guid ApproverId,
        string ApproverEmail,
        string ForeignEmail,
        Guid CashAccountId,
        Guid EquityAccountId,
        Guid ControlFlagAccountId,
        Guid ControlMappedAccountId,
        Guid PeriodNovId,
        Guid PeriodDecId,
        string Password);

    [Fact]
    public async Task S38_ActiveTaxCodeSnapshotCannotBeRewrittenByRuntimeRole()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var taxCodeId = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            db.TaxCodes.Add(TaxCode.Create(taxCodeId, world.TenantAId, world.EntityA1Id,
                "TEST-IMMUTABLE", "Synthetic test", TaxFamilies.Ppn, TaxDirections.Input,
                TaxTreatmentClasses.StandardTaxable, 1m, 1, 1, false, false, null,
                new DateOnly(2026, 1, 1), null, TaxReviewStatuses.UnreviewedConfigurable,
                "Test fixture only", DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }

        await using var connection = new NpgsqlConnection(fx.RuntimeConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await SetTenantContextAsync(connection, transaction, world.TenantAId);
        await using var edit = new NpgsqlCommand("""
            UPDATE tax.tax_codes SET nominal_rate_percent = 2
            WHERE tenant_id = @tenant AND legal_entity_id = @entity AND tax_code_id = @id
            """, connection, transaction);
        edit.Parameters.AddWithValue("tenant", world.TenantAId);
        edit.Parameters.AddWithValue("entity", world.EntityA1Id);
        edit.Parameters.AddWithValue("id", taxCodeId);
        var blocked = await Assert.ThrowsAsync<PostgresException>(() => edit.ExecuteNonQueryAsync());
        Assert.Contains("tax_code_snapshot_immutable", blocked.MessageText);
    }

    [Fact]
    public async Task S38_M43RoundTripRetainsForcedTaxAndJournalRls()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        await using var db = fx.CreateMigratorDbContext();
        await db.Database.MigrateAsync("20261202095619_M42_MultiBook");
        await db.Database.MigrateAsync();
        await using var connection = new NpgsqlConnection(fx.RuntimeConnectionString);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand("""
            SELECT current_user = 'athera_app'
                AND NOT (SELECT rolbypassrls OR rolsuper FROM pg_roles WHERE rolname = current_user)
                AND (SELECT relrowsecurity AND relforcerowsecurity
                    FROM pg_class WHERE oid = 'tax.tax_codes'::regclass)
                AND (SELECT relrowsecurity AND relforcerowsecurity
                    FROM pg_class WHERE oid = 'gl.journal_entries'::regclass)
                AND EXISTS (SELECT 1 FROM pg_trigger WHERE tgrelid = 'gl.journal_entries'::regclass
                    AND tgname = 'trg_enforce_manual_tax_account_restriction' AND tgenabled = 'O');
            """, connection);
        Assert.True((bool)(await cmd.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task S19_API_01_PrepareStepUpApproveAndRemovedDirectRoutes()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, world.PreparerEmail, world.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, world.ApproverEmail, world.Password);
        var financeBase = FinanceBase(world);

        var request = StandardRequest("S19-HAPPY-1", world, 125_000m);
        var submit = await preparer.PostAsJsonAsync($"{financeBase}/journal-requests", request);
        Assert.Equal(HttpStatusCode.Created, submit.StatusCode);
        var detail = (await submit.Content.ReadFromJsonAsync<JournalRequestDetailDto>(JsonOptions))!;
        Assert.Equal(JournalRequestStatuses.Pending, detail.Status);
        Assert.True(detail.CanCancel);
        Assert.False(detail.CanDecide);
        Assert.Equal(2, detail.Lines.Count);
        Assert.Equal("S19 Preparer", detail.RequestedByDisplayName);

        var noStepUp = await approver.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{detail.JournalRequestId:D}/decision",
            new DecideJournalRequestRequest("APPROVED", null));
        Assert.Equal(HttpStatusCode.Forbidden, noStepUp.StatusCode);
        Assert.Contains("step_up_required", await noStepUp.Content.ReadAsStringAsync());

        await TestAuthFlow.StepUpWithPasswordAsync(preparer, world.Password);
        var selfApproval = await preparer.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{detail.JournalRequestId:D}/decision",
            new DecideJournalRequestRequest("APPROVED", null));
        Assert.Equal(HttpStatusCode.Forbidden, selfApproval.StatusCode);
        Assert.Contains("four_eyes_violation", await selfApproval.Content.ReadAsStringAsync());

        await TestAuthFlow.StepUpWithPasswordAsync(approver, world.Password);
        var approverView = (await preparer.GetFromJsonAsync<JournalRequestDetailDto>(
            $"{financeBase}/journal-requests/{detail.JournalRequestId:D}", JsonOptions))!;
        Assert.False(approverView.CanDecide); // preparer cannot decide their own request even though they hold approve
        var approverDetail = (await approver.GetFromJsonAsync<JournalRequestDetailDto>(
            $"{financeBase}/journal-requests/{detail.JournalRequestId:D}", JsonOptions))!;
        Assert.True(approverDetail.CanDecide);
        Assert.False(approverDetail.CanCancel);
        Assert.Equal("S19 Preparer", approverDetail.RequestedByDisplayName);

        var decided = await approver.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{detail.JournalRequestId:D}/decision",
            new DecideJournalRequestRequest("APPROVED", null));
        Assert.Equal(HttpStatusCode.OK, decided.StatusCode);
        var approved = (await decided.Content.ReadFromJsonAsync<JournalRequestDetailDto>(JsonOptions))!;
        Assert.Equal(JournalRequestStatuses.Approved, approved.Status);
        Assert.NotNull(approved.PostedJournalId);
        Assert.Equal("JRN-2026-11-00001", approved.PostedJournalNumber);
        Assert.Equal("S19 Preparer", approved.RequestedByDisplayName);
        Assert.Equal("S19 Approver", approved.DecidedByDisplayName);

        var list = (await approver.GetFromJsonAsync<PagedJournalRequestsResponse>(
            $"{financeBase}/journal-requests?status=APPROVED", JsonOptions))!;
        var listItem = Assert.Single(list.Items, item => item.JournalRequestId == detail.JournalRequestId);
        Assert.Equal("S19 Preparer", listItem.RequestedByDisplayName);
        Assert.Equal("S19 Approver", listItem.DecidedByDisplayName);

        var journal = (await approver.GetFromJsonAsync<JournalDetailDto>(
            $"{financeBase}/journals/{approved.PostedJournalId!.Value:D}", JsonOptions))!;
        Assert.Equal(GlSourceModules.Manual, journal.SourceModule);
        Assert.Equal("MANUAL_JOURNAL", journal.SourceDocumentType);
        Assert.Equal("S19-HAPPY-1", journal.SourceDocumentId);
        Assert.Equal($"jrq:{detail.JournalRequestId:N}", journal.SourceEventKey);
        Assert.Equal(125_000m, journal.TotalDebit);

        var replay = await preparer.PostAsJsonAsync($"{financeBase}/journal-requests", request);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        var conflict = await preparer.PostAsJsonAsync($"{financeBase}/journal-requests", request with
        {
            Lines =
            [
                new JournalLineInputDto(world.CashAccountId, "Changed", 126_000m, 0m, null, null, null),
                new JournalLineInputDto(world.EquityAccountId, "Changed", 0m, 126_000m, null, null, null)
            ]
        });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Contains("journal_request_reference_conflict", await conflict.Content.ReadAsStringAsync());

        var oldPost = await preparer.PostAsJsonAsync($"{financeBase}/journals", new { });
        Assert.Equal(HttpStatusCode.MethodNotAllowed, oldPost.StatusCode); // GET /journals remains; the removed POST must not exist
        var oldReverse = await preparer.PostAsJsonAsync($"{financeBase}/journals/{journal.JournalId:D}/reverse", new { });
        Assert.Equal(HttpStatusCode.NotFound, oldReverse.StatusCode);

        await using var db = fx.CreateMigratorDbContext();
        Assert.True(await db.AuditEvents.AnyAsync(a =>
            a.TenantId == world.TenantAId && a.EventType == "GL_JOURNAL_REQUEST_SUBMITTED" && a.SubjectId == detail.JournalRequestId.ToString("D")));
        Assert.True(await db.AuditEvents.AnyAsync(a =>
            a.TenantId == world.TenantAId && a.EventType == "GL_JOURNAL_REQUEST_APPROVED" && a.SubjectId == detail.JournalRequestId.ToString("D")));
    }

    [Fact]
    public async Task S38_TaxMappedAndCodeSpecificAccountsDenyStandardManualJournals()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var now = DateTimeOffset.UtcNow;
        var taxMapped = Guid.NewGuid();
        var codeMapped = Guid.NewGuid();
        await using (var db = fx.CreateMigratorDbContext())
        {
            var control = GlAccount.Create(taxMapped, world.TenantAId, world.EntityA1Id, "1185", "Tax control mapping", GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now);
            db.GlAccounts.AddRange(control,
                GlAccount.Create(codeMapped, world.TenantAId, world.EntityA1Id, "1186", "Tax code account", GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now));
            db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, GlMappingPurposes.PpnInputTax, control, "S38", world.PreparerId, now));
            db.TaxCodes.Add(TaxCode.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, "TEST-PPN", "Synthetic test", TaxFamilies.Ppn, TaxDirections.Input,
                TaxTreatmentClasses.StandardTaxable, 1m, 1, 1, false, false, codeMapped, new DateOnly(2026, 1, 1), null,
                TaxReviewStatuses.UnreviewedConfigurable, null, now));
            var proposal = TaxCode.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id, "TEST-PENDING", "Unapproved proposal", TaxFamilies.Ppn, TaxDirections.Input,
                TaxTreatmentClasses.StandardTaxable, 1m, 1, 1, false, false, world.CashAccountId, new DateOnly(2026, 1, 1), null,
                TaxReviewStatuses.UnreviewedConfigurable, null, now);
            proposal.Propose(world.PreparerId, null);
            db.TaxCodes.Add(proposal);
            await db.SaveChangesAsync();
        }

        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, world.PreparerEmail, world.Password);
        var finance = FinanceBase(world);
        using var allowed = await preparer.PostAsJsonAsync($"{finance}/journal-requests", StandardRequest("S38-PENDING-TAX", world, 50m));
        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
        foreach (var account in new[] { taxMapped, codeMapped })
        {
            var request = new SubmitJournalRequestRequest($"S38-{account:N}", new DateOnly(2026, 11, 10), "IDR", "Manual tax attempt",
                [new(account, null, 50m, 0m, null, null, null), new(world.EquityAccountId, null, 0m, 50m, null, null, null)], null);
            using var response = await preparer.PostAsJsonAsync($"{finance}/journal-requests", request);
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains("control_account_manual_posting_blocked", await response.Content.ReadAsStringAsync());
        }

        await using var connection = new NpgsqlConnection(fx.RuntimeConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await SetTenantContextAsync(connection, transaction, world.TenantAId);
        await using var insert = new NpgsqlCommand("""
            INSERT INTO gl.journal_entries (
                journal_id, tenant_id, legal_entity_id, period_id, journal_number, entry_kind, posting_date, currency_code,
                description, source_module, source_document_type, source_document_id, source_event_key, payload_hash,
                total_debit, total_credit, line_count, posted_by_user_id, posted_at_utc)
            VALUES (@journal, @tenant, @entity, @period, 'TAX-BYPASS', 'STANDARD', '2026-11-10', 'IDR',
                'Raw tax journal', 'GL_MANUAL', 'MANUAL_JOURNAL', 'tax-bypass', 'tax:bypass', 'hash', 50, 50, 2, @actor, now());
            INSERT INTO gl.journal_lines (line_id, tenant_id, legal_entity_id, journal_id, line_number, account_id, debit_amount, credit_amount)
            VALUES (gen_random_uuid(), @tenant, @entity, @journal, 1, @tax, 50, 0),
                (gen_random_uuid(), @tenant, @entity, @journal, 2, @offset, 0, 50);
            """, connection, transaction);
        insert.Parameters.AddWithValue("journal", Guid.NewGuid());
        insert.Parameters.AddWithValue("tenant", world.TenantAId);
        insert.Parameters.AddWithValue("entity", world.EntityA1Id);
        insert.Parameters.AddWithValue("period", world.PeriodNovId);
        insert.Parameters.AddWithValue("actor", world.PreparerId);
        insert.Parameters.AddWithValue("tax", codeMapped);
        insert.Parameters.AddWithValue("offset", world.EquityAccountId);
        await insert.ExecuteNonQueryAsync();
        await using var enforce = new NpgsqlCommand("SET CONSTRAINTS gl.trg_enforce_manual_tax_account_restriction IMMEDIATE", connection, transaction);
        var blocked = await Assert.ThrowsAsync<PostgresException>(() => enforce.ExecuteNonQueryAsync());
        Assert.Contains("control_account_manual_posting_blocked", blocked.MessageText);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task S40_PG_BankAccountsRejectStandardManualJournals(bool clearing)
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        var operatingId = Guid.NewGuid();
        var clearingId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await using (var db = fx.CreateMigratorDbContext())
        {
            db.GlAccounts.AddRange(
                GlAccount.Create(operatingId, world.TenantAId, world.EntityA1Id, "1187", "Bank operating",
                    GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now),
                GlAccount.Create(clearingId, world.TenantAId, world.EntityA1Id, "1188", "Bank clearing",
                    GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now));
            db.BankAccounts.Add(BankAccount.Create(Guid.NewGuid(), world.TenantAId, world.EntityA1Id,
                "S40", "Test bank", null, "123456", "Test holder", "IDR", operatingId, clearingId, world.PreparerId, now));
            await db.SaveChangesAsync();
        }

        var bankAccountId = clearing ? clearingId : operatingId;
        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, world.PreparerEmail, world.Password);
        using var response = await preparer.PostAsJsonAsync($"{FinanceBase(world)}/journal-requests",
            new SubmitJournalRequestRequest("S40-BANK", new DateOnly(2026, 11, 10), "IDR", "Manual bank journal",
                [new(bankAccountId, null, 50m, 0m, null, null, null), new(world.EquityAccountId, null, 0m, 50m, null, null, null)], null));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("control_account_manual_posting_blocked", await response.Content.ReadAsStringAsync());

        await using var connection = new NpgsqlConnection(fx.RuntimeConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await SetTenantContextAsync(connection, transaction, world.TenantAId);
        await using var insert = new NpgsqlCommand("""
            INSERT INTO gl.journal_entries (
                journal_id, tenant_id, legal_entity_id, period_id, journal_number, entry_kind, posting_date, currency_code,
                description, source_module, source_document_type, source_document_id, source_event_key, payload_hash,
                total_debit, total_credit, line_count, posted_by_user_id, posted_at_utc)
            VALUES (@journal, @tenant, @entity, @period, 'BANK-TEST', 'STANDARD', '2026-11-10', 'IDR',
                'Manual bank journal', 'GL_MANUAL', 'MANUAL_JOURNAL', 'bank-test', 'bank:test', 'hash', 50, 50, 2, @actor, now());
            INSERT INTO gl.journal_lines (line_id, tenant_id, legal_entity_id, journal_id, line_number, account_id, debit_amount, credit_amount)
            VALUES (gen_random_uuid(), @tenant, @entity, @journal, 1, @bank, 50, 0),
                (gen_random_uuid(), @tenant, @entity, @journal, 2, @offset, 0, 50);
            """, connection, transaction);
        insert.Parameters.AddWithValue("journal", Guid.NewGuid());
        insert.Parameters.AddWithValue("tenant", world.TenantAId);
        insert.Parameters.AddWithValue("entity", world.EntityA1Id);
        insert.Parameters.AddWithValue("period", world.PeriodNovId);
        insert.Parameters.AddWithValue("actor", world.PreparerId);
        insert.Parameters.AddWithValue("bank", bankAccountId);
        insert.Parameters.AddWithValue("offset", world.EquityAccountId);
        await insert.ExecuteNonQueryAsync();
        await using var enforce = new NpgsqlCommand("SET CONSTRAINTS gl.trg_enforce_manual_bank_account_restriction IMMEDIATE", connection, transaction);
        var blocked = await Assert.ThrowsAsync<PostgresException>(() => enforce.ExecuteNonQueryAsync());
        Assert.Contains("control_account_manual_posting_blocked", blocked.MessageText);
    }

    [Fact]
    public async Task S19_API_02_ControlAccountsAndRawSqlManualJournalAreBlocked()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, world.PreparerEmail, world.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, world.ApproverEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, world.Password);
        var financeBase = FinanceBase(world);

        foreach (var (name, accountId) in new[]
        {
            ("flag", world.ControlFlagAccountId),
            ("mapping", world.ControlMappedAccountId)
        })
        {
            var response = await preparer.PostAsJsonAsync($"{financeBase}/journal-requests", new SubmitJournalRequestRequest(
                $"S19-CTRL-{name}",
                new DateOnly(2026, 11, 10),
                "IDR",
                $"Control account {name}",
                [
                    new JournalLineInputDto(accountId, "Blocked control debit", 50_000m, 0m, null, null, null),
                    new JournalLineInputDto(world.EquityAccountId, "Credit", 0m, 50_000m, null, null, null)
                ],
                null));
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains("control_account_manual_posting_blocked", await response.Content.ReadAsStringAsync());
        }

        var approvedJournal = await ManualJournalTestFlow.SubmitAndApproveAsync(
            preparer,
            approver,
            financeBase,
            StandardRequest("S19-SQL-GUARD-SRC", world, 10_000m));

        await using var conn = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await SetTenantContextAsync(conn, tx, world.TenantAId);

        var rogueId = Guid.NewGuid();
        await using (var insert = conn.CreateCommand())
        {
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT INTO gl.journal_entries (
                    journal_id, tenant_id, legal_entity_id, period_id, journal_number, entry_kind,
                    posting_date, currency_code, description, source_module, source_document_type,
                    source_document_id, source_event_key, payload_hash, total_debit, total_credit,
                    line_count, posted_by_user_id, posted_at_utc)
                VALUES (
                    @jid, @tid, @eid, @pid, 'JRN-ROGUE-MANUAL', 'STANDARD',
                    '2026-11-18', 'IDR', 'Raw manual journal bypass', 'GL_MANUAL', 'MANUAL_JOURNAL',
                    'raw-manual', 'raw:manual', 'hash', 1000, 1000, 2, @uid, now());
                INSERT INTO gl.journal_lines (
                    line_id, tenant_id, legal_entity_id, journal_id, line_number, account_id, debit_amount, credit_amount)
                VALUES
                    (gen_random_uuid(), @tid, @eid, @jid, 1, @cash, 1000, 0),
                    (gen_random_uuid(), @tid, @eid, @jid, 2, @equity, 0, 1000);
                """;
            insert.Parameters.AddWithValue("jid", rogueId);
            insert.Parameters.AddWithValue("tid", world.TenantAId);
            insert.Parameters.AddWithValue("eid", world.EntityA1Id);
            insert.Parameters.AddWithValue("pid", world.PeriodNovId);
            insert.Parameters.AddWithValue("uid", world.PreparerId);
            insert.Parameters.AddWithValue("cash", world.CashAccountId);
            insert.Parameters.AddWithValue("equity", world.EquityAccountId);
            await insert.ExecuteNonQueryAsync();
        }

        var commitEx = await Assert.ThrowsAsync<PostgresException>(() => tx.CommitAsync());
        Assert.Contains("gl_manual_journal_request_required", commitEx.MessageText);

        await using var conn2 = new NpgsqlConnection(fx.RuntimeConnectionString);
        await conn2.OpenAsync();
        await using var tx2 = await conn2.BeginTransactionAsync();
        await SetTenantContextAsync(conn2, tx2, world.TenantAId);
        await using var tamper = conn2.CreateCommand();
        tamper.Transaction = tx2;
        tamper.CommandText = """
            UPDATE gl.journal_requests
            SET decision_reason = 'tampered'
            WHERE tenant_id = @tid AND legal_entity_id = @eid AND posted_journal_id = @jid;
            """;
        tamper.Parameters.AddWithValue("tid", world.TenantAId);
        tamper.Parameters.AddWithValue("eid", world.EntityA1Id);
        tamper.Parameters.AddWithValue("jid", approvedJournal.JournalId);
        var tamperEx = await Assert.ThrowsAsync<PostgresException>(() => tamper.ExecuteNonQueryAsync());
        Assert.Contains("gl_journal_request_decided_immutable", tamperEx.MessageText);
    }

    [Fact]
    public async Task S19_API_03_ManualReversalFlowAndSubledgerOrDoubleReversalBlocks()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, world.PreparerEmail, world.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, world.ApproverEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, world.Password);
        var financeBase = FinanceBase(world);

        var original = await ManualJournalTestFlow.SubmitAndApproveAsync(
            preparer,
            approver,
            financeBase,
            StandardRequest("S19-REV-SRC", world, 77_000m));

        var reversalSubmit = await preparer.PostAsJsonAsync(
            $"{financeBase}/journals/{original.JournalId:D}/reversal-requests",
            new SubmitJournalReversalRequest(new DateOnly(2026, 11, 20), "Wrong operational capital amount"));
        Assert.Equal(HttpStatusCode.Created, reversalSubmit.StatusCode);
        var reversalRequest = (await reversalSubmit.Content.ReadFromJsonAsync<JournalRequestDetailDto>(JsonOptions))!;
        Assert.Equal(JournalRequestKinds.Reversal, reversalRequest.Kind);
        Assert.Equal(original.JournalId, reversalRequest.ReversalOfJournalId);

        var duplicatePending = await preparer.PostAsJsonAsync(
            $"{financeBase}/journals/{original.JournalId:D}/reversal-requests",
            new SubmitJournalReversalRequest(new DateOnly(2026, 11, 20), "Duplicate"));
        Assert.Equal(HttpStatusCode.Conflict, duplicatePending.StatusCode);
        Assert.Contains("journal_reversal_request_pending", await duplicatePending.Content.ReadAsStringAsync());

        var approvedReversal = await ManualJournalTestFlow.ApproveAsync(approver, financeBase, reversalRequest.JournalRequestId);
        Assert.Equal(JournalEntryKinds.Reversal, approvedReversal.EntryKind);
        Assert.Equal(original.JournalId, approvedReversal.ReversalOfJournalId);
        Assert.Equal(GlSourceModules.Reversal, approvedReversal.SourceModule);
        Assert.Equal(original.TotalDebit, approvedReversal.TotalDebit);
        Assert.Equal(77_000m, approvedReversal.Lines.Single(l => l.AccountId == world.CashAccountId).CreditAmount);

        var doubleReverse = await preparer.PostAsJsonAsync(
            $"{financeBase}/journals/{original.JournalId:D}/reversal-requests",
            new SubmitJournalReversalRequest(new DateOnly(2026, 11, 21), "Second reversal"));
        Assert.Equal(HttpStatusCode.Conflict, doubleReverse.StatusCode);
        Assert.Contains("journal_already_reversed", await doubleReverse.Content.ReadAsStringAsync());

        Guid subledgerJournalId;
        await using (var db = fx.CreateMigratorDbContext())
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var outcome = await GlPostingKernel.PostJournalAsync(
                db,
                new GlPostJournalCommand(
                    world.TenantAId,
                    world.EntityA1Id,
                    "IDR",
                    new DateOnly(2026, 11, 21),
                    "IDR",
                    "Owning subledger journal",
                    "AP",
                    "SUPPLIER_BILL",
                    "S19-AP-1",
                    "ap:s19:1",
                    [
                        new GlJournalLineInput(world.CashAccountId, "Dr", 15_000m, 0m),
                        new GlJournalLineInput(world.EquityAccountId, "Cr", 0m, 15_000m)
                    ],
                    world.PreparerId,
                    DateTimeOffset.UtcNow),
                CancellationToken.None);
            Assert.True(outcome.Succeeded);
            subledgerJournalId = outcome.Journal!.JournalId;
            await tx.CommitAsync();
        }

        var subledgerReverse = await preparer.PostAsJsonAsync(
            $"{financeBase}/journals/{subledgerJournalId:D}/reversal-requests",
            new SubmitJournalReversalRequest(new DateOnly(2026, 11, 21), "Must stay in owning submodule"));
        Assert.Equal(HttpStatusCode.Conflict, subledgerReverse.StatusCode);
        Assert.Contains("subledger_journal_reversal_blocked", await subledgerReverse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task S19_API_04_AutoReversalPostsAtomicallyOrLeavesRequestPendingWhenNextPeriodClosed()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, world.PreparerEmail, world.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, world.ApproverEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, world.Password);
        var financeBase = FinanceBase(world);

        var successRequest = StandardRequest("S19-AUTO-OK", world, 44_000m) with { AutoReverseOn = new DateOnly(2026, 12, 1) };
        var successDetail = await ManualJournalTestFlow.SubmitAndApproveAsync(preparer, approver, financeBase, successRequest);
        await using (var db = fx.CreateMigratorDbContext())
        {
            var request = await db.JournalRequests.SingleAsync(r => r.Reference == "S19-AUTO-OK");
            Assert.NotNull(request.AutoReversalJournalId);
            var reversal = await db.JournalEntries.SingleAsync(j => j.JournalId == request.AutoReversalJournalId.Value);
            Assert.Equal(JournalEntryKinds.Reversal, reversal.EntryKind);
            Assert.Equal(successDetail.JournalId, reversal.ReversalOfJournalId);
            Assert.Equal(new DateOnly(2026, 12, 1), reversal.PostingDate);
        }

        // Test setup: December closed while November stays open (the S21 ordered-close gate would refuse this via the API).
        await PeriodTestFlow.SetStatusAsync(fx, world.PeriodDecId, FinancialPeriodStatuses.Closed);

        var submitFail = await ManualJournalTestFlow.SubmitAsync(
            preparer,
            financeBase,
            StandardRequest("S19-AUTO-FAIL", world, 22_000m) with { AutoReverseOn = new DateOnly(2026, 12, 2) });
        var decisionFail = await approver.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{submitFail.JournalRequestId:D}/decision",
            new DecideJournalRequestRequest("APPROVED", null));
        Assert.Equal(HttpStatusCode.Conflict, decisionFail.StatusCode);

        await using (var db = fx.CreateMigratorDbContext())
        {
            var request = await db.JournalRequests.SingleAsync(r => r.JournalRequestId == submitFail.JournalRequestId);
            Assert.Equal(JournalRequestStatuses.Pending, request.Status);
            Assert.Null(request.PostedJournalId);
            Assert.False(await db.JournalEntries.AnyAsync(j => j.SourceEventKey == $"jrq:{submitFail.JournalRequestId:N}"));
        }
    }

    [Fact]
    public async Task S19_API_05_ConcurrencyRejectCancelScopeAndClosedPeriodGuards()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var world = await SeedWorldAsync(fx);
        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, world.PreparerEmail, world.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, world.ApproverEmail, world.Password);
        using var foreign = await TestAuthFlow.SignInAsync(factory, world.ForeignEmail, world.Password);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, world.Password);
        var financeBase = FinanceBase(world);

        var concurrent = await ManualJournalTestFlow.SubmitAsync(preparer, financeBase, StandardRequest("S19-CONCUR", world, 31_000m));
        var approvals = await Task.WhenAll(
            approver.PostAsJsonAsync($"{financeBase}/journal-requests/{concurrent.JournalRequestId:D}/decision", new DecideJournalRequestRequest("APPROVED", null)),
            approver.PostAsJsonAsync($"{financeBase}/journal-requests/{concurrent.JournalRequestId:D}/decision", new DecideJournalRequestRequest("APPROVED", null)));
        Assert.Equal(1, approvals.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, approvals.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        await using (var db = fx.CreateMigratorDbContext())
        {
            Assert.Equal(1, await db.JournalEntries.CountAsync(j => j.SourceEventKey == $"jrq:{concurrent.JournalRequestId:N}"));
        }

        var rejectMe = await ManualJournalTestFlow.SubmitAsync(preparer, financeBase, StandardRequest("S19-REJECT", world, 12_000m));
        var missingReason = await approver.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{rejectMe.JournalRequestId:D}/decision",
            new DecideJournalRequestRequest("REJECTED", null));
        Assert.Equal(HttpStatusCode.BadRequest, missingReason.StatusCode);
        var rejected = await approver.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{rejectMe.JournalRequestId:D}/decision",
            new DecideJournalRequestRequest("REJECTED", "Incorrect expense account"));
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var rejectedDto = (await rejected.Content.ReadFromJsonAsync<JournalRequestDetailDto>(JsonOptions))!;
        Assert.Equal(JournalRequestStatuses.Rejected, rejectedDto.Status);
        Assert.Null(rejectedDto.PostedJournalId);

        var cancelMe = await ManualJournalTestFlow.SubmitAsync(preparer, financeBase, StandardRequest("S19-CANCEL", world, 13_000m));
        var nonOwnerCancel = await approver.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{cancelMe.JournalRequestId:D}/cancel", new { });
        Assert.Equal(HttpStatusCode.Forbidden, nonOwnerCancel.StatusCode);
        var ownerCancel = await preparer.PostAsJsonAsync(
            $"{financeBase}/journal-requests/{cancelMe.JournalRequestId:D}/cancel", new { });
        Assert.Equal(HttpStatusCode.OK, ownerCancel.StatusCode);
        var cancelledDto = (await ownerCancel.Content.ReadFromJsonAsync<JournalRequestDetailDto>(JsonOptions))!;
        Assert.Equal(JournalRequestStatuses.Cancelled, cancelledDto.Status);

        var foreignTenant = await foreign.GetAsync($"{financeBase}/journal-requests");
        Assert.True(foreignTenant.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);
        var foreignEntity = await preparer.GetAsync($"/api/workspaces/{world.TenantAId:D}/entities/{world.EntityA2Id:D}/finance/journal-requests");
        Assert.True(foreignEntity.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);

        await PeriodTestFlow.SetStatusAsync(fx, world.PeriodNovId, FinancialPeriodStatuses.Closed);
        var closedSubmit = await preparer.PostAsJsonAsync(
            $"{financeBase}/journal-requests", StandardRequest("S19-CLOSED", world, 1_000m));
        Assert.Equal(HttpStatusCode.Conflict, closedSubmit.StatusCode);
        Assert.Contains("period_closed", await closedSubmit.Content.ReadAsStringAsync());
    }

    private static SubmitJournalRequestRequest StandardRequest(string reference, S19World world, decimal amount) =>
        new(
            reference,
            new DateOnly(2026, 11, 10),
            "IDR",
            $"Controlled journal {reference}",
            [
                new JournalLineInputDto(world.CashAccountId, "Cash side", amount, 0m, null, null, null),
                new JournalLineInputDto(world.EquityAccountId, "Equity side", 0m, amount, null, null, null)
            ],
            null);

    private static string FinanceBase(S19World world) =>
        $"/api/workspaces/{world.TenantAId:D}/entities/{world.EntityA1Id:D}/finance";

    private static async Task SetTenantContextAsync(NpgsqlConnection conn, NpgsqlTransaction tx, Guid tenantId)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT set_config('app.tenant_id', @tid, true);";
        cmd.Parameters.AddWithValue("tid", tenantId.ToString("D"));
        await cmd.ExecuteScalarAsync();
    }

    private static async Task<S19World> SeedWorldAsync(PostgresTestDatabaseFixture fx)
    {
        const string password = "Pass!word1234";
        var (preparerId, preparerEmail, _) = await fx.CreateTestUserAsync("preparer.s19@test.local", "S19 Preparer", password);
        var (approverId, approverEmail, _) = await fx.CreateTestUserAsync("approver.s19@test.local", "S19 Approver", password);
        var (foreignId, foreignEmail, _) = await fx.CreateTestUserAsync("foreign.s19@test.local", "S19 Foreign", password);

        var now = DateTimeOffset.UtcNow.AddMinutes(-5);
        var tenantAId = Guid.NewGuid();
        var entityA1Id = Guid.NewGuid();
        var entityA2Id = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var entityB1Id = Guid.NewGuid();

        await using var db = fx.CreateMigratorDbContext();
        db.Tenants.AddRange(
            Tenant.Create(tenantAId, "S19A", "PT S19 Alpha", now),
            Tenant.Create(tenantBId, "S19B", "PT S19 Beta", now));
        db.LegalEntities.AddRange(
            LegalEntity.Create(entityA1Id, tenantAId, "S19A-1", "PT S19 Alpha One", "01.111.111.1-011.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityA2Id, tenantAId, "S19A-2", "PT S19 Alpha Two", "01.111.111.1-012.000", "IDR", "ID", "Asia/Jakarta", now),
            LegalEntity.Create(entityB1Id, tenantBId, "S19B-1", "PT S19 Beta One", "02.222.222.2-421.000", "IDR", "ID", "Asia/Jakarta", now));
        db.TenantMemberships.AddRange(
            TenantMembership.Create(Guid.NewGuid(), tenantAId, preparerId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantAId, approverId, now),
            TenantMembership.Create(Guid.NewGuid(), tenantBId, foreignId, now));

        foreach (var p in new[]
        {
            PermissionCodes.WorkspaceView,
            PermissionCodes.FinanceRead,
            PermissionCodes.FinanceConfigManage,
            PermissionCodes.FinanceJournalPost,
            PermissionCodes.FinanceJournalApprove
        })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, preparerId, p, now, null, now));
        }

        foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalApprove })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantAId, entityA1Id, approverId, p, now, null, now));
        }

        foreach (var p in new[] { PermissionCodes.WorkspaceView, PermissionCodes.FinanceRead, PermissionCodes.FinanceJournalPost })
        {
            db.EntityAccessGrants.Add(EntityAccessGrant.Create(Guid.NewGuid(), tenantBId, entityB1Id, foreignId, p, now, null, now));
        }

        var cash = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "1110", "Kas S19", GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now);
        var equity = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "3100", "Modal S19", GlAccountTypes.Equity, GlAccountCategories.EquityCapital, null, true, false, now);
        var controlFlag = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "1120", "Piutang Kontrol", GlAccountTypes.Asset, GlAccountCategories.AccountsReceivable, null, true, true, now);
        var controlMapped = GlAccount.Create(Guid.NewGuid(), tenantAId, entityA1Id, "1300", "Persediaan Kontrol", GlAccountTypes.Asset, GlAccountCategories.InventoryAsset, null, true, false, now);
        db.GlAccounts.AddRange(cash, equity, controlFlag, controlMapped);
        db.AccountMappings.Add(AccountMapping.Create(Guid.NewGuid(), tenantAId, entityA1Id, GlMappingPurposes.InventoryAsset, controlMapped, "S19 mapped control", preparerId, now));

        var novId = Guid.NewGuid();
        var decId = Guid.NewGuid();
        db.FinancialPeriods.AddRange(
            FinancialPeriod.Create(novId, tenantAId, entityA1Id, "2026-11", 2026, 11, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), FinancialPeriodStatuses.Open, now),
            FinancialPeriod.Create(decId, tenantAId, entityA1Id, "2026-12", 2026, 12, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), FinancialPeriodStatuses.Open, now));
        await db.SaveChangesAsync();

        return new S19World(
            tenantAId,
            entityA1Id,
            entityA2Id,
            tenantBId,
            entityB1Id,
            preparerId,
            preparerEmail,
            approverId,
            approverEmail,
            foreignEmail,
            cash.AccountId,
            equity.AccountId,
            controlFlag.AccountId,
            controlMapped.AccountId,
            novId,
            decId,
            password);
    }
}
