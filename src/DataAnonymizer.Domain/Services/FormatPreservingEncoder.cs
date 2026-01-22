using System.Globalization;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public sealed class FormatPreservingEncoder
{
    private static readonly char[] Digits = "0123456789".ToCharArray();
    private static readonly char[] UpperLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();
    private static readonly char[] LowerLetters = "abcdefghijklmnopqrstuvwxyz".ToCharArray();

    public (object? Value, string? Raw) EncodeToType(
        DataCell cell,
        ColumnDataType dataType,
        byte[] bytes)
    {
        if (cell.IsNull)
        {
            return (null, null);
        }

        var source = cell.Raw ?? Convert.ToString(cell.Value, CultureInfo.InvariantCulture) ?? string.Empty;
        var encoded = EncodePreservingPattern(source, bytes);

        return dataType switch
        {
            ColumnDataType.Integer => TryParseLong(encoded, cell.Value),
            ColumnDataType.Decimal => TryParseDecimal(encoded, cell.Value),
            ColumnDataType.Boolean => TryParseBool(encoded, cell.Value),
            ColumnDataType.Date => TryParseDate(encoded, cell.Value),
            _ => (encoded, encoded)
        };
    }

    private static (object? Value, string? Raw) TryParseLong(string encoded, object? fallback)
    {
        if (long.TryParse(encoded, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return (value, encoded);
        }

        return (fallback, encoded);
    }

    private static (object? Value, string? Raw) TryParseDecimal(string encoded, object? fallback)
    {
        if (decimal.TryParse(encoded, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            return (value, encoded);
        }

        return (fallback, encoded);
    }

    private static (object? Value, string? Raw) TryParseBool(string encoded, object? fallback)
    {
        if (bool.TryParse(encoded, out var value))
        {
            return (value, encoded);
        }

        return (fallback, encoded);
    }

    private static (object? Value, string? Raw) TryParseDate(string encoded, object? fallback)
    {
        if (DateTime.TryParse(encoded, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var value))
        {
            return (value, encoded);
        }

        return (fallback, encoded);
    }

    private static string EncodePreservingPattern(string source, byte[] bytes)
    {
        if (string.IsNullOrEmpty(source))
        {
            return source;
        }

        var chars = source.ToCharArray();
        var byteIndex = 0;

        for (var i = 0; i < chars.Length; i++)
        {
            var current = chars[i];
            if (char.IsDigit(current))
            {
                chars[i] = Digits[bytes[byteIndex++ % bytes.Length] % Digits.Length];
                continue;
            }

            if (char.IsLetter(current))
            {
                var letters = char.IsUpper(current) ? UpperLetters : LowerLetters;
                chars[i] = letters[bytes[byteIndex++ % bytes.Length] % letters.Length];
                continue;
            }

            // Preserve punctuation/whitespace characters to keep formatting stable.
        }

        return new string(chars);
    }
}
