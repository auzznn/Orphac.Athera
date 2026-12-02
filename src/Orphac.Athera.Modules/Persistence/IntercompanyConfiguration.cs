using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Platform;
using Orphac.Athera.Modules.Procurement;
using Orphac.Athera.Modules.Sales;

namespace Orphac.Athera.Modules.Persistence;

internal static partial class IntercompanyConfiguration
{
    internal static void Configure(ModelBuilder model)
    {
        var hierarchy = model.Entity<EntityHierarchyLink>();
        hierarchy.ToTable("entity_hierarchy", "intercompany", t =>
            t.HasCheckConstraint("ck_ic_distinct_hierarchy", "child_entity_id <> parent_entity_id"));
        hierarchy.HasKey(x => new { x.TenantId, x.ChildEntityId });
        Entity(hierarchy, nameof(EntityHierarchyLink.ChildEntityId));
        Entity(hierarchy, nameof(EntityHierarchyLink.ParentEntityId));

        var pair = model.Entity<IntercompanyOrderPair>();
        pair.ToTable("order_pairs", "intercompany", t =>
            t.HasCheckConstraint("ck_ic_distinct_order_entities", "buyer_entity_id <> seller_entity_id"));
        pair.HasKey(x => new { x.TenantId, x.PairId });
        pair.HasIndex(x => new { x.TenantId, x.BuyerEntityId, x.PurchaseOrderId }).IsUnique();
        pair.HasIndex(x => new { x.TenantId, x.SellerEntityId, x.SalesOrderId }).IsUnique();
        Owned<PurchaseOrder>(pair, "BuyerEntityId", "PurchaseOrderId", "PurchaseOrderId");
        Owned<SalesOrder>(pair, "SellerEntityId", "SalesOrderId", "SalesOrderId");
        pair.HasOne<PurchaseOrderRevision>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.BuyerEntityId, x.PurchaseOrderId, x.PurchaseRevisionId })
            .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.PurchaseOrderId, x.RevisionId })
            .OnDelete(DeleteBehavior.Restrict);
        pair.HasOne<SalesOrderRevision>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.SellerEntityId, x.SalesOrderId, x.SalesRevisionId })
            .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.SalesOrderId, x.RevisionId })
            .OnDelete(DeleteBehavior.Restrict);

        var request = model.Entity<IntercompanyJournalRequest>();
        request.ToTable("journal_pairs", "intercompany", t =>
        {
            t.HasCheckConstraint("ck_ic_journal_basis", """
                receivable_entity_id <> payable_entity_id AND transaction_amount > 0
                AND receivable_rate > 0 AND payable_rate > 0 AND (reverses_request_id IS NULL OR request_id <> reverses_request_id)
                """);
            t.HasCheckConstraint("ck_ic_journal_decision", """
                (approved_by_user_id IS NULL AND approved_at_utc IS NULL AND receivable_journal_id IS NULL AND payable_journal_id IS NULL)
                OR (approved_by_user_id IS NOT NULL AND approved_by_user_id <> prepared_by_user_id
                    AND approved_at_utc IS NOT NULL AND receivable_journal_id IS NOT NULL AND payable_journal_id IS NOT NULL AND withdrawn_at_utc IS NULL)
                """);
        });
        request.HasKey(x => new { x.TenantId, x.RequestId });
        request.HasIndex(x => new { x.TenantId, x.ReversesRequestId }).IsUnique().HasFilter("withdrawn_at_utc IS NULL");
        request.HasOne<IntercompanyJournalRequest>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.ReversesRequestId }).OnDelete(DeleteBehavior.Restrict);
        request.Property(x => x.TransactionCurrency).HasMaxLength(3);
        request.Property(x => x.ReceivableFunctionalCurrency).HasMaxLength(3);
        request.Property(x => x.PayableFunctionalCurrency).HasMaxLength(3);
        request.Property(x => x.Reason).HasMaxLength(300);
        request.Property(x => x.TransactionAmount).HasPrecision(18, 4);
        request.Property(x => x.ReceivableRate).HasPrecision(18, 8);
        request.Property(x => x.PayableRate).HasPrecision(18, 8);
        Owned<GlAccount>(request, "ReceivableEntityId", "ReceivableOffsetAccountId", "AccountId");
        Owned<GlAccount>(request, "PayableEntityId", "PayableOffsetAccountId", "AccountId");
        Owned<GlAccount>(request, "ReceivableEntityId", "DueFromAccountId", "AccountId");
        Owned<GlAccount>(request, "PayableEntityId", "DueToAccountId", "AccountId");
        Owned<JournalEntry>(request, "ReceivableEntityId", "ReceivableJournalId", "JournalId");
        Owned<JournalEntry>(request, "PayableEntityId", "PayableJournalId", "JournalId");

        foreach (var table in new EntityTypeBuilder[] { hierarchy, pair, request })
            foreach (var property in table.Metadata.GetProperties())
                property.SetColumnName(CamelBoundary().Replace(property.Name, "$1_$2").ToLowerInvariant());
    }

    private static void Entity(EntityTypeBuilder table, string entityId) =>
        table.HasOne(typeof(LegalEntity)).WithMany().HasForeignKey("TenantId", entityId)
            .HasPrincipalKey("TenantId", "LegalEntityId").OnDelete(DeleteBehavior.Restrict);

    private static void Owned<T>(EntityTypeBuilder table, string entityId, string fk, string pk) =>
        table.HasOne(typeof(T)).WithMany().HasForeignKey("TenantId", entityId, fk)
            .HasPrincipalKey("TenantId", "LegalEntityId", pk).OnDelete(DeleteBehavior.Restrict);

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex CamelBoundary();
}
