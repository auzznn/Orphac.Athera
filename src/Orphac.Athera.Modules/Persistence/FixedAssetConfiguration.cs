using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Orphac.Athera.Modules.AccountsPayable;
using Orphac.Athera.Modules.FixedAssets;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Platform;
using System.Text.RegularExpressions;

namespace Orphac.Athera.Modules.Persistence;

internal static partial class FixedAssetConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        var policy = builder.Entity<FixedAssetPolicy>();
        policy.ToTable("policies", "fixed_assets", t => t.HasCheckConstraint("ck_fa_policy_limits",
            "minimum_cost > 0 AND minimum_life_months BETWEEN 1 AND 1199"));
        policy.HasKey(x => x.PolicyId);
        policy.HasAlternateKey(x => new { x.TenantId, x.LegalEntityId, x.PolicyId });
        policy.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.EffectiveFrom }).IsUnique();
        policy.Property(x => x.MinimumCost).HasPrecision(18, 4);
        policy.Property(x => x.Reason).HasMaxLength(300);

        var assetClass = builder.Entity<FixedAssetClass>();
        assetClass.ToTable("asset_classes", "fixed_assets", t => t.HasCheckConstraint("ck_fa_class_life", "default_life_months BETWEEN 2 AND 1200"));
        assetClass.HasKey(x => x.ClassId);
        assetClass.HasAlternateKey(x => new { x.TenantId, x.LegalEntityId, x.ClassId });
        assetClass.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.Code }).IsUnique();
        assetClass.Property(x => x.Code).HasMaxLength(32);
        assetClass.Property(x => x.Name).HasMaxLength(120);
        foreach (var account in new[]
        {
            nameof(FixedAssetClass.CostAccountId), nameof(FixedAssetClass.AccumulatedDepreciationAccountId),
            nameof(FixedAssetClass.DepreciationExpenseAccountId), nameof(FixedAssetClass.AccumulatedImpairmentAccountId),
            nameof(FixedAssetClass.ImpairmentExpenseAccountId), nameof(FixedAssetClass.DisposalClearingAccountId),
            nameof(FixedAssetClass.DisposalGainAccountId), nameof(FixedAssetClass.DisposalLossAccountId)
        })
            Link<FixedAssetClass, GlAccount>(assetClass, account, nameof(GlAccount.AccountId));

        var asset = builder.Entity<FixedAsset>();
        asset.ToTable("assets", "fixed_assets", t =>
        {
            t.HasCheckConstraint("ck_fa_asset_cost", "cost > 0 AND life_months BETWEEN 2 AND 1200 AND posting_date >= ready_on");
            t.HasCheckConstraint("ck_fa_asset_decision", """
                (status = 'DRAFT' AND decision_by_user_id IS NULL AND decision_at_utc IS NULL AND capitalization_journal_id IS NULL AND reversal_journal_id IS NULL)
                OR (status = 'CANCELLED' AND decision_by_user_id IS NOT NULL AND decision_at_utc IS NOT NULL AND capitalization_journal_id IS NULL AND reversal_journal_id IS NULL)
                OR (status IN ('POSTED', 'REVERSED') AND decision_by_user_id IS NOT NULL AND decision_by_user_id <> prepared_by_user_id AND decision_at_utc IS NOT NULL
                    AND capitalization_journal_id IS NOT NULL AND ((status = 'REVERSED') = (reversal_journal_id IS NOT NULL)))
                """);
        });
        asset.HasKey(x => new { x.TenantId, x.LegalEntityId, x.AssetId });
        asset.Property(x => x.AssetId).ValueGeneratedNever();
        asset.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.Code }).IsUnique().HasFilter("status <> 'CANCELLED'");
        asset.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.SourceLineId }).IsUnique().HasFilter("status IN ('DRAFT', 'POSTED')");
        asset.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.SourceJournalId });
        asset.Property(x => x.Cost).HasPrecision(18, 4);
        asset.Property(x => x.Code).HasMaxLength(32);
        asset.Property(x => x.Name).HasMaxLength(160);
        asset.Property(x => x.Reason).HasMaxLength(300);
        asset.Property(x => x.CurrencyCode).HasMaxLength(3);
        asset.Property(x => x.Status).HasMaxLength(16);
        Link<FixedAsset, FixedAssetClass>(asset, nameof(FixedAsset.ClassId), nameof(FixedAssetClass.ClassId));
        Link<FixedAsset, FixedAssetPolicy>(asset, nameof(FixedAsset.PolicyId), nameof(FixedAssetPolicy.PolicyId));
        Link<FixedAsset, JournalEntry>(asset, nameof(FixedAsset.SourceJournalId), nameof(JournalEntry.JournalId));
        Link<FixedAsset, JournalEntry>(asset, nameof(FixedAsset.CapitalizationJournalId), nameof(JournalEntry.JournalId));
        Link<FixedAsset, JournalEntry>(asset, nameof(FixedAsset.ReversalJournalId), nameof(JournalEntry.JournalId));
        Link<FixedAsset, SupplierBill>(asset, nameof(FixedAsset.SourceBillId), nameof(SupplierBill.SupplierBillId));
        asset.HasOne<JournalLine>().WithMany().HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.SourceJournalId, x.SourceLineId })
            .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId, x.JournalId, x.LineId }).OnDelete(DeleteBehavior.Restrict);
        asset.HasOne<DimensionValue>().WithMany().HasForeignKey(x => new { x.TenantId, x.DepartmentId })
            .HasPrincipalKey(x => new { x.TenantId, x.DimensionValueId }).OnDelete(DeleteBehavior.Restrict);

        var posting = builder.Entity<FixedAssetPosting>();
        posting.ToTable("postings", "fixed_assets", t =>
        {
            t.HasCheckConstraint("ck_fa_post_kind", """
                (kind = 'DEPRECIATE' AND asset_id IS NULL AND reverses_posting_id IS NULL AND input_amount = 0)
                OR (kind IN ('IMPAIR', 'DISPOSE') AND asset_id IS NOT NULL AND reverses_posting_id IS NULL AND input_amount >= 0)
                OR (kind = 'REVERSE' AND ((asset_id IS NULL) <> (reverses_posting_id IS NULL)) AND input_amount = 0)
                """);
            t.HasCheckConstraint("ck_fa_post_decision", """
                (status = 'DRAFT' AND decision_by_user_id IS NULL AND decision_at_utc IS NULL AND journal_id IS NULL)
                OR (status = 'CANCELLED' AND decision_by_user_id IS NOT NULL AND decision_at_utc IS NOT NULL AND journal_id IS NULL)
                OR (status = 'POSTED' AND decision_by_user_id IS NOT NULL AND decision_by_user_id <> prepared_by_user_id AND decision_at_utc IS NOT NULL)
                """);
            t.HasCheckConstraint("ck_fa_post_plan", "asset_count > 0 AND length(plan_hash) = 64");
        });
        posting.HasKey(x => new { x.TenantId, x.LegalEntityId, x.PostingId });
        posting.Property(x => x.PostingId).ValueGeneratedNever();
        posting.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ReversesPostingId }).IsUnique()
            .HasFilter("status = 'POSTED' AND reverses_posting_id IS NOT NULL");
        posting.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.PeriodId, x.Kind, x.Status });
        posting.Property(x => x.Kind).HasMaxLength(16);
        posting.Property(x => x.Status).HasMaxLength(16);
        posting.Property(x => x.PlanHash).HasMaxLength(64);
        posting.Property(x => x.Reason).HasMaxLength(300);
        posting.Property(x => x.InputAmount).HasPrecision(18, 4);
        posting.Property(x => x.ImpactAmount).HasPrecision(18, 4);
        Link<FixedAssetPosting, FixedAsset>(posting, nameof(FixedAssetPosting.AssetId), nameof(FixedAsset.AssetId));
        Link<FixedAssetPosting, FixedAssetPosting>(posting, nameof(FixedAssetPosting.ReversesPostingId), nameof(FixedAssetPosting.PostingId));
        Link<FixedAssetPosting, FinancialPeriod>(posting, nameof(FixedAssetPosting.PeriodId), nameof(FinancialPeriod.PeriodId));
        Link<FixedAssetPosting, JournalEntry>(posting, nameof(FixedAssetPosting.JournalId), nameof(JournalEntry.JournalId));

        var movement = builder.Entity<FixedAssetMovement>();
        movement.ToTable("movements", "fixed_assets", t => t.HasCheckConstraint("ck_fa_move_sequence", "sequence > 0"));
        movement.HasKey(x => x.MovementId);
        movement.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.AssetId, x.Sequence }).IsUnique();
        movement.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.PostingId, x.AssetId }).IsUnique();
        movement.Property(x => x.DepreciationDelta).HasPrecision(18, 4);
        movement.Property(x => x.ImpairmentDelta).HasPrecision(18, 4);
        Link<FixedAssetMovement, FixedAsset>(movement, nameof(FixedAssetMovement.AssetId), nameof(FixedAsset.AssetId));
        Link<FixedAssetMovement, FixedAssetPosting>(movement, nameof(FixedAssetMovement.PostingId), nameof(FixedAssetPosting.PostingId));

        var fiscal = builder.Entity<FixedAssetFiscalRow>();
        fiscal.ToTable("fiscal_rows", "fixed_assets", t => t.HasCheckConstraint("ck_fa_fiscal_values",
            "fiscal_year BETWEEN 1900 AND 9999 AND annual_rate_percent BETWEEN 0 AND 100 AND amount >= 0"));
        fiscal.HasKey(x => x.FiscalRowId);
        fiscal.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.AssetId, x.FiscalYear }).IsUnique();
        fiscal.Property(x => x.AnnualRatePercent).HasPrecision(9, 6);
        fiscal.Property(x => x.Amount).HasPrecision(18, 4);
        fiscal.Property(x => x.GroupCode).HasMaxLength(32);
        fiscal.Property(x => x.EvidenceReference).HasMaxLength(300);
        Link<FixedAssetFiscalRow, FixedAsset>(fiscal, nameof(FixedAssetFiscalRow.AssetId), nameof(FixedAsset.AssetId));

        foreach (var entity in new EntityTypeBuilder[] { policy, assetClass, asset, posting, movement, fiscal })
        {
            entity.HasOne(typeof(LegalEntity)).WithMany().HasForeignKey("TenantId", "LegalEntityId")
                .HasPrincipalKey("TenantId", "LegalEntityId").OnDelete(DeleteBehavior.Restrict);
            foreach (var property in entity.Metadata.GetProperties())
            {
                property.SetColumnName(CamelBoundary().Replace(property.Name, "$1_$2").ToLowerInvariant());
                if (property.Name == entity.Metadata.FindPrimaryKey()!.Properties[0].Name)
                    property.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
            }
        }
    }

    private static void Link<T, TTarget>(EntityTypeBuilder<T> builder, string foreign, string principal)
        where T : class where TTarget : class =>
        builder.HasOne<TTarget>().WithMany().HasForeignKey("TenantId", "LegalEntityId", foreign)
            .HasPrincipalKey("TenantId", "LegalEntityId", principal).OnDelete(DeleteBehavior.Restrict);

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex CamelBoundary();
}
