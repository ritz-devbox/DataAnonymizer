using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public sealed class TokenizationAlgorithm : IAnonymizationAlgorithm
{
    private readonly FormatPreservingEncoder _encoder = new();

    public AnonymizationStrategy Strategy => AnonymizationStrategy.Tokenization;

    public ValueTask<AnonymizationResult> AnonymizeAsync(
        AnonymizationInput input,
        CancellationToken cancellationToken)
    {
        if (input.Cell.IsNull)
        {
            return ValueTask.FromResult(new AnonymizationResult(input.Cell, null));
        }

        var seed = BuildSeed(input.Column.Name, input.Cell);
        var bytes = DeterministicPrf.Expand(input.Key, seed, 64);
        var (value, raw) = _encoder.EncodeToType(input.Cell, input.Column.DataType, bytes);
        var anonymized = new DataCell(value, raw, input.Column.DataType);

        var original = input.Cell.Raw ?? input.Cell.Value?.ToString() ?? string.Empty;
        var token = raw ?? string.Empty;
        var mapping = new MappingEntry(input.Column.Name, original, token);

        return ValueTask.FromResult(new AnonymizationResult(anonymized, mapping));
    }

    private static string BuildSeed(string columnName, DataCell cell)
    {
        var raw = cell.Raw ?? cell.Value?.ToString() ?? string.Empty;
        return $"{columnName}:{raw}";
    }
}
