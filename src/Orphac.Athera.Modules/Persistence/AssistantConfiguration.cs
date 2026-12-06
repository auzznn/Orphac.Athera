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
                t.HasCheckConstraint("ck_assistant_runs_status", "status IN ('RUNNING', 'COMPLETED', 'FAILED', 'CANCELLED')");
                t.HasCheckConstraint("ck_assistant_runs_locale", "locale IN ('id-ID', 'en-US')");
                t.HasCheckConstraint("ck_assistant_runs_question", "length(question) BETWEEN 1 AND 4000");
                t.HasCheckConstraint("ck_assistant_runs_context", "(context_record_type IS NULL) = (context_record_id IS NULL)");
                t.HasCheckConstraint("ck_assistant_runs_finish_state", """
                    (status = 'RUNNING' AND answer IS NULL AND error_code IS NULL AND completed_at_utc IS NULL)
                    OR (status = 'COMPLETED' AND answer IS NOT NULL AND error_code IS NULL AND completed_at_utc IS NOT NULL)
                    OR (status IN ('FAILED', 'CANCELLED') AND answer IS NULL AND error_code IS NOT NULL AND completed_at_utc IS NOT NULL)
                    """);
            });

            entity.HasKey(x => new { x.TenantId, x.LegalEntityId, x.RunId }).HasName("pk_assistant_runs");
            entity.Property(x => x.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id").IsRequired();
            entity.Property(x => x.RunId).HasColumnName("run_id").ValueGeneratedNever();
            entity.Property(x => x.ThreadId).HasColumnName("thread_id").IsRequired();
            entity.Property(x => x.ReplacesRunId).HasColumnName("replaces_run_id");
            entity.Property(x => x.ActorUserId).HasColumnName("actor_user_id").IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
            entity.Property(x => x.Locale).HasColumnName("locale").HasMaxLength(8).IsRequired();
            entity.Property(x => x.Question).HasColumnName("question").IsRequired();
            entity.Property(x => x.ContextRecordType).HasColumnName("context_record_type").HasMaxLength(40);
            entity.Property(x => x.ContextRecordId).HasColumnName("context_record_id");
            entity.Property(x => x.AttachmentId).HasColumnName("attachment_id");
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

            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.ActorUserId, x.ReplacesRunId })
                .HasFilter("replaces_run_id IS NOT NULL");

            entity.HasOne<AssistantRun>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.ReplacesRunId })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AssistantAttachment>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.AttachmentId })
                .HasPrincipalKey(a => new { a.TenantId, a.LegalEntityId, a.AttachmentId })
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

        builder.Entity<AssistantAttachment>(entity =>
        {
            entity.ToTable("attachments", "assistant", t =>
            {
                t.HasCheckConstraint("ck_assistant_attachments_content_type", "content_type = 'application/pdf'");
                t.HasCheckConstraint("ck_assistant_attachments_sha256", "sha256_hash ~ '^[0-9a-f]{64}$'");
                t.HasCheckConstraint("ck_assistant_attachments_size", "byte_size > 0");
            });

            entity.HasKey(x => new { x.TenantId, x.LegalEntityId, x.AttachmentId }).HasName("pk_assistant_attachments");
            entity.Property(x => x.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id").IsRequired();
            entity.Property(x => x.AttachmentId).HasColumnName("attachment_id").ValueGeneratedNever();
            entity.Property(x => x.ActorUserId).HasColumnName("actor_user_id").IsRequired();
            entity.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(180).IsRequired();
            entity.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(100).IsRequired();
            entity.Property(x => x.ByteSize).HasColumnName("byte_size").IsRequired();
            entity.Property(x => x.Sha256Hash).HasColumnName("sha256_hash").HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(x => x.ContentBytes).HasColumnName("content_bytes").IsRequired();
            entity.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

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

        builder.Entity<AssistantProposal>(entity =>
        {
            entity.ToTable("proposals", "assistant", t =>
            {
                t.HasCheckConstraint("ck_assistant_proposals_kind", "kind = 'SALES_ORDER_DRAFT'");
                t.HasCheckConstraint("ck_assistant_proposals_status", "status IN ('PENDING', 'CONFIRMED', 'DISMISSED')");
                t.HasCheckConstraint("ck_assistant_proposals_payload_size", "octet_length(proposed_payload::text) <= 262144");
                t.HasCheckConstraint("ck_assistant_proposals_decision_state", """
                    (status = 'PENDING' AND final_payload IS NULL AND decided_by_user_id IS NULL AND decided_at_utc IS NULL AND result_record_type IS NULL AND result_record_id IS NULL AND result_record_number IS NULL AND dismissal_reason IS NULL)
                    OR (status = 'CONFIRMED' AND final_payload IS NOT NULL AND decided_by_user_id = actor_user_id AND decided_at_utc IS NOT NULL AND result_record_type = 'SALES_ORDER' AND result_record_id IS NOT NULL AND result_record_number IS NOT NULL AND dismissal_reason IS NULL)
                    OR (status = 'DISMISSED' AND final_payload IS NULL AND decided_by_user_id = actor_user_id AND decided_at_utc IS NOT NULL AND result_record_type IS NULL AND result_record_id IS NULL AND result_record_number IS NULL)
                    """);
            });

            entity.HasKey(x => new { x.TenantId, x.LegalEntityId, x.ProposalId }).HasName("pk_assistant_proposals");
            entity.Property(x => x.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(x => x.LegalEntityId).HasColumnName("legal_entity_id").IsRequired();
            entity.Property(x => x.ProposalId).HasColumnName("proposal_id").ValueGeneratedNever();
            entity.Property(x => x.RunId).HasColumnName("run_id").IsRequired();
            entity.Property(x => x.AttachmentId).HasColumnName("attachment_id").IsRequired();
            entity.Property(x => x.ActorUserId).HasColumnName("actor_user_id").IsRequired();
            entity.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(40).IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
            entity.Property(x => x.ProposedPayloadJson).HasColumnName("proposed_payload").HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.FinalPayloadJson).HasColumnName("final_payload").HasColumnType("jsonb");
            entity.Property(x => x.DecidedByUserId).HasColumnName("decided_by_user_id");
            entity.Property(x => x.DecidedAtUtc).HasColumnName("decided_at_utc");
            entity.Property(x => x.ResultRecordType).HasColumnName("result_record_type").HasMaxLength(40);
            entity.Property(x => x.ResultRecordId).HasColumnName("result_record_id");
            entity.Property(x => x.ResultRecordNumber).HasColumnName("result_record_number").HasMaxLength(80);
            entity.Property(x => x.DismissalReason).HasColumnName("dismissal_reason").HasMaxLength(300);
            entity.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

            entity.HasIndex(x => new { x.TenantId, x.LegalEntityId, x.RunId }).IsUnique();

            entity.HasOne<LegalEntity>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId })
                .HasPrincipalKey(e => new { e.TenantId, e.LegalEntityId })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AssistantRun>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.RunId })
                .HasPrincipalKey(r => new { r.TenantId, r.LegalEntityId, r.RunId })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AssistantAttachment>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.LegalEntityId, x.AttachmentId })
                .HasPrincipalKey(a => new { a.TenantId, a.LegalEntityId, a.AttachmentId })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<TenantMembership>()
                .WithMany()
                .HasForeignKey(x => new { x.TenantId, x.ActorUserId })
                .HasPrincipalKey(m => new { m.TenantId, m.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

    }
}
