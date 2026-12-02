namespace Orphac.Athera.Modules.Inventory;

internal readonly record struct StandardReceiptValue(decimal Inventory, decimal ReceiptAccrual, decimal PurchaseVariance);
internal readonly record struct StandardRevaluation(decimal OnHandDelta, decimal InTransitDelta);

internal readonly record struct LandedCostReceipt(
    Guid ReceiptLineId,
    decimal AllocationWeight,
    decimal EligibleQuantity,
    decimal OnHandQuantity,
    decimal InTransitQuantity);

internal readonly record struct LandedCostAllocation(
    Guid ReceiptLineId,
    decimal OnHand,
    decimal InTransit,
    decimal Expense)
{
    internal decimal Total => OnHand + InTransit + Expense;
}

internal static class StandardAndLandedCosting
{
    private const decimal MaxCarryingAmount = 99_999_999_999_999.9999m;

    internal static StandardReceiptValue ValueReceipt(decimal quantity, decimal actualCost, decimal standardUnitCost)
    {
        if (quantity <= 0m || actualCost < 0m || standardUnitCost <= 0m)
            throw new ArgumentOutOfRangeException(nameof(quantity), "A standard receipt needs positive quantity and standard cost, and nonnegative actual cost.");

        var inventory = Money(quantity * standardUnitCost);
        var accrual = Money(actualCost);
        return new StandardReceiptValue(inventory, accrual, Money(accrual - inventory));
    }

    internal static StandardRevaluation Revalue(
        decimal onHandQuantity,
        decimal onHandValue,
        decimal inTransitQuantity,
        decimal inTransitValue,
        decimal newStandardUnitCost)
    {
        if (onHandQuantity < 0m || onHandValue < 0m || inTransitQuantity < 0m || inTransitValue < 0m ||
            newStandardUnitCost <= 0m || (onHandQuantity == 0m && onHandValue != 0m) ||
            (inTransitQuantity == 0m && inTransitValue != 0m))
        {
            throw new InvalidOperationException("standard_revaluation_invalid: Quantity and carrying value must reconcile before revaluation.");
        }

        return new StandardRevaluation(
            Money(Money(onHandQuantity * newStandardUnitCost) - onHandValue),
            Money(Money(inTransitQuantity * newStandardUnitCost) - inTransitValue));
    }

    internal static IReadOnlyList<LandedCostAllocation> AllocateLandedCost(
        decimal functionalAmount,
        IEnumerable<LandedCostReceipt> receiptLines)
    {
        var amount = Money(functionalAmount);
        if (amount == 0m)
            throw new ArgumentOutOfRangeException(nameof(functionalAmount), "Landed cost must round to a nonzero carrying amount.");

        var receipts = receiptLines.OrderBy(receipt => receipt.ReceiptLineId).ToArray();
        if (receipts.Length == 0 || receipts.Select(receipt => receipt.ReceiptLineId).Distinct().Count() != receipts.Length ||
            receipts.Any(receipt => receipt.ReceiptLineId == Guid.Empty || receipt.AllocationWeight <= 0m ||
                                    receipt.EligibleQuantity <= 0m || receipt.OnHandQuantity < 0m || receipt.InTransitQuantity < 0m ||
                                    receipt.OnHandQuantity + receipt.InTransitQuantity > receipt.EligibleQuantity))
        {
            throw new InvalidOperationException("landed_cost_basis_invalid: Every distinct receipt must have a positive basis and reconciled quantities.");
        }

        var results = new List<LandedCostAllocation>(receipts.Length);
        var amountLeft = amount;
        var weightLeft = receipts.Sum(receipt => receipt.AllocationWeight);
        foreach (var receipt in receipts)
        {
            var share = Prorate(amountLeft, receipt.AllocationWeight, weightLeft);
            weightLeft -= receipt.AllocationWeight;
            amountLeft -= share;

            var onHand = Prorate(share, receipt.OnHandQuantity, receipt.EligibleQuantity);
            var transit = Prorate(share - onHand, receipt.InTransitQuantity, receipt.EligibleQuantity - receipt.OnHandQuantity);
            results.Add(new LandedCostAllocation(receipt.ReceiptLineId, onHand, transit, share - onHand - transit));
        }

        return results;
    }

    private static decimal Prorate(decimal amount, decimal portion, decimal basis) =>
        portion == 0m ? 0m : portion == basis ? amount : Money(amount * (portion / basis));

    private static decimal Money(decimal value)
    {
        var rounded = decimal.Round(value, 4, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded) > MaxCarryingAmount)
            throw new ArgumentOutOfRangeException(nameof(value), "The carrying amount exceeds the supported accounting precision.");

        return rounded;
    }
}
