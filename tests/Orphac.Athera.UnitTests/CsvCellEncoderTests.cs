using Orphac.Athera.Modules.Exporting;

namespace Orphac.Athera.UnitTests;

public sealed class CsvCellEncoderTests
{
    [Theory]
    [InlineData("=SUM(A1:A2)")]
    [InlineData("+SUM(A1:A2)")]
    [InlineData("-SUM(A1:A2)")]
    [InlineData("@SUM(A1:A2)")]
    [InlineData("＝SUM(A1:A2)")]
    [InlineData("＋SUM(A1:A2)")]
    [InlineData("－SUM(A1:A2)")]
    [InlineData("＠SUM(A1:A2)")]
    [InlineData(" \t=SUM(A1:A2)")]
    [InlineData("\r\n@SUM(A1:A2)")]
    public void Encode_NeutralizesFormulaPrefixes(string value)
    {
        var encoded = CsvCellEncoder.Encode(value);

        Assert.StartsWith("\"'", encoded, StringComparison.Ordinal);
        Assert.EndsWith("\"", encoded, StringComparison.Ordinal);
        Assert.Contains(value, encoded, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Kas & Bank", "\"Kas & Bank\"")]
    [InlineData("Faktur \"sample\"", "\"Faktur \"\"sample\"\"\"")]
    [InlineData("'Already text", "\"'Already text\"")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Encode_PreservesOrdinaryTextAndCsvEscaping(string? value, string expected)
    {
        Assert.Equal(expected, CsvCellEncoder.Encode(value));
    }
}
