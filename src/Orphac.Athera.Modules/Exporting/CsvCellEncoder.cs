namespace Orphac.Athera.Modules.Exporting;

/// <summary>
/// Encodes untrusted text as an RFC 4180 CSV field that remains inert in spreadsheet clients.
/// A leading apostrophe neutralizes formula-like values; every original character is otherwise
/// preserved, with embedded double quotes escaped by doubling them.
/// </summary>
internal static class CsvCellEncoder
{
    public static string Encode(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var content = value.AsSpan().TrimStart();
        var unsafePrefix = value[0] is '\t' or '\r' or '\n'
            || (!content.IsEmpty && content[0] is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠');

        return "\"" + (unsafePrefix ? "'" : string.Empty)
            + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}
