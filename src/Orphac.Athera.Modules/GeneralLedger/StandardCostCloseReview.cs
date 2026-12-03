using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Audit;
using Orphac.Athera.Modules.Persistence;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record StandardCostVarianceLine(Guid JournalId, Guid LineId, string JournalNumber,
    DateOnly PostingDate, string ItemCode, string? Description, decimal Debit, decimal Credit);

public static class StandardCostCloseReview
{

    internal static async Task<CloseChecklistItem?> CheckAsync(AtheraDbContext db, FinancialPeriod period, CancellationToken ct)
    {
        var lines = await ListAsync(db, period, ct);
        if (lines.Count == 0) return null;
        var reviewed = await db.PeriodCloseTasks.AsNoTracking()
            .Where(task => task.TenantId == period.TenantId && task.LegalEntityId == period.LegalEntityId &&
                task.PeriodId == period.PeriodId && task.CloseCycle == period.ReopenCount &&
                task.TaskCode == PeriodCloseTaskCodes.StandardCostVarianceReviewed)
            .OrderByDescending(task => task.CompletedAtUtc).FirstOrDefaultAsync(ct);
        return reviewed is not null && reviewed.EvidenceHash == Hash(lines)
            ? new(PeriodCloseTaskCodes.StandardCostVarianceReviewed, true, CloseChecklistStatuses.Done,
                reviewed.Note, reviewed.CompletedByUserId, reviewed.CompletedAtUtc)
            : new(PeriodCloseTaskCodes.StandardCostVarianceReviewed, true, CloseChecklistStatuses.Pending,
                "standard_cost_variance_review_required", null, null);
    }

    public static async Task<(bool Ok, int Status, string Code, string Detail)> AcknowledgeAsync(AtheraDbContext db,
        Guid tenantId, Guid entityId, Guid periodId, string? note, Guid actor, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(note) || note.Trim().Length > 300)
            return (false, 400, "close_task_note_required", "Enter a variance review note up to 300 characters.");

        var period = (await db.FinancialPeriods.FromSqlInterpolated($"""
            SELECT * FROM gl.financial_periods WHERE tenant_id = {tenantId} AND legal_entity_id = {entityId} AND period_id = {periodId}
            FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();
        if (period is null) return (false, 404, "period_not_found", "Financial period not found.");
        if (period.Status != FinancialPeriodStatuses.Open) return (false, 409, "period_not_open", "Financial period is closed.");

        var lines = await ListAsync(db, period, ct);
        if (lines.Count == 0) return (false, 409, "close_task_not_applicable", "There are no standard cost variances in this period.");
        var task = PeriodCloseTask.Create(tenantId, entityId, periodId, period.ReopenCount,
            PeriodCloseTaskCodes.StandardCostVarianceReviewed, Hash(lines), JsonSerializer.Serialize(lines), note.Trim(), actor, nowUtc);
        db.PeriodCloseTasks.Add(task);
        db.AuditEvents.Add(AuditEvent.Append(Guid.NewGuid(), tenantId, entityId, actor, "GL_CLOSE_TASK_COMPLETED",
            "FinancialPeriod", periodId.ToString("D"), $"Reviewed standard cost variances in {period.PeriodCode}.",
            JsonSerializer.Serialize(new { task.TaskId, task.EvidenceHash, task.CloseCycle }), nowUtc));
        await db.SaveChangesAsync(ct);
        return (true, 200, string.Empty, string.Empty);
    }

    public static Task<List<StandardCostVarianceLine>> ListAsync(AtheraDbContext db, FinancialPeriod period, CancellationToken ct) =>
        (from line in db.JournalLines.AsNoTracking()
         join journal in db.JournalEntries.AsNoTracking().Where(j => j.AccountingBookId == null) on new { line.TenantId, line.LegalEntityId, line.JournalId }
            equals new { journal.TenantId, journal.LegalEntityId, journal.JournalId }
         join item in db.Items.AsNoTracking() on new { line.TenantId, line.ItemId }
            equals new { item.TenantId, ItemId = (Guid?)item.ItemId }
         where line.TenantId == period.TenantId && line.LegalEntityId == period.LegalEntityId &&
             journal.PeriodId == period.PeriodId && line.IsStandardCostVariance
         orderby journal.PostingDate, journal.JournalNumber, line.LineNumber
         select new StandardCostVarianceLine(journal.JournalId, line.LineId, journal.JournalNumber,
             journal.PostingDate, item.ItemCode, line.Description, line.DebitAmount, line.CreditAmount)).ToListAsync(ct);

    private static string Hash(IEnumerable<StandardCostVarianceLine> lines) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", lines.Select(line =>
            string.Create(CultureInfo.InvariantCulture, $"{line.JournalId:N}:{line.LineId:N}:{line.Debit:F4}:{line.Credit:F4}"))))));
}
