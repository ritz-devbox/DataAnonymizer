using System.Globalization;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public sealed class RedactionAlgorithm : IAnonymizationAlgorithm
{
    public AnonymizationStrategy Strategy => AnonymizationStrategy.Redaction;

    public ValueTask<AnonymizationResult> AnonymizeAsync(
        AnonymizationInput input,
        CancellationToken cancellationToken)
    {
        if (input.Cell.IsNull)
        {
            return ValueTask.FromResult(new AnonymizationResult(input.Cell, null));
        }

        var (value, raw) = Redact(input.Cell, input.Column.DataType);
        var redacted = new DataCell(value, raw, input.Column.DataType);
        return ValueTask.FromResult(new AnonymizationResult(redacted, null));
    }

    private static (object? Value, string? Raw) Redact(DataCell cell, ColumnDataType dataType)
    {
        return dataType switch
        {
            ColumnDataType.Integer => (0L, "0"),
            ColumnDataType.Decimal => (0m, "0"),
            ColumnDataType.Boolean => (false, "false"),
            ColumnDataType.Date => (DateTime.UnixEpoch, DateTime.UnixEpoch.ToString("O", CultureInfo.InvariantCulture)),
            _ => RedactText(cell)
        };
    }

    private static (object? Value, string? Raw) RedactText(DataCell cell)
    {
        var source = cell.Raw ?? cell.Value?.ToString() ?? string.Empty;
        var redacted = source.Length == 0 ? "***" : new string('*', source.Length);
        return (redacted, redacted);
    }
}
