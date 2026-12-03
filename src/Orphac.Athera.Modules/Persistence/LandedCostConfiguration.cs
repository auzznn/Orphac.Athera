using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Procurement;

namespace Orphac.Athera.Modules.Persistence;

internal static class LandedCostConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<LandedCostVoucher>(entity =>
        {
            entity.ToTable("landed_cost_vouchers", "inventory", table =>
            {
                table.HasCheckConstraint("ck_landed_cost_voucher_basis", "basis IN ('QUANTITY', 'VALUE', 'WEIGHT') AND ((corrects_voucher_id IS NULL AND amount > 0) OR (corrects_voucher_id IS NOT NULL AND amount < 0))");
                table.HasCheckConstraint("ck_landed_cost_voucher_approval",
                    "(status = 'DRAFT' AND journal_id IS NULL AND approved_by_user_id IS NULL AND approved_at_utc IS NULL) OR " +
                    "(status = 'POSTED' AND journal_id IS NOT NULL AND approved_by_user_id IS NOT NULL AND approved_by_user_id <> prepared_by_user_id AND approved_at_utc IS NOT NULL)");
            });
            entity.HasKey(x => x.VoucherId);
            entity.HasAlternateKey(x => new { x.TenantId, x.LegalEntityId, x.VoucherId });
            entity.Property(x => x.VoucherId).HasColumnName("voucher_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.SourceBillId).HasColumnName("source_bill_id");
            entity.Property(x => x.CorrectsVoucherId).HasColumnName("corrects_voucher_id");
            entity.Property(x => x.PostingDate).HasColumnName("posting_date");
            entity.Property(x => x.Basis).HasColumnName("basis").HasMaxLength(16);
            entity.Property(x => x.Evidence).HasColumnName("evidence").HasMaxLength(300);
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(16);
            entity.Property(x => x.Amount).HasColumnName("amount").HasPrecision(18, 4);
            entity.Property(x => x.PreparedByUserId).HasColumnName("prepared_by_user_id");
            entity.Property(x => x.PreparedAtUtc).HasColumnName("prepared_at_utc");
            entity.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            entity.Property(x => x.ApprovedAtUtc).HasColumnName("approved_at_utc");
            entity.Property(x => x.JournalId).HasColumnName("journal_id");
            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.SourceBillId }).IsUnique().HasDatabaseName("ux_landed_cost_source").HasFilter("corrects_voucher_id IS NULL");
            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.CorrectsVoucherId }).IsUnique().HasDatabaseName("ux_landed_cost_correction").HasFilter("corrects_voucher_id IS NOT NULL");
            entity.HasOne<LandedCostVoucher>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.CorrectsVoucherId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.VoucherId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SupplierBill>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.SourceBillId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.SupplierBillId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<JournalEntry>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.JournalId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.JournalId }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<LandedCostVoucherLine>(entity =>
        {
            entity.ToTable("landed_cost_voucher_lines", "inventory", table =>
            {
                table.HasCheckConstraint("ck_landed_cost_verified_weight", "verified_weight IS NULL OR verified_weight > 0");
                table.HasCheckConstraint("ck_landed_cost_line_amounts",
                    "(on_hand_amount IS NULL AND in_transit_amount IS NULL AND expense_amount IS NULL AND standard_variance_amount IS NULL) OR " +
                    "(on_hand_amount IS NOT NULL AND on_hand_amount >= 0 AND in_transit_amount IS NOT NULL AND in_transit_amount >= 0 " +
                    "AND expense_amount IS NOT NULL AND expense_amount >= 0 AND standard_variance_amount IS NOT NULL AND standard_variance_amount >= 0) OR " +
                    "(on_hand_amount <= 0 AND in_transit_amount <= 0 AND expense_amount <= 0 AND standard_variance_amount <= 0 " +
                    "AND on_hand_amount IS NOT NULL AND in_transit_amount IS NOT NULL AND expense_amount IS NOT NULL AND standard_variance_amount IS NOT NULL)");
            });
            entity.HasKey(x => x.LineId);
            entity.HasAlternateKey(x => new { x.TenantId, x.LegalEntityId, x.LineId });
            entity.Property(x => x.LineId).HasColumnName("line_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.VoucherId).HasColumnName("voucher_id");
            entity.Property(x => x.ReceiptLineId).HasColumnName("receipt_line_id");
            entity.Property(x => x.VerifiedWeight).HasColumnName("verified_weight").HasPrecision(18, 6);
            entity.Property(x => x.OnHandAmount).HasColumnName("on_hand_amount").HasPrecision(18, 4);
            entity.Property(x => x.InTransitAmount).HasColumnName("in_transit_amount").HasPrecision(18, 4);
            entity.Property(x => x.ExpenseAmount).HasColumnName("expense_amount").HasPrecision(18, 4);
            entity.Property(x => x.StandardVarianceAmount).HasColumnName("standard_variance_amount").HasPrecision(18, 4);
            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.VoucherId, x.ReceiptLineId }).IsUnique();
            entity.HasOne<LandedCostVoucher>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.VoucherId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.VoucherId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ValuedAcceptanceLine>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.ReceiptLineId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.ValuedAcceptanceLineId }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<LandedCostTransitFragment>(entity =>
        {
            entity.ToTable("landed_cost_transit_fragments", "inventory",
                table => table.HasCheckConstraint("ck_landed_cost_transit_value", "value_delta <> 0"));
            entity.HasKey(x => x.FragmentId);
            entity.Property(x => x.FragmentId).HasColumnName("fragment_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.VoucherLineId).HasColumnName("voucher_line_id");
            entity.Property(x => x.TransferOrderId).HasColumnName("transfer_order_id");
            entity.Property(x => x.DispatchActivityId).HasColumnName("dispatch_activity_id");
            entity.Property(x => x.ValueDelta).HasColumnName("value_delta").HasPrecision(18, 4);
            entity.HasIndex(x => new { x.VoucherLineId, x.DispatchActivityId }).IsUnique();
            entity.HasOne<LandedCostVoucherLine>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.VoucherLineId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.LineId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryTransferOrder>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.TransferOrderId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.TransferOrderId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FifoCostLayerActivity>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.DispatchActivityId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.ActivityId }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
