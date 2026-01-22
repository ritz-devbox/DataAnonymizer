using System.Globalization;
using System.Text.RegularExpressions;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public sealed class SchemaAnalyzer : ISchemaAnalyzer
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly Regex PhoneRegex = new(@"^\+?[0-9\-\s\(\)]+$", RegexOptions.Compiled);
    private static readonly Regex SsnRegex = new(@"^\d{3}-?\d{2}-?\d{4}$", RegexOptions.Compiled);
    private static readonly Regex GuidRegex = new(@"^[{(]?[0-9a-fA-F]{8}(-?[0-9a-fA-F]{4}){3}-?[0-9a-fA-F]{12}[)}]?$", RegexOptions.Compiled);

    public ValueTask<SchemaAnalysis> AnalyzeAsync(
        StructuredDataSet dataSet,
        int sampleSize,
        CancellationToken cancellationToken)
    {
        if (dataSet is null) throw new ArgumentNullException(nameof(dataSet));

        var sampleRows = dataSet.Rows.Take(Math.Max(1, sampleSize)).ToList();
        var classifications = new List<ColumnClassification>(dataSet.Columns.Count);

        foreach (var column in dataSet.Columns)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var values = new List<string>();
            foreach (var row in sampleRows)
            {
                if (column.Index >= row.Cells.Count)
                {
                    continue;
                }

                var cell = row.Cells[column.Index];
                if (cell.IsNull)
                {
                    continue;
                }

                var raw = cell.Raw ?? cell.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    values.Add(raw);
                }
            }

            var dataType = InferDataType(values);
            var (suggested, reason) = SuggestStrategy(column.Name, dataType, values);
            var schema = new ColumnSchema(column.Index, column.Name, dataType);
            classifications.Add(new ColumnClassification(schema, suggested, reason));
        }

        return ValueTask.FromResult(new SchemaAnalysis(classifications));
    }

    private static ColumnDataType InferDataType(IReadOnlyList<string> values)
    {
        if (values.Count == 0)
        {
            return ColumnDataType.Unknown;
        }

        var allInt = true;
        var allDecimal = true;
        var allDate = true;
        var allBool = true;

        foreach (var value in values)
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            {
                allInt = false;
            }

            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            {
                allDecimal = false;
            }

            if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out _))
            {
                allDate = false;
            }

            if (!bool.TryParse(value, out _))
            {
                allBool = false;
            }
        }

        if (allInt) return ColumnDataType.Integer;
        if (allDecimal) return ColumnDataType.Decimal;
        if (allDate) return ColumnDataType.Date;
        if (allBool) return ColumnDataType.Boolean;
        return ColumnDataType.Text;
    }

    private static (AnonymizationStrategy Strategy, string? Reason) SuggestStrategy(
        string columnName,
        ColumnDataType dataType,
        IReadOnlyList<string> values)
    {
        var normalized = columnName.Trim().ToLowerInvariant();
        if (IsSensitiveName(normalized))
        {
            return (AnonymizationStrategy.Tokenization, "Sensitive column name");
        }

        if (values.Any(IsSensitiveValue))
        {
            return (AnonymizationStrategy.Tokenization, "Sensitive value pattern");
        }

        if (normalized.Contains("id") || values.Any(v => GuidRegex.IsMatch(v)))
        {
            return (AnonymizationStrategy.Tokenization, "Identifier-like column");
        }

        return dataType switch
        {
            ColumnDataType.Integer or ColumnDataType.Decimal => (AnonymizationStrategy.NoiseInjection, "Numeric column"),
            ColumnDataType.Date => (AnonymizationStrategy.NoiseInjection, "Date-like column"),
            ColumnDataType.Boolean => (AnonymizationStrategy.Hashing, "Boolean column"),
            ColumnDataType.Text => (AnonymizationStrategy.Hashing, "Text column"),
            _ => (AnonymizationStrategy.Redaction, "Unknown column type")
        };
    }

    private static bool IsSensitiveName(string normalized)
    {
        return normalized.Contains("name")
               || normalized.Contains("email")
               || normalized.Contains("phone")
               || normalized.Contains("ssn")
               || normalized.Contains("dob")
               || normalized.Contains("address")
               || normalized.Contains("zip")
               || normalized.Contains("postal")
               || normalized.Contains("passport")
               || normalized.Contains("mrn")
               || normalized.Contains("patient")
               || normalized.Contains("account")
               || normalized.Contains("iban")
               || normalized.Contains("credit")
               || normalized.Contains("card");
    }

    private static bool IsSensitiveValue(string value)
    {
        return EmailRegex.IsMatch(value)
               || SsnRegex.IsMatch(value)
               || (PhoneRegex.IsMatch(value) && value.Count(char.IsDigit) >= 7);
    }
}
