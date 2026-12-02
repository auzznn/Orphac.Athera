using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Persistence;

internal static class ConsolidationConfiguration
{
    internal static void Configure(ModelBuilder model)
    {
        var run = model.Entity<ConsolidationRun>();
        run.ToTable("runs", "consolidation", t =>
        {
            t.HasCheckConstraint("ck_consolidation_month", "extract(day from month) = 1");
            t.HasCheckConstraint("ck_consolidation_publication", "(published_by_user_id IS NULL AND published_at_utc IS NULL) OR (published_at_utc IS NOT NULL AND published_by_user_id <> prepared_by_user_id AND published_by_user_id IS NOT NULL)");
        });
        run.HasKey(x => new { x.TenantId, x.RootEntityId, x.RunId });
        run.HasIndex(x => new { x.TenantId, x.RootEntityId, x.Month, x.PublishedAtUtc, x.PreparedAtUtc });
        run.HasOne<LegalEntity>().WithMany().HasForeignKey(x => new { x.TenantId, x.RootEntityId })
            .HasPrincipalKey(x => new { x.TenantId, x.LegalEntityId }).OnDelete(DeleteBehavior.Restrict);
        run.HasOne<ConsolidationRun>().WithMany().HasForeignKey(x => new { x.TenantId, x.RootEntityId, x.ReplacesRunId })
            .OnDelete(DeleteBehavior.Restrict);
        run.Property(x => x.TenantId).HasColumnName("tenant_id");
        run.Property(x => x.RootEntityId).HasColumnName("root_entity_id");
        run.Property(x => x.RunId).HasColumnName("run_id");
        run.Property(x => x.Month).HasColumnName("month");
        run.Property(x => x.ReplacesRunId).HasColumnName("replaces_run_id");
        run.Property(x => x.PreparedByUserId).HasColumnName("prepared_by_user_id");
        run.Property(x => x.PreparedAtUtc).HasColumnName("prepared_at_utc");
        run.Property(x => x.InputJson).HasColumnName("input").HasColumnType("jsonb");
        run.Property(x => x.ReportJson).HasColumnName("report").HasColumnType("jsonb");
        run.Property(x => x.PublishedByUserId).HasColumnName("published_by_user_id");
        run.Property(x => x.PublishedAtUtc).HasColumnName("published_at_utc");
    }
}
