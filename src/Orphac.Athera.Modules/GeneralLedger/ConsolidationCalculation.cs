using System.Text.Json.Serialization;

namespace Orphac.Athera.Modules.GeneralLedger;

public sealed record ConsolidationRateInput(Guid EntityId, string Kind, DateOnly Date,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Rate, string Evidence);
public sealed record ConsolidationOwnershipInput(Guid ChildEntityId,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal OwnershipPercent, string Evidence);
public sealed record ConsolidationAdjustmentLine(Guid? EntityId, Guid? AccountId, string? GroupEquityCode,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Debit,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Credit);
public sealed record ConsolidationAdjustment(string Reference, string Evidence, ConsolidationAdjustmentLine[] Lines, Guid[]? PairIds = null);
public sealed record ConsolidationInput(Guid RunId, DateOnly Month, ConsolidationRateInput[] Rates,
    ConsolidationOwnershipInput[] Ownership, ConsolidationAdjustment[] AcquisitionEntries, Guid? ReplacesRunId = null);

public sealed record ConsolidationAccount(Guid EntityId, Guid AccountId, string Code, string Name, string Type, string Category);
public sealed record ConsolidationMovement(Guid EntityId, Guid AccountId, DateOnly Date, int Year, int Month, bool YearEnd, decimal Net);
public sealed record ConsolidationSourcePeriod(Guid PeriodId, int CloseCycle);
public sealed record ConsolidationMember(Guid EntityId, Guid? ParentEntityId, string Name, string Currency, Guid PeriodId, int CloseCycle,
    ConsolidationSourcePeriod[] SourcePeriods);
public sealed record ConsolidationRow(Guid? EntityId, Guid? AccountId, string Code, string Name, string Type,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal FunctionalEnding,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal TranslatedEnding,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal AdjustmentEnding,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Ending,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal TranslatedActivity,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal AdjustmentActivity,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Activity);
public sealed record ConsolidationAttribution(Guid EntityId,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal EffectiveOwnershipPercent,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal NetAssets,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Profit,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal NciNetAssets,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal NciProfit);
public sealed record ConsolidationStatements(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal TrialBalanceDebit,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal TrialBalanceCredit,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Assets,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Liabilities,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Equity,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal CurrentAndPriorEarnings,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal TranslationReserve,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal NciEquity,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal ParentEquity,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Revenue,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Expense,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Profit,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal NciProfit,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal ParentProfit);
public sealed record ConsolidationReport(string Currency, DateOnly Month, ConsolidationMember[] Members,
    ConsolidationRow[] TrialBalance, ConsolidationStatements Statements, ConsolidationAttribution[] Attribution,
    ConsolidationAdjustment[] EliminationEntries);

public sealed class ConsolidationException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

public static class ConsolidationCalculation
{
    private const string CtaCode = "GROUP_CTA";
    private const string AcquisitionEquity = "GROUP_ACQUISITION_EQUITY";

    private sealed record Amounts(ConsolidationAccount Account, decimal Functional, decimal Ending, decimal Activity);

