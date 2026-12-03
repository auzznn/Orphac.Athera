using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Inventory;

namespace Orphac.Athera.Modules.Persistence;

internal static class FifoCostLayerConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<FifoCostLayer>(entity =>
        {
            entity.ToTable("cost_layers", "inventory", table =>
            {
                table.HasCheckConstraint("ck_cost_layers_balance",
                    "remaining_quantity >= 0 AND remaining_value >= 0 AND unbilled_quantity BETWEEN 0 AND remaining_quantity AND (remaining_quantity > 0 OR remaining_value = 0)");
                table.HasCheckConstraint("ck_cost_layers_sequence", "receipt_sequence > 0");
            });

            entity.HasKey(x => x.CostLayerId);
            entity.HasAlternateKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.CostLayerId });
            entity.Property(x => x.CostLayerId).HasColumnName("cost_layer_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.ValuationPoolId).HasColumnName("valuation_pool_id");
            entity.Property(x => x.ReceiptValuationEntryId).HasColumnName("receipt_valuation_entry_id");
            entity.Property(x => x.ReceiptSequence).HasColumnName("receipt_sequence");
            entity.Property(x => x.RemainingQuantity).HasColumnName("remaining_quantity").HasPrecision(18, 6);
            entity.Property(x => x.RemainingValue).HasColumnName("remaining_value").HasPrecision(18, 4);
            entity.Property(x => x.UnbilledQuantity).HasColumnName("unbilled_quantity").HasPrecision(18, 6);
            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.ReceiptSequence })
                .HasDatabaseName("ix_cost_layers_pool_sequence").HasFilter("remaining_quantity > 0");
            entity.HasIndex(x => x.ReceiptValuationEntryId).IsUnique();
            entity.HasOne<ValuationPool>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ValuationEntry>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.ReceiptValuationEntryId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.ValuationEntryId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FifoCostLayerActivity>(entity =>
        {
            entity.ToTable("cost_layer_activity", "inventory", table => table.HasCheckConstraint("ck_cost_layer_activity_source",
                "(valuation_entry_id IS NOT NULL AND supplier_bill_line_id IS NULL AND ((quantity_delta < 0 AND value_delta <= 0 AND unbilled_quantity_delta BETWEEN quantity_delta AND 0) OR (quantity_delta > 0 AND value_delta >= 0 AND unbilled_quantity_delta BETWEEN 0 AND quantity_delta) OR (quantity_delta = 0 AND value_delta <> 0 AND unbilled_quantity_delta = 0))) OR (valuation_entry_id IS NULL AND supplier_bill_line_id IS NOT NULL AND quantity_delta = 0 AND unbilled_quantity_delta < 0)"));

            entity.HasKey(x => x.ActivityId);
            entity.Property(x => x.ActivityId).HasColumnName("activity_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.ValuationPoolId).HasColumnName("valuation_pool_id");
            entity.Property(x => x.CostLayerId).HasColumnName("cost_layer_id");
            entity.Property(x => x.ValuationEntryId).HasColumnName("valuation_entry_id");
            entity.Property(x => x.SupplierBillLineId).HasColumnName("supplier_bill_line_id");
            entity.Property(x => x.QuantityDelta).HasColumnName("quantity_delta").HasPrecision(18, 6);
            entity.Property(x => x.ValueDelta).HasColumnName("value_delta").HasPrecision(18, 4);
            entity.Property(x => x.UnbilledQuantityDelta).HasColumnName("unbilled_quantity_delta").HasPrecision(18, 6);
            entity.HasIndex(x => new { x.CostLayerId, x.ValuationEntryId }).IsUnique().HasFilter("valuation_entry_id IS NOT NULL");
            entity.HasIndex(x => new { x.CostLayerId, x.SupplierBillLineId }).IsUnique().HasFilter("supplier_bill_line_id IS NOT NULL");
            entity.HasOne<FifoCostLayer>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.CostLayerId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.CostLayerId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ValuationEntry>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.ValuationEntryId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.ValuationPoolId, x.ValuationEntryId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SupplierBillLine>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.SupplierBillLineId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.SupplierBillLineId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
