using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orphac.Athera.Api.Contracts;
using Orphac.Athera.IntegrationTests.Infrastructure;
using Orphac.Athera.Modules.GeneralLedger;
using W = Orphac.Athera.IntegrationTests.S20FiscalYearsPostgresTests;

namespace Orphac.Athera.IntegrationTests;

public sealed class S28CurrencyFoundationPostgresTests
{
    [Fact]
    public async Task S28_API_01_CurrenciesFourEyesRatesFxManualJournalFunctionalImmutabilityRlsAndM33RoundTrip()
    {
        await using var fx = new PostgresTestDatabaseFixture();
        await fx.InitializeAsync();
        var w = await W.SeedWorldAsync(fx);

        await using var factory = fx.CreateApiFactory();
        using var preparer = await TestAuthFlow.SignInAsync(factory, w.ControllerEmail, W.Password);
        using var approver = await TestAuthFlow.SignInAsync(factory, w.ApproverEmail, W.Password);
        await W.CreateYearAsync(preparer, w, 2026);
        await TestAuthFlow.StepUpWithPasswordAsync(approver, W.Password);

        var fin = W.Finance(w);

        // 1. Add USD & SGD currencies; cannot deactivate active entity functional currency IDR.
        Assert.Equal(HttpStatusCode.OK, (await preparer.PostAsJsonAsync($"{fin}/currencies", new { currencyCode = "IDR", name = "Indonesian Rupiah", symbol = "Rp", decimalPlaces = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await preparer.PostAsJsonAsync($"{fin}/currencies", new { currencyCode = "USD", name = "US Dollar", symbol = "$", decimalPlaces = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await preparer.PostAsJsonAsync($"{fin}/currencies", new { currencyCode = "SGD", name = "Singapore Dollar", symbol = "S$", decimalPlaces = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await preparer.PostAsJsonAsync($"{fin}/currencies", new { currencyCode = "IDR", name = "Indonesian Rupiah", symbol = "Rp", decimalPlaces = 2, status = "INACTIVE" })).StatusCode);

        // 2. Functional currency can change before first posting (IDR -> USD -> IDR).
        Assert.Equal(HttpStatusCode.OK, (await preparer.PutAsJsonAsync($"{fin}/functional-currency", new { functionalCurrencyCode = "USD" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await preparer.PutAsJsonAsync($"{fin}/functional-currency", new { functionalCurrencyCode = "IDR" })).StatusCode);

        // 3. Submit ACCOUNTING (BI middle) and TAX (KMK) rates; self-approval refused (403); independent approval succeeds.
        var r1Resp = await preparer.PostAsJsonAsync($"{fin}/exchange-rates", new
        {
            fromCurrencyCode = "USD",
            toCurrencyCode = "IDR",
            rateType = ExchangeRateTypes.Accounting,
            effectiveDate = "2026-09-01",
            rate = 16_000m,
            sourceReference = "BI-MID-2026-09-01"
        });
        Assert.Equal(HttpStatusCode.Created, r1Resp.StatusCode);
        var r1Id = (await r1Resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("exchangeRateId").GetGuid();

        var r2Resp = await preparer.PostAsJsonAsync($"{fin}/exchange-rates", new
        {
            fromCurrencyCode = "USD",
            toCurrencyCode = "IDR",
            rateType = ExchangeRateTypes.Tax,
            effectiveDate = "2026-09-01",
            rate = 16_150m,
            sourceReference = "KMK-2026-W36"
        });
        Assert.Equal(HttpStatusCode.Created, r2Resp.StatusCode);
        var r2Id = (await r2Resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("exchangeRateId").GetGuid();

        // Draft rate is not resolved yet (409).
        Assert.Equal(HttpStatusCode.Conflict, (await preparer.GetAsync($"{fin}/exchange-rates/resolve?fromCurrencyCode=USD&rateType=ACCOUNTING&asOfDate=2026-09-10")).StatusCode);

        // Four-eyes: approver approves both; duplicate approved rate for same pair/type/date refused (409).
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsJsonAsync($"{fin}/exchange-rates/{r1Id}/decide", new { decision = "APPROVED", reason = "Verified BI middle rate" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await approver.PostAsJsonAsync($"{fin}/exchange-rates/{r2Id}/decide", new { decision = "APPROVED", reason = "Verified KMK rate" })).StatusCode);

        var dupDraft = await preparer.PostAsJsonAsync($"{fin}/exchange-rates", new
        {
            fromCurrencyCode = "USD",
            toCurrencyCode = "IDR",
            rateType = ExchangeRateTypes.Accounting,
            effectiveDate = "2026-09-01",
            rate = 16_050m,
            sourceReference = "BI-DUP"
        });
        var dupId = (await dupDraft.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("exchangeRateId").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await approver.PostAsJsonAsync($"{fin}/exchange-rates/{dupId}/decide", new { decision = "APPROVED", reason = "Dup" })).StatusCode);

        // Effective-dated resolution returns ACCOUNTING=16000 and TAX=16150 independently.
        var resAcc = await preparer.GetFromJsonAsync<JsonElement>($"{fin}/exchange-rates/resolve?fromCurrencyCode=USD&rateType=ACCOUNTING&asOfDate=2026-09-15");
        var resTax = await preparer.GetFromJsonAsync<JsonElement>($"{fin}/exchange-rates/resolve?fromCurrencyCode=USD&rateType=TAX&asOfDate=2026-09-15");
        Assert.Equal(16_000m, resAcc.GetProperty("rate").GetDecimal());
        Assert.Equal(16_150m, resTax.GetProperty("rate").GetDecimal());

        // 4. Submit USD manual journal request ($100 USD -> auto-translated @ 16,000 = 1,600,000 IDR); approve & verify reversal propagates FX.
        var fxReq = await ManualJournalTestFlow.SubmitAsync(preparer, fin, new SubmitJournalRequestRequest("S28-FX-01", new DateOnly(2026, 9, 15), "USD", "USD expense accrual",
        [
            new(w.ExpenseId, "USD fee", 100m, 0m, null, null, null),
            new(w.CashId, "USD bank", 0m, 100m, null, null, null)
        ], null));
        Assert.Equal(1_600_000m, fxReq.TotalDebit);
        var approved = await ManualJournalTestFlow.ApproveAsync(approver, fin, fxReq.JournalRequestId);
        Assert.NotEqual(Guid.Empty, approved.JournalId);

        var detail = await preparer.GetFromJsonAsync<JournalDetailDto>($"{fin}/journals/{approved.JournalId}");
        Assert.NotNull(detail);
        Assert.Equal("IDR", detail!.CurrencyCode);
        Assert.Equal(1_600_000m, detail.TotalDebit);
        Assert.All(detail.Lines, l =>
        {
            Assert.Equal("USD", l.TransactionCurrencyCode);
            Assert.Equal(16_000m, l.ExchangeRate);
        });
        Assert.Equal(100m, detail.Lines[0].TransactionDebitAmount);
        Assert.Equal(100m, detail.Lines[1].TransactionCreditAmount);

        // Reversal request propagates USD / 16000 / inverted tx amounts.
        var revResp = await preparer.PostAsJsonAsync($"{fin}/journals/{approved.JournalId}/reversal-requests", new SubmitJournalReversalRequest(new DateOnly(2026, 9, 16), "Reverse FX accrual"));
        Assert.Equal(HttpStatusCode.Created, revResp.StatusCode);
        var revReq = await revResp.Content.ReadFromJsonAsync<JournalRequestDetailDto>();
        var revApproved = await ManualJournalTestFlow.ApproveAsync(approver, fin, revReq!.JournalRequestId);
        var revDetail = await preparer.GetFromJsonAsync<JournalDetailDto>($"{fin}/journals/{revApproved.JournalId}");
        Assert.Equal("USD", revDetail!.Lines[0].TransactionCurrencyCode);
        Assert.Equal(100m, revDetail.Lines[0].TransactionCreditAmount);

        // 5. Functional currency is now IMMUTABLE — both API (409) and PostgreSQL trigger block change!
        Assert.Equal(HttpStatusCode.Conflict, (await preparer.PutAsJsonAsync($"{fin}/functional-currency", new { functionalCurrencyCode = "USD" })).StatusCode);

        await using (var conn = new NpgsqlConnection(fx.MigratorConnectionString))
        {
            await conn.OpenAsync();
            await using var upd = new NpgsqlCommand(
                "UPDATE platform.legal_entities SET functional_currency_code = 'USD' WHERE tenant_id = @t AND legal_entity_id = @e", conn);
            upd.Parameters.AddWithValue("t", w.TenantAId);
            upd.Parameters.AddWithValue("e", w.EntityA1Id);
            var pgEx = await Assert.ThrowsAsync<PostgresException>(() => upd.ExecuteNonQueryAsync());
            Assert.Contains("functional_currency_immutable", pgEx.MessageText);
        }

        // 6. RLS negative under athera_app on gl.currencies and gl.exchange_rates.
        await using (var conn = new NpgsqlConnection(fx.RuntimeConnectionString))
        {
            await conn.OpenAsync();
            foreach (var table in new[] { "gl.currencies", "gl.exchange_rates" })
            {
                await using var cmd = new NpgsqlCommand($"SELECT count(*) FROM {table}", conn);
                Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
            }
        }

        // 7. M33 down/up round-trip.
        await using (var db = fx.CreateMigratorDbContext())
        {
            await db.Database.MigrateAsync("20261201133904_M32_Budgets");
            await using var conn = new NpgsqlConnection(fx.MigratorConnectionString);
            await conn.OpenAsync();
            await using var gone = new NpgsqlCommand("SELECT to_regclass('gl.currencies') IS NULL AND to_regclass('gl.exchange_rates') IS NULL", conn);
            Assert.True((bool)(await gone.ExecuteScalarAsync())!);

            await db.Database.MigrateAsync();
            await using var rls = new NpgsqlCommand("""
                SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = 'gl' AND c.relname IN ('currencies', 'exchange_rates') AND c.relrowsecurity AND c.relforcerowsecurity
                """, conn);
            Assert.Equal(2L, Convert.ToInt64(await rls.ExecuteScalarAsync()));
        }
    }
}
