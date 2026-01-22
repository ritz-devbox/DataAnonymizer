using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Domain.Services;

namespace DataAnonymizer.Application.Services;

public sealed class ColumnAnonymizer
{
    private readonly IReadOnlyDictionary<AnonymizationStrategy, IAnonymizationAlgorithm> _algorithms;
    private readonly IKeyStore _keyStore;

    public ColumnAnonymizer(IEnumerable<IAnonymizationAlgorithm> algorithms, IKeyStore keyStore)
    {
        _algorithms = algorithms.ToDictionary(a => a.Strategy);
        _keyStore = keyStore ?? throw new ArgumentNullException(nameof(keyStore));
    }

    public async ValueTask<(DataCell Cell, MappingEntry? Mapping)> AnonymizeAsync(
        ColumnAnonymization column,
        DataCell cell,
        NoiseSettings noiseSettings,
        CancellationToken cancellationToken)
    {
        if (column.Strategy == AnonymizationStrategy.None)
        {
            return (cell, null);
        }

        if (!_algorithms.TryGetValue(column.Strategy, out var algorithm))
        {
            throw new InvalidOperationException($"No algorithm registered for {column.Strategy}.");
        }

        var key = await _keyStore.GetOrCreateKeyAsync($"anonymization:{column.Strategy}", cancellationToken);
        var schema = new ColumnSchema(column.ColumnIndex, column.ColumnName, column.DataType);
        var input = new AnonymizationInput(schema, cell, key, noiseSettings);
        var result = await algorithm.AnonymizeAsync(input, cancellationToken);
        return (result.Cell, result.MappingEntry);
    }
}
