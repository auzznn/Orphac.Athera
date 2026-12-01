using Orphac.Athera.Modules.GeneralLedger;
using Orphac.Athera.Modules.Platform;

namespace Orphac.Athera.UnitTests;

public sealed class S28CurrencyFoundationUnitTests
{
    [Fact]
    public void S28_UNIT_01_PayloadHashPreservesV1AndV2AndVersionsV3ForFxLines()
    {
        var date = new DateOnly(2026, 9, 15);
        var a1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var a2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var dept = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var v1Lines = new[]
        {
            new GlJournalLineInput(a1, "Dr", 160_000m, 0m),
            new GlJournalLineInput(a2, "Cr", 0m, 160_000m)
        };
        var v2Lines = new[]
        {
            new GlJournalLineInput(a1, "Dr", 160_000m, 0m, DepartmentId: dept),
            new GlJournalLineInput(a2, "Cr", 0m, 160_000m)
        };
        var v3Lines = new[]
        {
            new GlJournalLineInput(a1, "Dr", 160_000m, 0m, TransactionCurrencyCode: "USD", ExchangeRate: 16_000m, TransactionDebitAmount: 10m, TransactionCreditAmount: 0m),
            new GlJournalLineInput(a2, "Cr", 0m, 160_000m, TransactionCurrencyCode: "USD", ExchangeRate: 16_000m, TransactionDebitAmount: 0m, TransactionCreditAmount: 10m)
        };
        var v3RateChanged = new[]
        {
            new GlJournalLineInput(a1, "Dr", 160_000m, 0m, TransactionCurrencyCode: "USD", ExchangeRate: 16_001m, TransactionDebitAmount: 10m, TransactionCreditAmount: 0m),
            new GlJournalLineInput(a2, "Cr", 0m, 160_000m, TransactionCurrencyCode: "USD", ExchangeRate: 16_001m, TransactionDebitAmount: 0m, TransactionCreditAmount: 10m)
        };

        var h1 = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null, v1Lines);
        var h2 = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null, v2Lines);
        var h3 = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null, v3Lines);
        var h3Diff = GlPostingHash.ComputePayloadHash(date, "IDR", JournalEntryKinds.Standard, null, v3RateChanged);

        Assert.NotEqual(h1, h2);
        Assert.NotEqual(h1, h3);
        Assert.NotEqual(h2, h3);
        Assert.NotEqual(h3, h3Diff);

        // Request hash v3 sensitivity
        var reqH1 = JournalRequestPayloadHash.Compute("REF-1", JournalRequestKinds.Standard, date, "IDR", "Desc", null, null, v1Lines);
        var reqH3 = JournalRequestPayloadHash.Compute("REF-1", JournalRequestKinds.Standard, date, "USD", "Desc", null, null, v3Lines);
        Assert.NotEqual(reqH1, reqH3);
    }

    [Fact]
    public void S28_UNIT_02_ExchangeRateFourEyesConversionAndNonMonetaryAccountGuard()
    {
        var now = DateTimeOffset.UtcNow;
        var tenantId = Guid.NewGuid();
        var preparer = Guid.NewGuid();
        var approver = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => ExchangeRate.CreateDraft(
            Guid.NewGuid(), tenantId, "USD", "USD", ExchangeRateTypes.Accounting, new DateOnly(2026, 9, 1), 1m, "Self", preparer, now));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExchangeRate.CreateDraft(
            Guid.NewGuid(), tenantId, "USD", "IDR", ExchangeRateTypes.Accounting, new DateOnly(2026, 9, 1), 0m, "Zero", preparer, now));

        var rate = ExchangeRate.CreateDraft(
            Guid.NewGuid(), tenantId, "USD", "IDR", ExchangeRateTypes.Tax, new DateOnly(2026, 9, 1), 16_123.45678912m, "KMK-123/2026", preparer, now);
        Assert.Equal(ExchangeRateStatuses.Draft, rate.Status);

        var selfEx = Assert.Throws<InvalidOperationException>(() => rate.Approve(preparer, now.AddMinutes(1)));
        Assert.Contains("four_eyes_violation", selfEx.Message);

        rate.Approve(approver, now.AddMinutes(2));
        Assert.Equal(ExchangeRateStatuses.Approved, rate.Status);
        Assert.Equal(approver, rate.ApprovedByUserId);

        Assert.Equal(1_612_345.6789m, FxConversion.ConvertToFunctional(100m, rate.Rate, 4));
        Assert.Equal(1_612_345.68m, FxConversion.ConvertToFunctional(100m, rate.Rate, 2));

        // Non-monetary inventory account cannot be flagged for period-end FX revaluation (OD-18).
        var invAcc = GlAccount.Create(Guid.NewGuid(), tenantId, Guid.NewGuid(), "1300", "Persediaan", GlAccountTypes.Asset, GlAccountCategories.InventoryAsset, null, true, true, now);
        var invEx = Assert.Throws<InvalidOperationException>(() => invAcc.ConfigureForeignCurrency("USD", true, now));
        Assert.Contains("fx_revaluation_non_monetary_account", invEx.Message);

        var bankUsd = GlAccount.Create(Guid.NewGuid(), tenantId, Guid.NewGuid(), "1115", "Bank USD", GlAccountTypes.Asset, GlAccountCategories.CashBank, null, true, false, now);
        bankUsd.ConfigureForeignCurrency("USD", true, now);
        Assert.Equal("USD", bankUsd.CurrencyCode);
        Assert.True(bankUsd.RevalueAtPeriodEnd);
    }
}
