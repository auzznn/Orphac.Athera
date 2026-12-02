using Orphac.Athera.Modules.Tax;

namespace Orphac.Athera.UnitTests;

public sealed class TaxRegisterTests
{
    [Fact]
    public void CsvPreservesExactSignedDecimalsAndNeutralizesSpreadsheetText()
    {
        var row = new TaxRegisterRow
        {
            SourceNumber = " =SUM(1,2)",
            EvidenceDocumentType = "Faktur \"sample\"",
            EvidenceReference = "\t@danger",
            BaseAmount = 90071992547409.1234m,
            TaxAmount = -0.0001m
        };
        var result = TaxRegister.ToCsv(row);
        Assert.Contains("\"' =SUM(1,2)\"", result);
        Assert.Contains("90071992547409.1234,-0.0001", result);
        Assert.Contains("\"Faktur \"\"sample\"\"\"", result);
        Assert.Contains("\"'\t@danger\"", result);
    }
}
