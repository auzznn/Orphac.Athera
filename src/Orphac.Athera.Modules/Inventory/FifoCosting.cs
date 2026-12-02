namespace Orphac.Athera.Modules.Inventory;

internal readonly record struct FifoLayerBalance(
    Guid LayerId,
    long ReceiptSequence,
    decimal RemainingQuantity,
    decimal RemainingValue);

internal readonly record struct FifoLayerUse(Guid LayerId, decimal Quantity, decimal Value);

internal readonly record struct FifoReceiptCoverage(FifoLayerBalance Balance, decimal UnbilledQuantity);

internal readonly record struct FifoInvoiceDifference(
    decimal CoveredQuantity,
    decimal InventoryValue,
    decimal ExpenseValue,
    IReadOnlyList<FifoLayerUse> LayerAdjustments,
    decimal TransitValue = 0m);

/// <summary>
/// Calculates values for a single locked valuation pool. The caller supplies only layers
/// eligible for the transaction, including the receipt's own layers for invoice differences.
/// </summary>
internal static class FifoCosting
{
    public static IReadOnlyList<FifoLayerUse> Consume(
        IEnumerable<FifoLayerBalance> eligibleLayers,
        decimal quantity)
    {
        var remaining = Quantity(quantity);
        if (remaining <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Issue quantity must be positive.");
        }

        var uses = new List<FifoLayerUse>();
        foreach (var layer in OrderedBalances(eligibleLayers))
        {
            var taken = Math.Min(remaining, layer.RemainingQuantity);
            var value = taken == layer.RemainingQuantity
                ? layer.RemainingValue
                : Money(layer.RemainingValue * (taken / layer.RemainingQuantity));
            uses.Add(new FifoLayerUse(layer.LayerId, taken, value));
            remaining -= taken;
            if (remaining == 0m)
            {
                return uses;
            }
        }

        throw new InvalidOperationException("fifo_layer_quantity_insufficient: The eligible layers do not cover this quantity.");
    }

    public static FifoInvoiceDifference InvoiceDifference(
        IEnumerable<FifoReceiptCoverage> receiptLayers,
        decimal unbilledQuantity,
        decimal billedQuantity,
        decimal priceDifference)
    {
        var unbilled = Quantity(unbilledQuantity);
        var billed = Quantity(billedQuantity);
        if (billed <= 0m || billed > unbilled)
        {
            throw new ArgumentOutOfRangeException(nameof(billedQuantity), "Billing quantity must be positive and within the receipt's unbilled quantity.");
        }

        var receipts = receiptLayers.ToArray();
        var layers = OrderedBalances(receipts.Select(layer => layer.Balance));
        var quantities = receipts.ToDictionary(layer => layer.Balance.LayerId, layer => layer.UnbilledQuantity);
        if (receipts.Any(layer => layer.UnbilledQuantity < 0m ||
            layer.UnbilledQuantity > layer.Balance.RemainingQuantity ||
            layer.UnbilledQuantity != Quantity(layer.UnbilledQuantity)))
        {
            throw new InvalidOperationException("fifo_receipt_coverage_invalid: Unbilled layer coverage is invalid.");
        }

        var covered = quantities.Values.Sum();
        if (covered > unbilled)
        {
            throw new InvalidOperationException("fifo_receipt_coverage_invalid: Layer coverage exceeds the receipt's unbilled quantity.");
        }

        var billedCoverage = billed == unbilled ? covered : Quantity(covered * (billed / unbilled));
        var roundedDifference = Money(priceDifference);
        var target = Money(roundedDifference * (billedCoverage / billed));
        if (billedCoverage == 0m)
        {
            return new FifoInvoiceDifference(billedCoverage, 0m, roundedDifference, []);
        }

        var basisLeft = covered;
        var quantityLeft = billedCoverage;
        var targetLeft = target;
        var adjustments = new List<FifoLayerUse>();
        foreach (var layer in layers)
        {
            var basis = Math.Min(quantities[layer.LayerId], basisLeft);
            var assigned = basis == basisLeft ? quantityLeft : Quantity(quantityLeft * (basis / basisLeft));
            if (assigned > 0m)
            {
                var allocated = assigned == quantityLeft ? targetLeft : Money(targetLeft * (assigned / quantityLeft));
                adjustments.Add(new FifoLayerUse(layer.LayerId, assigned, Math.Max(allocated, -layer.RemainingValue)));
                quantityLeft -= assigned;
                targetLeft -= allocated;
            }

            basisLeft -= basis;
            if (quantityLeft == 0m)
            {
                break;
            }
        }

        var inventoryValue = adjustments.Sum(adjustment => adjustment.Value);
        return new FifoInvoiceDifference(billedCoverage, inventoryValue, roundedDifference - inventoryValue, adjustments);
    }

    private static FifoLayerBalance[] OrderedBalances(IEnumerable<FifoLayerBalance> layers)
    {
        var balances = layers.OrderBy(layer => layer.ReceiptSequence).ThenBy(layer => layer.LayerId).ToArray();
        var ids = new HashSet<Guid>();
        foreach (var layer in balances)
        {
            if (layer.LayerId == Guid.Empty || !ids.Add(layer.LayerId) || layer.ReceiptSequence <= 0 ||
                layer.RemainingQuantity < 0m || layer.RemainingQuantity != Quantity(layer.RemainingQuantity) ||
                layer.RemainingValue < 0m || layer.RemainingValue != Money(layer.RemainingValue) ||
                (layer.RemainingQuantity == 0m && layer.RemainingValue != 0m))
            {
                throw new InvalidOperationException("fifo_layer_balance_invalid: A layer balance is invalid or repeated.");
            }
        }

        return balances.Where(layer => layer.RemainingQuantity > 0m).ToArray();
    }

    private static decimal Quantity(decimal value) => decimal.Round(value, 6, MidpointRounding.AwayFromZero);
    private static decimal Money(decimal value) => decimal.Round(value, 4, MidpointRounding.AwayFromZero);
}
