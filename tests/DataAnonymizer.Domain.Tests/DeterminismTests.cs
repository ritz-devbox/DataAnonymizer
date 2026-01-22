using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Domain.Services;
using Xunit;

namespace DataAnonymizer.Domain.Tests;

public sealed class DeterminismTests
{
    [Fact]
    public async Task Tokenization_IsDeterministic_ForSameInput()
    {
        var key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
        var column = new ColumnSchema(0, "Email", ColumnDataType.Text);
        var cell = new DataCell("alice@example.com", "alice@example.com", ColumnDataType.Text);
        var input = new AnonymizationInput(column, cell, key, new NoiseSettings(0.05m));
        var algorithm = new TokenizationAlgorithm();

        var result1 = await algorithm.AnonymizeAsync(input, CancellationToken.None);
        var result2 = await algorithm.AnonymizeAsync(input, CancellationToken.None);

        Assert.Equal(result1.Cell.Raw, result2.Cell.Raw);
        Assert.NotNull(result1.MappingEntry);
    }

    [Fact]
    public async Task Hashing_IsDeterministic_ForSameInput()
    {
        var key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
        var column = new ColumnSchema(0, "Name", ColumnDataType.Text);
        var cell = new DataCell("Alice", "Alice", ColumnDataType.Text);
        var input = new AnonymizationInput(column, cell, key, new NoiseSettings(0.05m));
        var algorithm = new HashingAlgorithm();

        var result1 = await algorithm.AnonymizeAsync(input, CancellationToken.None);
        var result2 = await algorithm.AnonymizeAsync(input, CancellationToken.None);

        Assert.Equal(result1.Cell.Raw, result2.Cell.Raw);
    }

    [Fact]
    public async Task NoiseInjection_StaysWithinExpectedRange()
    {
        var key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
        var column = new ColumnSchema(0, "Amount", ColumnDataType.Decimal);
        var cell = new DataCell(100m, "100", ColumnDataType.Decimal);
        var input = new AnonymizationInput(column, cell, key, new NoiseSettings(0.10m));
        var algorithm = new NoiseInjectionAlgorithm();

        var result = await algorithm.AnonymizeAsync(input, CancellationToken.None);
        Assert.True(result.Cell.Value is decimal);
        var value = (decimal)result.Cell.Value!;

        Assert.InRange(value, 90m, 110m);
    }
}
