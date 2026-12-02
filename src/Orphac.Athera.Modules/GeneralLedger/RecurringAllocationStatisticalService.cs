using Microsoft.EntityFrameworkCore;
using Orphac.Athera.Modules.Persistence;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.Modules.GeneralLedger;

public static class RecurringAllocationStatisticalService
{
    public sealed record ServiceError(int Status, string Code, string Message);
    public sealed record TemplateLineInput(Guid AccountId, string? Description, decimal DebitAmount, decimal CreditAmount, Guid? DepartmentId = null, Guid? BranchId = null, Guid? ProjectId = null);
    public sealed record AllocationTargetInput(Guid TargetAccountId, Guid? TargetDepartmentId, decimal FixedWeightPercent);

    /// <summary>Distributes an exact monetary amount across positive weights, absorbing any rounding residual on the last item.</summary>
    public static IReadOnlyList<decimal> DistributeByWeights(decimal totalAmount, IReadOnlyList<decimal> weights)
    {
        if (totalAmount <= 0m) throw new ArgumentOutOfRangeException(nameof(totalAmount), "Total amount must be positive.");
        if (weights.Count == 0 || weights.Any(w => w < 0m)) throw new ArgumentException("Weights must be non-empty and non-negative.", nameof(weights));
        var weightSum = weights.Sum();
        if (weightSum <= 0m) throw new InvalidOperationException("allocation_weights_zero: Sum of weights must be positive.");

        var result = new decimal[weights.Count];
        decimal allocated = 0m;
        var lastPositiveIndex = -1;
        for (var i = 0; i < weights.Count; i++) if (weights[i] > 0m) lastPositiveIndex = i;

        for (var i = 0; i < weights.Count; i++)
        {
            if (weights[i] == 0m) { result[i] = 0m; continue; }
            if (i == lastPositiveIndex)
            {
                result[i] = decimal.Round(totalAmount - allocated, 2, MidpointRounding.AwayFromZero);
            }
            else
            {
                result[i] = decimal.Round(totalAmount * (weights[i] / weightSum), 2, MidpointRounding.AwayFromZero);
                allocated += result[i];
            }
        }

        return result;
    }

    public static async Task<(RecurringJournalTemplate? Template, ServiceError? Error)> CreateRecurringTemplateAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, string code, string name, string description,
        string cadence, DateOnly nextRunDate, IReadOnlyList<TemplateLineInput> lines, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (lines.Count < 2) return (null, new ServiceError(400, "recurring_lines_invalid", "Recurring template requires at least 2 balanced lines."));
        if (lines.Sum(l => l.DebitAmount) <= 0m || lines.Sum(l => l.DebitAmount) != lines.Sum(l => l.CreditAmount))
            return (null, new ServiceError(400, "recurring_unbalanced", "Recurring template lines must balance."));