    public static ConsolidationReport Build(string currency, DateOnly month, ConsolidationMember[] members,
        ConsolidationAccount[] accounts, ConsolidationMovement[] movements, ConsolidationInput input,
        Func<IReadOnlyDictionary<(Guid EntityId, Guid AccountId), (decimal Ending, decimal Activity)>, ConsolidationAdjustment[]> eliminate,
        IReadOnlyDictionary<(Guid EntityId, int Year), Guid?>? closedYears = null)
    {
        closedYears ??= new Dictionary<(Guid EntityId, int Year), Guid?>();
        var ownership = Ownership(members, input.Ownership);
        var accountMap = accounts.ToDictionary(x => (x.EntityId, x.AccountId));
        var end = TenantCalendarMonth.ForDate(month).EndDate;
        var rates = new Dictionary<(Guid EntityId, string Kind, DateOnly Date), decimal>();
        foreach (var rate in input.Rates)
        {
            Require(rate is not null, 400, "consolidation_invalid_rate", "A rate row is missing.");
            Require(members.Any(m => m.EntityId == rate.EntityId && m.Currency != currency)
                && rate.Kind is "CLOSING" or "AVERAGE" or "HISTORICAL" && rate.Date <= end
                && (rate.Kind != "AVERAGE" || rate.Date.Day == 1)
                && (rate.Kind != "CLOSING" || rate.Date == end)
                && rate.Rate > 0 && rate.Rate < 10_000_000_000m && decimal.Round(rate.Rate, 8) == rate.Rate
                && Evidence(rate.Evidence) && rates.TryAdd((rate.EntityId, rate.Kind, rate.Date), rate.Rate),
                400, "consolidation_invalid_rate", "Rates must be evidenced, unique, positive, period-aligned and use at most eight decimals.");
        }

        var translated = new List<Amounts>();
        var reserves = new Dictionary<Guid, decimal>();
        foreach (var member in members)
        {
            var local = movements.Where(x => x.EntityId == member.EntityId).ToArray();
            Require(local.Sum(x => x.Net) == 0m, 409, "consolidation_source_unbalanced", $"The entity TB for {member.Name} is not balanced.");
            decimal Rate(string kind, DateOnly date) => member.Currency == currency ? 1m
                : rates.TryGetValue((member.EntityId, kind, date), out var rate) ? rate
                : throw new ConsolidationException(409, "consolidation_rate_missing", $"Supply the {kind} rate for {member.Name} on {date:yyyy-MM-dd}.");
            decimal Average(ConsolidationMovement line) => Rate("AVERAGE", new(line.Year, Math.Min(line.Month, 12), 1));
            var localAccounts = accounts.Where(x => x.EntityId == member.EntityId).ToArray();
            var pnl = local.Where(x => !x.YearEnd && IsPnl(accountMap[(x.EntityId, x.AccountId)].Type))
                .GroupBy(x => (x.AccountId, x.Year, x.Month))
                .Select(g => (g.Key, Amount: Translate(g.Sum(l => l.Net), Average(g.First())))).ToArray();
            var closing = local.Where(x => x.YearEnd).GroupBy(x => x.Year).ToDictionary(x => x.Key, x => x.ToArray());
            var transfers = new Dictionary<Guid, decimal>();
            var transferredYears = new HashSet<int>();
            foreach (var (key, mappedEquity) in closedYears.Where(x => x.Key.EntityId == member.EntityId))
            {
                var year = key.Year;
                var lines = closing.GetValueOrDefault(year) ?? [];
                var remaining = local.Where(l => l.Year == year && IsPnl(accountMap[(l.EntityId, l.AccountId)].Type))
                    .GroupBy(l => l.AccountId).Any(g => g.Sum(l => l.Net) != 0m);
                var closingEquity = lines.Where(x => accountMap[(x.EntityId, x.AccountId)].Type == GlAccountTypes.Equity)
                    .GroupBy(x => x.AccountId).Where(x => x.Sum(l => l.Net) != 0m).ToArray();
                Require(!remaining && closingEquity.Length <= 1 && lines.All(x =>
                    IsPnl(accountMap[(x.EntityId, x.AccountId)].Type) || accountMap[(x.EntityId, x.AccountId)].Type == GlAccountTypes.Equity),
                    409, "consolidation_unsupported_close", $"The year-end transfer in {member.Name}/{year} is not supported.");
                var total = pnl.Where(p => p.Key.Year == year).Sum(p => p.Amount);
                if (total != 0m)
                {
                    var destination = closingEquity.SingleOrDefault()?.Key ?? mappedEquity;
                    Require(destination.HasValue && accountMap.TryGetValue((member.EntityId, destination.Value), out var destinationAccount)
                        && destinationAccount.Type == GlAccountTypes.Equity, 409, "consolidation_unsupported_close",
                        $"The year-end transfer in {member.Name}/{year} has no retained earnings destination.");
                    transfers[destination!.Value] = transfers.GetValueOrDefault(destination.Value) + total;
                }
                transferredYears.Add(year);
            }
            var byAccount = local.ToLookup(x => x.AccountId);
            foreach (var account in localAccounts)
            {
                var relevant = byAccount[account.AccountId];
                var net = relevant.Sum(x => x.Net);
                var profit = IsPnl(account.Type);
                var contributions = pnl.Where(x => x.Key.AccountId == account.AccountId).ToArray();
                var active = profit ? contributions.Where(x => x.Key.Year == month.Year
                    && (x.Key.Month == month.Month || month.Month == 12 && x.Key.Month == 13)).Sum(x => x.Amount) : 0m;
                var ending = account.Type switch
                {
                    GlAccountTypes.Equity => relevant.Where(x => !x.YearEnd).GroupBy(x => x.Date)
                        .Select(g => (g.Key, Net: g.Sum(x => x.Net))).Where(g => g.Net != 0m)
                        .Sum(g => Translate(g.Net, Rate("HISTORICAL", g.Key))) + transfers.GetValueOrDefault(account.AccountId),
                    GlAccountTypes.Revenue or GlAccountTypes.Expense => contributions
                        .Where(x => !transferredYears.Contains(x.Key.Year))
                        .Sum(x => x.Amount),
                    _ => net == 0m ? 0m : Translate(net, Rate("CLOSING", end))
                };
                if (net != 0m || ending != 0m || active != 0m)
                    translated.Add(new(account, net, ending, active));
            }
            reserves[member.EntityId] = -translated.Where(x => x.Account.EntityId == member.EntityId).Sum(x => x.Ending);
        }

        var values = translated.ToDictionary(x => (x.Account.EntityId, x.Account.AccountId), x => (x.Ending, x.Activity));
        var entries = eliminate(values).Concat(input.AcquisitionEntries).ToArray();
        var references = new HashSet<string>(StringComparer.Ordinal);
        var adjustmentTotals = new Dictionary<(Guid? EntityId, Guid? AccountId), (decimal Ending, decimal Activity)>();
        decimal groupEquity = 0m;
        foreach (var entry in entries)
        {
            Require(entry is not null && entry.Lines is { Length: >= 2 } && Evidence(entry.Reference)
                && references.Add(entry.Reference) && Evidence(entry.Evidence), 400, "consolidation_invalid_adjustment", "Supply distinct, evidenced elimination entries.");
            var net = 0m;
            foreach (var line in entry.Lines)
            {
                Require(line is not null && Money(line.Debit) && Money(line.Credit)
                    && (line.Debit > 0m) != (line.Credit > 0m),
                    400, "consolidation_invalid_adjustment_line", "Every adjustment line needs exactly one positive four-decimal amount.");
                var signed = line.Debit - line.Credit;
                net += signed;
                if (line.GroupEquityCode == AcquisitionEquity && line.EntityId is null && line.AccountId is null)
                {
                    groupEquity += signed;
                    continue;
                }
                Require(line.GroupEquityCode is null && line.EntityId.HasValue && line.AccountId.HasValue
                    && accountMap.ContainsKey((line.EntityId.Value, line.AccountId.Value)), 400,
                    "consolidation_invalid_adjustment_account", "An adjustment can only use an account from a group member or the designated group equity account.");
                var key = (line.EntityId, line.AccountId);
                var prior = adjustmentTotals.GetValueOrDefault(key);
                // Acquisition adjustments are cumulative balance-sheet entries, not current-month trading activity.
                adjustmentTotals[key] = (prior.Ending + signed, prior.Activity);
            }
            Require(net == 0m, 400, "consolidation_unbalanced_adjustment", "Each elimination entry must independently balance.");
        }

        var rows = new List<ConsolidationRow>();
        foreach (var account in accounts)
        {
            var translatedAccount = translated.FirstOrDefault(x => x.Account == account);
            var (ending, activity) = adjustmentTotals.GetValueOrDefault((account.EntityId, account.AccountId));
            if (translatedAccount is null && ending == 0m && activity == 0m) continue;
            var source = translatedAccount?.Ending ?? 0m;
            var period = translatedAccount?.Activity ?? 0m;
            rows.Add(new(account.EntityId, account.AccountId, account.Code, account.Name, account.Type,
                translatedAccount?.Functional ?? 0m, source, ending, source + ending, period, activity, period + activity));
        }
        foreach (var member in members)
        {
            var amount = reserves[member.EntityId];
            if (amount != 0m)
                rows.Add(new(member.EntityId, null, CtaCode, "Currency translation reserve (OCI)", GlAccountTypes.Equity, 0m, amount, 0m, amount, 0m, 0m, 0m));
        }
        if (groupEquity != 0m)
            rows.Add(new(null, null, AcquisitionEquity, "Acquisition elimination equity", GlAccountTypes.Equity, 0m, 0m, groupEquity, groupEquity, 0m, 0m, 0m));

        var canceledInvestments = input.AcquisitionEntries.SelectMany(e => e.Lines)
            .Where(l => l.Credit > 0m && l.EntityId.HasValue).ToLookup(l => l.EntityId!.Value);
        var attribution = members.Select(m =>
        {
            var own = ownership[m.EntityId];
            var memberRows = translated.Where(r => r.Account.EntityId == m.EntityId).ToArray();
            var netAssets = memberRows.Where(r => r.Account.Type is GlAccountTypes.Asset or GlAccountTypes.Liability).Sum(r => r.Ending)
                - canceledInvestments[m.EntityId].Sum(l => l.Credit);
            var profit = -memberRows.Where(r => IsPnl(r.Account.Type)).Sum(r => r.Activity);
            return new ConsolidationAttribution(m.EntityId, own * 100m, netAssets, profit,
                Translate(netAssets, 1m - own), Translate(profit, 1m - own));
        }).ToArray();
        var debit = rows.Where(x => x.Ending > 0m).Sum(x => x.Ending);
        var credit = -rows.Where(x => x.Ending < 0m).Sum(x => x.Ending);
        var assets = rows.Where(x => x.Type == GlAccountTypes.Asset).Sum(x => x.Ending);
        var liabilities = -rows.Where(x => x.Type == GlAccountTypes.Liability).Sum(x => x.Ending);
        var equity = -rows.Where(x => x.Type == GlAccountTypes.Equity).Sum(x => x.Ending);
        var earnings = -rows.Where(x => IsPnl(x.Type)).Sum(x => x.Ending);
        Require(debit == credit && assets == liabilities + equity + earnings, 409, "consolidation_not_reconciled", "The consolidated statements do not reconcile.");
        var revenue = -rows.Where(x => x.Type == GlAccountTypes.Revenue).Sum(x => x.Activity);
        var expense = rows.Where(x => x.Type == GlAccountTypes.Expense).Sum(x => x.Activity);
        var nciAssets = attribution.Sum(x => x.NciNetAssets);
        var nciProfit = attribution.Sum(x => x.NciProfit);
        return new(currency, month, members, rows.ToArray(), new(debit, credit, assets, liabilities, equity, earnings,
            -reserves.Values.Sum(), nciAssets, equity + earnings - nciAssets, revenue, expense, revenue - expense,
            nciProfit, revenue - expense - nciProfit), attribution, entries);
    }

