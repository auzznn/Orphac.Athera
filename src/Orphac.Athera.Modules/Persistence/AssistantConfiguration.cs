using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Assistant;
using Orphac.Athera.Modules.Identity;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.Persistence;

internal static class AssistantConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<AssistantRun>(entity =>
        {
            entity.ToTable("runs", "assistant", t =>
            {
                t.HasCheckConstraint("ck_assistant_runs_status", "status IN ('RUNNING', 'COMPLETED', 'FAILED')");
                t.HasCheckConstraint("ck_assistant_runs_locale", "locale IN ('id-ID', 'en-US')");
                t.HasCheckConstraint("ck_assistant_runs_question", "length(question) BETWEEN 1 AND 4000");
                t.HasCheckConstraint("ck_assistant_runs_context", "(context_record_type IS NULL) = (context_record_id IS NULL)");
                t.HasCheckConstraint("ck_assistant_runs_finish_state", """
                    (status = 'RUNNING' AND answer IS NULL AND error_code IS NULL AND completed_at_utc IS NULL)
                    OR (status = 'COMPLETED' AND answer IS NOT NULL AND error_code IS NULL AND completed_at_utc IS NOT NULL)
                    OR (status = 'FAILED' AND answer IS NULL AND error_code IS NOT NULL AND completed_at_utc IS NOT NULL)
                    """);
            });

            entity.HasKey(x => new { x.TenantId, x.LegalEntityId, x.RunId }).HasName("pk_assistant_runs");
            entity.Property(x => x.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id").IsRequired();
            entity.Property(x => x.RunId).HasColumnName("run_id").ValueGeneratedNever();
            entity.Property(x => x.ThreadId).HasColumnName("thread_id").IsRequired();
            entity.Property(x => x.ActorUserId).HasColumnName("actor_user_id").IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
            entity.Property(x => x.Locale).HasColumnName("locale").HasMaxLength(8).IsRequired();
            entity.Property(x => x.Question).HasColumnName("question").IsRequired();
            entity.Property(x => x.ContextRecordType).HasColumnName("context_record_type").HasMaxLength(40);
            entity.Property(x => x.ContextRecordId).HasColumnName("context_record_id");
            entity.Property(x => x.Answer).HasColumnName("answer");
            entity.Property(x => x.CitationsJson).HasColumnName("citations").HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb").IsRequired();
            entity.Property(x => x.TranscriptJson).HasColumnName("transcript").HasColumnType("jsonb");
            entity.Property(x => x.ModelId).HasColumnName("model_id").HasMaxLength(120);
            entity.Property(x => x.PromptVersion).HasColumnName("prompt_version").HasMaxLength(40);
            entity.Property(x => x.InputTokens).HasColumnName("input_tokens");
            entity.Property(x => x.OutputTokens).HasColumnName("output_tokens");
            entity.Property(x => x.ModelRequests).HasColumnName("model_requests");
            entity.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(60);
            entity.Property(x => x.StartedAtUtc).HasColumnName("started_at_utc").IsRequired();
            entity.Property(x => x.CompletedAtUtc).HasColumnName("completed_at_utc");

            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ActorUserId, x.ThreadId, x.StartedAtUtc });
            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ActorUserId })
                .IsUnique()
                .HasFilter("status = 'RUNNING'");

            entity.HasOne<LegalEntity>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId })
                .HasPrincipalKey(e => new { e.TenantId, e.LegalEntityId })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<TenantMembership>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.ActorUserId })
                .HasPrincipalKey(m => new { m.TenantId, m.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AssistantRunRead>(entity =>
        {
            entity.ToTable("run_reads", "assistant", t =>
            {
                t.HasCheckConstraint("ck_assistant_run_reads_outcome", "outcome IN ('ALLOWED', 'DENIED_METHOD', 'DENIED_SCOPE', 'DENIED_ENDPOINT', 'DENIED_RUN_STATE')");
            });

            entity.HasKey(x => new { x.TenantId, x.LegalEntityId, x.ReadId }).HasName("pk_assistant_run_reads");
            entity.Property(x => x.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id").IsRequired();
            entity.Property(x => x.ReadId).HasColumnName("read_id").ValueGeneratedNever();
            entity.Property(x => x.RunId).HasColumnName("run_id").IsRequired();
            entity.Property(x => x.ActorUserId).HasColumnName("actor_user_id").IsRequired();
            entity.Property(x => x.Method).HasColumnName("method").HasMaxLength(8).IsRequired();
            entity.Property(x => x.EndpointName).HasColumnName("endpoint_name").HasMaxLength(120);
            entity.Property(x => x.PathAndQuery).HasColumnName("path_and_query").HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Outcome).HasColumnName("outcome").HasMaxLength(24).IsRequired();
            entity.Property(x => x.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();

            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.RunId, x.OccurredAtUtc });

            entity.HasOne<AssistantRun>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.RunId })
                .HasPrincipalKey(r => new { r.TenantId, r.LegalEntityId, r.RunId })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<TenantMembership>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.ActorUserId })
                .HasPrincipalKey(m => new { m.TenantId, m.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