        try
        {
            var template = RecurringJournalTemplate.Create(Guid.NewGuid(), tenantId, entityId, code, name, description, cadence, nextRunDate, actorUserId, nowUtc);
            db.RecurringJournalTemplates.Add(template);
            for (var i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                db.RecurringJournalTemplateLines.Add(RecurringJournalTemplateLine.Create(
                    Guid.NewGuid(), tenantId, entityId, template.TemplateId, i + 1, l.AccountId, l.Description, l.DebitAmount, l.CreditAmount, l.DepartmentId, l.BranchId, l.ProjectId));
            }

            await db.SaveChangesAsync(ct);
            return (template, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "recurring_invalid", ex.Message)); }
    }

    public static async Task<(RecurringJournalRun? Run, JournalRequest? Request, ServiceError? Error)> RunRecurringTemplateAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid templateId, Guid periodId, DateOnly postingDate, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var template = await db.RecurringJournalTemplates.SingleOrDefaultAsync(t => t.TenantId == tenantId && t.LegalEntityId == entityId && t.TemplateId == templateId, ct);
        if (template is null) return (null, null, new ServiceError(404, "recurring_template_not_found", "Recurring template not found."));
        if (template.Status != MasterStatuses.Active) return (null, null, new ServiceError(409, "recurring_template_inactive", "Recurring template is not active."));

        var existingRun = await db.RecurringJournalRuns.AsNoTracking()
            .SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.TemplateId == templateId && r.PeriodId == periodId, ct);
        if (existingRun is not null)
        {
            var existingReq = await db.JournalRequests.AsNoTracking().SingleAsync(r => r.JournalRequestId == existingRun.JournalRequestId, ct);
            return (existingRun, existingReq, null);
        }

        var period = await db.FinancialPeriods.AsNoTracking().SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PeriodId == periodId, ct);
        if (period is null) return (null, null, new ServiceError(404, "period_not_found", "Financial period not found."));

        var templateLines = await db.RecurringJournalTemplateLines.AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.LegalEntityId == entityId && l.TemplateId == templateId)
            .OrderBy(l => l.LineNumber).ToListAsync(ct);

        var lineInputs = templateLines.Select(l => new GlJournalLineInput(
            l.AccountId, l.Description, l.DebitAmount, l.CreditAmount, null, null, null, l.DepartmentId, l.BranchId, l.ProjectId)).ToList();

        var reqOutcome = await JournalRequestCoordinator.SubmitStandardAsync(db, new SubmitJournalRequestCommand(
            tenantId, entityId, "IDR", $"REC-{template.Code}-{period.PeriodCode}", postingDate, "IDR",
            $"Recurring {template.Code}: {template.Description}", null, lineInputs, actorUserId, nowUtc), ct);
        if (!reqOutcome.Succeeded || reqOutcome.Request is null)
            return (null, null, new ServiceError(reqOutcome.FailureHttpStatus, reqOutcome.ErrorCode!, reqOutcome.ErrorDetail!));

        var run = RecurringJournalRun.Create(Guid.NewGuid(), tenantId, entityId, templateId, periodId, reqOutcome.Request.JournalRequestId, postingDate, actorUserId, nowUtc);
        db.RecurringJournalRuns.Add(run);
        template.AdvanceNextRunDate(postingDate, nowUtc);
        await db.SaveChangesAsync(ct);
        return (run, reqOutcome.Request, null);
    }

    public static async Task<(AllocationSchedule? Schedule, ServiceError? Error)> CreateAllocationScheduleAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, string code, string name, Guid sourceAccountId,
        Guid? sourceDepartmentId, string weightMode, Guid? statisticalAccountId, IReadOnlyList<AllocationTargetInput> targets,
        Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        if (targets.Count == 0) return (null, new ServiceError(400, "allocation_targets_empty", "Allocation schedule requires at least one target."));
        try
        {
            var mode = AllocationWeightModes.Normalize(weightMode);
            if (mode == AllocationWeightModes.FixedPercent)
            {
                var sum = decimal.Round(targets.Sum(t => t.FixedWeightPercent), 4, MidpointRounding.AwayFromZero);
                if (sum != 100m) return (null, new ServiceError(400, "allocation_percent_sum_invalid", $"Fixed weights must sum to 100%, got {sum:F2}%."));
            }

            var schedule = AllocationSchedule.Create(Guid.NewGuid(), tenantId, entityId, code, name, sourceAccountId, sourceDepartmentId, mode, statisticalAccountId, actorUserId, nowUtc);
            db.AllocationSchedules.Add(schedule);
            for (var i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                db.AllocationScheduleTargets.Add(AllocationScheduleTarget.Create(
                    Guid.NewGuid(), tenantId, entityId, schedule.ScheduleId, i + 1, t.TargetAccountId, t.TargetDepartmentId, t.FixedWeightPercent));
            }

            await db.SaveChangesAsync(ct);
            return (schedule, null);
        }
        catch (ArgumentException ex) { return (null, new ServiceError(400, "allocation_invalid", ex.Message)); }
    }

    public static async Task<(AllocationRun? Run, JournalRequest? Request, ServiceError? Error)> RunAllocationAsync(
        AtheraDbContext db, Guid tenantId, Guid entityId, Guid scheduleId, Guid periodId, DateOnly postingDate, Guid actorUserId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var schedule = await db.AllocationSchedules.AsNoTracking().SingleOrDefaultAsync(s => s.TenantId == tenantId && s.LegalEntityId == entityId && s.ScheduleId == scheduleId, ct);
        if (schedule is null) return (null, null, new ServiceError(404, "allocation_not_found", "Allocation schedule not found."));

        var existingRun = await db.AllocationRuns.AsNoTracking()
            .SingleOrDefaultAsync(r => r.TenantId == tenantId && r.LegalEntityId == entityId && r.ScheduleId == scheduleId && r.PeriodId == periodId, ct);
        if (existingRun is not null)
        {
            var existingReq = await db.JournalRequests.AsNoTracking().SingleAsync(r => r.JournalRequestId == existingRun.JournalRequestId, ct);
            return (existingRun, existingReq, null);
        }

        var period = await db.FinancialPeriods.AsNoTracking().SingleOrDefaultAsync(p => p.TenantId == tenantId && p.LegalEntityId == entityId && p.PeriodId == periodId, ct);
        if (period is null) return (null, null, new ServiceError(404, "period_not_found", "Financial period not found."));

        var sourceNetDebit = await (
            from jl in db.JournalLines.AsNoTracking()
            join je in db.JournalEntries.AsNoTracking().Where(j => j.AccountingBookId == null) on new { jl.TenantId, jl.LegalEntityId, jl.JournalId } equals new { je.TenantId, je.LegalEntityId, je.JournalId }
            where jl.TenantId == tenantId && jl.LegalEntityId == entityId && je.PeriodId == periodId
                && je.SourceModule != GlSourceModules.YearEnd
                && jl.AccountId == schedule.SourceAccountId
                && (!schedule.SourceDepartmentId.HasValue || jl.DepartmentId == schedule.SourceDepartmentId.Value)
            select (decimal?)(jl.DebitAmount - jl.CreditAmount)).SumAsync(ct) ?? 0m;

        var totalToAllocate = decimal.Round(Math.Abs(sourceNetDebit), 2, MidpointRounding.AwayFromZero);
        if (totalToAllocate == 0m) return (null, null, new ServiceError(409, "allocation_source_balance_zero", "Source account has zero net activity in this period."));

        var targets = await db.AllocationScheduleTargets.AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.LegalEntityId == entityId && t.ScheduleId == scheduleId)
            .OrderBy(t => t.LineNumber).ToListAsync(ct);

        List<decimal> weights;
        if (schedule.WeightMode == AllocationWeightModes.FixedPercent)
        {
            weights = targets.Select(t => t.FixedWeightPercent).ToList();
        }
        else
        {
            var statTotals = await db.StatisticalEntries.AsNoTracking()
                .Where(e => e.TenantId == tenantId && e.LegalEntityId == entityId
                    && e.StatisticalAccountId == schedule.StatisticalAccountId!.Value && e.PeriodId == periodId)
                .GroupBy(e => e.DepartmentId)
                .Select(g => new { DeptId = g.Key, Total = g.Sum(x => x.Quantity) })
                .ToListAsync(ct);
            var statMap = statTotals.Where(x => x.DeptId.HasValue).ToDictionary(x => x.DeptId!.Value, x => x.Total);
            weights = targets.Select(t => t.TargetDepartmentId.HasValue ? statMap.GetValueOrDefault(t.TargetDepartmentId.Value, 0m) : 0m).ToList();
            if (weights.Sum() <= 0m)
                return (null, null, new ServiceError(409, "allocation_statistical_weights_missing", "No positive statistical driver entries found for target departments in this period."));
        }

        var amounts = DistributeByWeights(totalToAllocate, weights);
        var isDebitBalance = sourceNetDebit > 0m;
        var lineInputs = new List<GlJournalLineInput>
        {
            isDebitBalance
                ? new(schedule.SourceAccountId, $"Allocation source {schedule.Code}", 0m, totalToAllocate, DepartmentId: schedule.SourceDepartmentId)
                : new(schedule.SourceAccountId, $"Allocation source {schedule.Code}", totalToAllocate, 0m, DepartmentId: schedule.SourceDepartmentId)
        };

        for (var i = 0; i < targets.Count; i++)
        {
            if (amounts[i] == 0m) continue;
            var t = targets[i];
            lineInputs.Add(isDebitBalance
                ? new(t.TargetAccountId, $"Allocated {schedule.Code} #{i + 1}", amounts[i], 0m, DepartmentId: t.TargetDepartmentId)
                : new(t.TargetAccountId, $"Allocated {schedule.Code} #{i + 1}", 0m, amounts[i], DepartmentId: t.TargetDepartmentId));
        }

        var reqOutcome = await JournalRequestCoordinator.SubmitStandardAsync(db, new SubmitJournalRequestCommand(
            tenantId, entityId, "IDR", $"ALLOC-{schedule.Code}-{period.PeriodCode}", postingDate, "IDR",
            $"Allocation {schedule.Code}: {schedule.Name}", null, lineInputs, actorUserId, nowUtc), ct);
        if (!reqOutcome.Succeeded || reqOutcome.Request is null)
            return (null, null, new ServiceError(reqOutcome.FailureHttpStatus, reqOutcome.ErrorCode!, reqOutcome.ErrorDetail!));

        var run = AllocationRun.Create(Guid.NewGuid(), tenantId, entityId, scheduleId, periodId, totalToAllocate, reqOutcome.Request.JournalRequestId, actorUserId, nowUtc);
        db.AllocationRuns.Add(run);
        await db.SaveChangesAsync(ct);
        return (run, reqOutcome.Request, null);
    }
}
