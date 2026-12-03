using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Catalog;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Inventory;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Persistence;

internal static class StandardCostVersionConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<StandardCostVersion>(entity =>
        {
            entity.ToTable("standard_cost_versions", "inventory", table =>
            {
                table.HasCheckConstraint("ck_standard_cost_version_amount", "standard_unit_cost > 0");
                table.HasCheckConstraint("ck_standard_cost_version_approval",
                    "(status = 'DRAFT' AND approved_by_user_id IS NULL AND approved_at_utc IS NULL AND revaluation_journal_id IS NULL) OR " +
                    "(status = 'APPROVED' AND approved_by_user_id IS NOT NULL AND approved_by_user_id <> prepared_by_user_id " +
                    "AND approved_at_utc IS NOT NULL AND approved_at_utc >= prepared_at_utc)");
            });

            entity.HasKey(x => x.StandardCostVersionId);
            entity.HasAlternateKey(x => new { x.TenantId, x.LegalEntityId, x.StandardCostVersionId });
            entity.Property(x => x.StandardCostVersionId).HasColumnName("standard_cost_version_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.ItemId).HasColumnName("item_id");
            entity.Property(x => x.EffectiveFrom).HasColumnName("effective_from");
            entity.Property(x => x.StandardUnitCost).HasColumnName("standard_unit_cost").HasPrecision(18, 6);
            entity.Property(x => x.EvidenceReference).HasColumnName("evidence_reference").HasMaxLength(300);
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(16);
            entity.Property(x => x.PreparedByUserId).HasColumnName("prepared_by_user_id");
            entity.Property(x => x.PreparedAtUtc).HasColumnName("prepared_at_utc");
            entity.Property(x => x.ApprovedByUserId).HasColumnName("approved_by_user_id");
            entity.Property(x => x.ApprovedAtUtc).HasColumnName("approved_at_utc");
            entity.Property(x => x.RevaluationJournalId).HasColumnName("revaluation_journal_id");
            entity.Property(x => x.VarianceDepartmentId).HasColumnName("variance_department_id");
            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ItemId, x.EffectiveFrom })
                .HasDatabaseName("ux_standard_cost_item_date").IsUnique();
            entity.HasOne<LegalEntity>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Item>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.ItemId })
                .HasPrincipalKey(x => new { x.TenantId, x.ItemId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<JournalEntry>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.RevaluationJournalId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.JournalId }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StandardCostTransitAdjustment>(entity =>
        {
            entity.ToTable("standard_cost_transit_adjustments", "inventory",
                table => table.HasCheckConstraint("ck_standard_transit_adjustment_value", "value_delta <> 0"));
            entity.HasKey(x => x.AdjustmentId);
            entity.Property(x => x.AdjustmentId).HasColumnName("adjustment_id").ValueGeneratedNever();
            entity.Property(x => x.TenantId).HasColumnName("tenant_id");
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id");
            entity.Property(x => x.VersionId).HasColumnName("version_id");
            entity.Property(x => x.TransferOrderId).HasColumnName("transfer_order_id");
            entity.Property(x => x.ValueDelta).HasColumnName("value_delta").HasPrecision(18, 4);
            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.VersionId, x.TransferOrderId }).IsUnique();
            entity.HasOne<StandardCostVersion>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.VersionId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, VersionId = x.StandardCostVersionId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryTransferOrder>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.TransferOrderId })
                .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.TransferOrderId }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
