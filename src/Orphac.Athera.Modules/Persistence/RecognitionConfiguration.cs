using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Billing;
using Orphac.Athera.Modules.Fulfillment;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Recognition;
using System.Text.RegularExpressions;

namespace Orphac.Athera.Modules.Persistence;

internal static partial class RecognitionConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        var request = builder.Entity<RecognitionRequest>();
        request.ToTable("requests", "recognition", t =>
        {
            t.HasCheckConstraint("ck_rec_request_kind", """
                (kind IN ('DEFERRED_REVENUE','PREPAID_EXPENSE') AND source_journal_id IS NOT NULL AND source_line_id IS NOT NULL
                    AND control_account_id IS NOT NULL AND begins_on IS NOT NULL AND ends_on >= begins_on AND amount > 0 AND reverses_request_id IS NULL)
                OR (kind = 'PERIOD_RUN' AND source_journal_id IS NULL AND source_line_id IS NULL AND control_account_id IS NULL
                    AND begins_on IS NULL AND ends_on IS NULL AND amount > 0 AND reverses_request_id IS NULL)
                OR (kind = 'REVERSAL' AND source_journal_id IS NULL AND source_line_id IS NULL AND control_account_id IS NULL
                    AND begins_on IS NULL AND ends_on IS NULL AND amount > 0 AND reverses_request_id IS NOT NULL)
                """);
            t.HasCheckConstraint("ck_rec_request_decision", """
                (status = 'DRAFT' AND decided_by_user_id IS NULL AND decided_at_utc IS NULL AND journal_id IS NULL AND reversal_journal_id IS NULL)
                OR (status = 'CANCELLED' AND decided_by_user_id IS NOT NULL AND decided_at_utc IS NOT NULL AND journal_id IS NULL AND reversal_journal_id IS NULL)
                OR (status IN ('POSTED','REVERSED') AND decided_by_user_id <> prepared_by_user_id AND decided_at_utc IS NOT NULL
                    AND journal_id IS NOT NULL AND ((status = 'REVERSED') = (reversal_journal_id IS NOT NULL)))
                """);
            t.HasCheckConstraint("ck_rec_request_hash", "length(plan_hash) = 64");
        });
        request.HasKey(x => new { x.TenantId, x.LegalEntityId, x.RequestId });
        request.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.SourceLineId }).IsUnique()
            .HasFilter("source_line_id IS NOT NULL AND status IN ('DRAFT','POSTED')");
        request.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ReversesRequestId }).IsUnique()
            .HasFilter("reverses_request_id IS NOT NULL AND status IN ('DRAFT','POSTED')");
        request.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.PeriodId, x.Status });
        request.Property(x => x.Kind).HasMaxLength(24);
        request.Property(x => x.Status).HasMaxLength(16);
        request.Property(x => x.Amount).HasPrecision(18, 4);
        request.Property(x => x.PlanHash).HasMaxLength(64);
        request.Property(x => x.Evidence).HasMaxLength(300);
        Link<RecognitionRequest, RecognitionRequest>(request, nameof(RecognitionRequest.ReversesRequestId), nameof(RecognitionRequest.RequestId));
        Link<RecognitionRequest, FinancialPeriod>(request, nameof(RecognitionRequest.PeriodId), nameof(FinancialPeriod.PeriodId));
        Link<RecognitionRequest, GlAccount>(request, nameof(RecognitionRequest.ControlAccountId), nameof(GlAccount.AccountId));
        Link<RecognitionRequest, SupplierBill>(request, nameof(RecognitionRequest.SourceBillId), nameof(SupplierBill.SupplierBillId));
        Link<RecognitionRequest, JournalEntry>(request, nameof(RecognitionRequest.SourceJournalId), nameof(JournalEntry.JournalId));
        Link<RecognitionRequest, JournalEntry>(request, nameof(RecognitionRequest.JournalId), nameof(JournalEntry.JournalId));
        Link<RecognitionRequest, JournalEntry>(request, nameof(RecognitionRequest.ReversalJournalId), nameof(JournalEntry.JournalId));
        request.HasOne<JournalLine>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.SourceJournalId, x.SourceLineId })
            .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.JournalId, x.LineId }).OnDelete(DeleteBehavior.Restrict);

        var accrual = builder.Entity<DispatchAccrual>();
        accrual.ToTable("dispatch_accruals", "recognition", t => t.HasCheckConstraint("ck_rec_accrual_amounts",
            "quantity > 0 AND transaction_amount > 0 AND functional_amount > 0 AND rate > 0"));
        accrual.HasKey(x => new { x.TenantId, x.LegalEntityId, x.AccrualId });
        accrual.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.RequestId, x.ShipmentLineId }).IsUnique();
        accrual.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ShipmentLineId });
        accrual.Property(x => x.Currency).HasMaxLength(3);
        accrual.Property(x => x.Rate).HasPrecision(18, 8);
        accrual.Property(x => x.Quantity).HasPrecision(20, 6);
        accrual.Property(x => x.TransactionAmount).HasPrecision(18, 4);
        accrual.Property(x => x.FunctionalAmount).HasPrecision(18, 4);
        Link<DispatchAccrual, RecognitionRequest>(accrual, nameof(DispatchAccrual.RequestId), nameof(RecognitionRequest.RequestId));
        Link<DispatchAccrual, SalesShipmentLine>(accrual, nameof(DispatchAccrual.ShipmentLineId), nameof(SalesShipmentLine.ShipmentLineId));
        Link<DispatchAccrual, GlAccount>(accrual, nameof(DispatchAccrual.UnbilledAccountId), nameof(GlAccount.AccountId));
        Link<DispatchAccrual, GlAccount>(accrual, nameof(DispatchAccrual.RevenueAccountId), nameof(GlAccount.AccountId));

        var clearance = builder.Entity<InvoiceAccrualClearance>();
        clearance.ToTable("invoice_clearances", "recognition", t => t.HasCheckConstraint("ck_rec_clearance_amounts",
            "quantity > 0 AND transaction_amount >= 0 AND functional_amount >= 0"));
        clearance.HasKey(x => new { x.TenantId, x.LegalEntityId, x.AccrualId, x.InvoiceLineId });
        clearance.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.InvoiceLineId }).IsUnique();
        clearance.Property(x => x.Quantity).HasPrecision(20, 6);
        clearance.Property(x => x.TransactionAmount).HasPrecision(18, 4);
        clearance.Property(x => x.FunctionalAmount).HasPrecision(18, 4);
        Link<InvoiceAccrualClearance, DispatchAccrual>(clearance, nameof(InvoiceAccrualClearance.AccrualId), nameof(DispatchAccrual.AccrualId));
        Link<InvoiceAccrualClearance, CustomerInvoiceLine>(clearance, nameof(InvoiceAccrualClearance.InvoiceLineId), nameof(CustomerInvoiceLine.InvoiceLineId));
        Link<InvoiceAccrualClearance, JournalEntry>(clearance, nameof(InvoiceAccrualClearance.JournalId), nameof(JournalEntry.JournalId));

        var release = builder.Entity<ScheduleRelease>();
        release.ToTable("schedule_releases", "recognition", t => t.HasCheckConstraint("ck_rec_release_amount", "amount > 0"));
        release.HasKey(x => new { x.TenantId, x.LegalEntityId, x.RequestId, x.ScheduleId });
        release.Property(x => x.Amount).HasPrecision(18, 4);
        Link<ScheduleRelease, RecognitionRequest>(release, nameof(ScheduleRelease.RequestId), nameof(RecognitionRequest.RequestId));
        Link<ScheduleRelease, RecognitionRequest>(release, nameof(ScheduleRelease.ScheduleId), nameof(RecognitionRequest.RequestId));

        foreach (var entity in new EntityTypeBuilder[] { request, accrual, clearance, release })
        {
            entity.HasOne(typeof(LegalEntity)).WithMany().HasForeignKey("TenantId", "LegalEntityId")
                .HasPrincipalKey("TenantId", "LegalEntityId").OnDelete(DeleteBehavior.Restrict);
            foreach (var property in entity.Metadata.GetProperties())
                property.SetColumnName(CamelBoundary().Replace(property.Name, "$1_$2").ToLowerInvariant());
        }
    }

    private static void Link<T, TTarget>(EntityTypeBuilder<T> builder, string foreign, string principal)
        where T : class where TTarget : class =>
        builder.HasOne<TTarget>().WithMany().HasForeignKey("TenantId", "LegalEntityId", foreign)
            .HasPrincipalKey("TenantId", "LegalEntityId", principal).OnDelete(DeleteBehavior.Restrict);

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex CamelBoundary();
}
