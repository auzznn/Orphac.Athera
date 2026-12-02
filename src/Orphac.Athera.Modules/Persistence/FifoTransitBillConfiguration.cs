using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.Inventory;

namespace Orphac.Athera.Modules.Persistence;

internal static class FifoTransitBillConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<InventoryTransferOrder>().HasAlternateKey(order => new { order.TenantId, order.LegalEntityId, order.TransferOrderId });
        builder.Entity<FifoCostLayerActivity>().HasAlternateKey(activity => new { activity.TenantId, activity.LegalEntityId, activity.ActivityId });

        builder.Entity<FifoTransitBillAdjustment>(entity =>
        {
            entity.ToTable("fifo_transit_bill_adjustments", "inventory",
                table => table.HasCheckConstraint("ck_fifo_transit_bill_qty", "covered_quantity > 0"));
            entity.HasKey(x => x.AdjustmentId);
            entity.Property(x => x.AdjustmentId).HasColumnName("adjustment_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.TransferOrderId).HasColumnName("transfer_order_id");
            entity.Property(x => x.DispatchActivityId).HasColumnName("dispatch_activity_id");
            entity.Property(x => x.SupplierBillLineId).HasColumnName("supplier_bill_line_id");
            entity.Property(x => x.CoveredQuantity).HasColumnName("covered_quantity").HasPrecision(18, 6);
            entity.Property(x => x.ValueDelta).HasColumnName("value_delta").HasPrecision(18, 4);
            entity.HasIndex(x => new { x.DispatchActivityId, x.SupplierBillLineId }).IsUnique();

            entity.HasOne<InventoryTransferOrder>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.TransferOrderId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.TransferOrderId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FifoCostLayerActivity>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.DispatchActivityId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.ActivityId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SupplierBillLine>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.SupplierBillLineId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.SupplierBillLineId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
