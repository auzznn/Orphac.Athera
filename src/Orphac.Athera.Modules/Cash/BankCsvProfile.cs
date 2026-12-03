using System.Globalization;
using Microsoft.VisualBasic.FileIO;

namespace Orphac.Athera.Modules.Cash;

public sealed record BankCsvProfile(
    string Delimiter,
    string DateFormat,
    string DecimalSeparator,
    string DateColumn,
    string DirectionColumn,
    string AmountColumn,
    string ReferenceColumn,
    string DebitValue,
    string CreditValue,
    string? CounterpartyColumn = null,
    string? DescriptionColumn = null)
{
    public void Validate()
    {
        if (Delimiter is not ("," or ";" or "\t") || DecimalSeparator is not ("." or ",") ||
            DateFormat is not ("yyyy-MM-dd" or "dd/MM/yyyy" or "MM/dd/yyyy" or "dd-MM-yyyy"))
            throw new ArgumentException("Unsupported CSV delimiter, decimal separator or date format.");
        if (string.IsNullOrWhiteSpace(DebitValue) || string.IsNullOrWhiteSpace(CreditValue) ||
            string.Equals(DebitValue.Trim(), CreditValue.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("CSV debit and credit values must be distinct and nonblank.");
        string?[] columns = [DateColumn, DirectionColumn, AmountColumn, ReferenceColumn, CounterpartyColumn, DescriptionColumn];
        var names = columns.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!.Trim()).ToList();
        if (columns.Take(4).Any(string.IsNullOrWhiteSpace) ||
            names.Any(c => c.Length > 160) || names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count ||
            DebitValue.Length > 40 || CreditValue.Length > 40)
            throw new ArgumentException("CSV columns must be distinct and required column names cannot be blank.");
    }

    public IReadOnlyList<BankStatementLineInput> Parse(string csv)
    {
        Validate();
        BankStatementImportLimits.ValidateCsvContent(csv);
        BankStatementImportLimits.ValidateCsvShape(csv, Delimiter[0]);
        using var parser = new TextFieldParser(new StringReader(csv.TrimStart('\uFEFF')));
        parser.SetDelimiters(Delimiter);
        parser.HasFieldsEnclosedInQuotes = true;
        try
        {
            var header = parser.ReadFields() ?? throw new ArgumentException("A CSV header is required.");
            BankStatementImportLimits.ValidateCsvRecord(header, 1);
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < header.Length; i++)
                if (string.IsNullOrWhiteSpace(header[i]) || !columns.TryAdd(header[i].Trim(), i))
                    throw new ArgumentException("CSV headers must be nonblank and unique.");

            int Find(string? name) => !string.IsNullOrWhiteSpace(name) && columns.TryGetValue(name.Trim(), out var index)
                ? index : throw new ArgumentException("A mapped CSV column was not found in the header.");
            var date = Find(DateColumn);
            var direction = Find(DirectionColumn);
            var amount = Find(AmountColumn);
            var reference = Find(ReferenceColumn);
            var required = new[] { date, direction, amount, reference };
            int? FindOptional(string? name, string canonical, string? other)
            {
                if (name is not null && string.IsNullOrWhiteSpace(name))
                    return null;
                if (!string.IsNullOrWhiteSpace(name) && !string.Equals(name.Trim(), canonical, StringComparison.OrdinalIgnoreCase))
                    return Find(name);
                return columns.TryGetValue(canonical, out var index) && !required.Contains(index) &&
                    !string.Equals(other?.Trim(), canonical, StringComparison.OrdinalIgnoreCase) ? index : null;
            }
            var counterparty = FindOptional(CounterpartyColumn, "Counterparty", DescriptionColumn);
            var description = FindOptional(DescriptionColumn, "Description", CounterpartyColumn);
            var numberFormat = new NumberFormatInfo { NumberDecimalSeparator = DecimalSeparator };
            var lines = new List<BankStatementLineInput>();
            while (!parser.EndOfData)
            {
                var rowNumber = parser.LineNumber;
                var row = parser.ReadFields();
                if (row is null) break;
                BankStatementImportLimits.ValidateCsvRecord(row, rowNumber);
                if (row.Length != header.Length ||
                    !DateOnly.TryParseExact(row[date], DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var valueDate) ||
                    !decimal.TryParse(row[amount], NumberStyles.AllowDecimalPoint, numberFormat, out var value))
                    throw new ArgumentException($"Invalid date, amount or column count in CSV row {rowNumber}.");
                var dir = string.Equals(row[direction], DebitValue.Trim(), StringComparison.OrdinalIgnoreCase)
                    ? BankStatementLineDirections.Debit
                    : string.Equals(row[direction], CreditValue.Trim(), StringComparison.OrdinalIgnoreCase)
                        ? BankStatementLineDirections.Credit
                        : throw new ArgumentException($"Unrecognized direction in CSV row {rowNumber}.");
                BankStatementImportLimits.ValidateRowCount(lines.Count + 1);
                var line = new BankStatementLineInput(
                    valueDate,
                    dir,
                    value,
                    row[reference],
                    counterparty is int cp ? row[cp] : null,
                    description is int d && !string.IsNullOrWhiteSpace(row[d]) ? row[d] : $"{dir} {row[reference]}");
                BankStatementImportLimits.ValidateLine(line);
                lines.Add(line);
            }
            return lines;
        }
        catch (MalformedLineException ex)
        {
            throw new ArgumentException($"Malformed CSV quoting near row {ex.LineNumber}.", ex);
        }
    }
}