    private static Dictionary<Guid, decimal> Ownership(ConsolidationMember[] members, ConsolidationOwnershipInput[] rows)
    {
        var direct = new Dictionary<Guid, decimal>();
        var children = members.Where(x => x.ParentEntityId.HasValue).Select(x => x.EntityId).ToHashSet();
        foreach (var row in rows)
            Require(row is not null && children.Contains(row.ChildEntityId) && row.OwnershipPercent is > 50m and <= 100m
                && decimal.Round(row.OwnershipPercent, 6) == row.OwnershipPercent && Evidence(row.Evidence)
                && direct.TryAdd(row.ChildEntityId, row.OwnershipPercent / 100m),
                400, "consolidation_invalid_ownership", "Each controlled child needs one evidenced direct ownership percentage greater than 50% and no more than 100%.");
        Require(direct.Count == children.Count, 409, "consolidation_ownership_missing", "Supply ownership evidence for all controlled children.");
        var result = new Dictionary<Guid, decimal>();
        foreach (var member in members)
            result[member.EntityId] = member.ParentEntityId is { } parent ? result[parent] * direct[member.EntityId] : 1m;
        return result;
    }

    public static bool IsPnl(string type) => type is GlAccountTypes.Revenue or GlAccountTypes.Expense;
    public static decimal Translate(decimal amount, decimal rate) => decimal.Round(amount * rate, 4, MidpointRounding.AwayFromZero);
    public static bool Evidence(string? text) => !string.IsNullOrWhiteSpace(text) && text.Length <= 500;
    private static bool Money(decimal value) => value >= 0m && value < 100_000_000_000_000m && decimal.Round(value, 4) == value;
    internal static void Require([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool ok, int status, string code, string detail)
    {
        if (!ok) throw new ConsolidationException(status, code, detail);
    }
}
