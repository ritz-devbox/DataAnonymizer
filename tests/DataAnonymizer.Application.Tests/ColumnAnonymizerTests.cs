using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Application.Services;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Domain.Services;
using Xunit;

namespace DataAnonymizer.Application.Tests;

public sealed class ColumnAnonymizerTests
{
    [Fact]
    public async Task AnonymizeAsync_UsesStrategyAndReturnsMappingForTokenization()
    {
        var keyStore = new FixedKeyStore();
        var algorithms = new IAnonymizationAlgorithm[]
        {
            new TokenizationAlgorithm()
        };

        var anonymizer = new ColumnAnonymizer(algorithms, keyStore);
        var column = new ColumnAnonymization(0, "Email", ColumnDataType.Text, AnonymizationStrategy.Tokenization);
        var cell = new DataCell("alice@example.com", "alice@example.com", ColumnDataType.Text);

        var (resultCell, mapping) = await anonymizer.AnonymizeAsync(
            column,
            cell,
            new NoiseSettings(0.05m),
            CancellationToken.None);

        Assert.NotNull(mapping);
        Assert.Equal("Email", mapping!.ColumnName);
        Assert.NotEqual(cell.Raw, resultCell.Raw);
    }

    [Fact]
    public async Task AnonymizeAsync_ReturnsOriginal_WhenStrategyIsNone()
    {
        var anonymizer = new ColumnAnonymizer(Array.Empty<IAnonymizationAlgorithm>(), new FixedKeyStore());
        var column = new ColumnAnonymization(0, "Name", ColumnDataType.Text, AnonymizationStrategy.None);
        var cell = new DataCell("Alice", "Alice", ColumnDataType.Text);

        var (resultCell, mapping) = await anonymizer.AnonymizeAsync(
            column,
            cell,
            new NoiseSettings(0.05m),
            CancellationToken.None);

        Assert.Equal(cell.Raw, resultCell.Raw);
        Assert.Null(mapping);
    }

    private sealed class FixedKeyStore : IKeyStore
    {
        private readonly byte[] _key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();

        public ValueTask<byte[]> GetOrCreateKeyAsync(string purpose, CancellationToken cancellationToken)
            => ValueTask.FromResult(_key);
    }
}
