using System.Globalization;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public sealed class NoiseInjectionAlgorithm : IAnonymizationAlgorithm
{
    public AnonymizationStrategy Strategy => AnonymizationStrategy.NoiseInjection;

    public ValueTask<AnonymizationResult> AnonymizeAsync(
        AnonymizationInput input,
        CancellationToken cancellationToken)
    {
        if (input.Cell.IsNull)
        {
            return ValueTask.FromResult(new AnonymizationResult(input.Cell, null));
        }

        var (value, raw) = ApplyNoise(input);
        var anonymized = new DataCell(value, raw, input.Column.DataType);
        return ValueTask.FromResult(new AnonymizationResult(anonymized, null));
    }

    private static (object? Value, string? Raw) ApplyNoise(AnonymizationInput input)
    {
        var seed = $"{input.Column.Name}:{input.Cell.Raw ?? input.Cell.Value?.ToString() ?? string.Empty}";
        var unit = DeterministicPrf.NextUnitDouble(input.Key, seed);
        var factor = (decimal)(unit * 2d - 1d);
        var maxPercent = Math.Max(0m, input.NoiseSettings.MaxPercent);

        return input.Column.DataType switch
        {
            ColumnDataType.Integer => ApplyIntegerNoise(input.Cell, factor, maxPercent),
            ColumnDataType.Decimal => ApplyDecimalNoise(input.Cell, factor, maxPercent),
            ColumnDataType.Date => ApplyDateNoise(input.Cell, factor, maxPercent),
            _ => (input.Cell.Value, input.Cell.Raw)
        };
    }

    private static (object? Value, string? Raw) ApplyIntegerNoise(DataCell cell, decimal factor, decimal maxPercent)
    {
        if (!TryToLong(cell.Value, out var original))
        {
            return (cell.Value, cell.Raw);
        }

        var maxDelta = Math.Max(1m, Math.Abs(original) * maxPercent);
        var delta = (long)Math.Round(maxDelta * factor, MidpointRounding.AwayFromZero);
        var value = original + delta;
        return (value, value.ToString(CultureInfo.InvariantCulture));
    }

    private static (object? Value, string? Raw) ApplyDecimalNoise(DataCell cell, decimal factor, decimal maxPercent)
    {
        if (!TryToDecimal(cell.Value, out var original))
        {
            return (cell.Value, cell.Raw);
        }

        var maxDelta = Math.Max(0.01m, Math.Abs(original) * maxPercent);
        var delta = maxDelta * factor;
        var value = original + delta;
        return (value, value.ToString(CultureInfo.InvariantCulture));
    }

    private static (object? Value, string? Raw) ApplyDateNoise(DataCell cell, decimal factor, decimal maxPercent)
    {
        if (!TryToDate(cell.Value, out var original))
        {
            return (cell.Value, cell.Raw);
        }

        var maxDays = Math.Max(1, (int)Math.Round(365m * maxPercent, MidpointRounding.AwayFromZero));
        var deltaDays = (int)Math.Round(maxDays * factor, MidpointRounding.AwayFromZero);
        var value = original.AddDays(deltaDays);
        return (value, value.ToString("O", CultureInfo.InvariantCulture));
    }

    private static bool TryToLong(object? value, out long result)
    {
        if (value is long longValue)
        {
            result = longValue;
            return true;
        }

        if (value is int intValue)
        {
            result = intValue;
            return true;
        }

        return long.TryParse(value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
    }

    private static bool TryToDecimal(object? value, out decimal result)
    {
        if (value is decimal decimalValue)
        {
            result = decimalValue;
            return true;
        }

        if (value is double doubleValue)
        {
            result = (decimal)doubleValue;
            return true;
        }

        return decimal.TryParse(value?.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out result);
    }

    private static bool TryToDate(object? value, out DateTime result)
    {
        if (value is DateTime dateValue)
        {
            result = dateValue;
            return true;
        }

        return DateTime.TryParse(value?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out result);
    }
}
