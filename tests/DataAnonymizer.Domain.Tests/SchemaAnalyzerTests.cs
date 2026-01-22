using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Domain.Services;
using Xunit;

namespace DataAnonymizer.Domain.Tests;

public sealed class SchemaAnalyzerTests
{
    [Fact]
    public async Task AnalyzeAsync_InfersStrategies_FromNamesAndTypes()
    {
        var dataSet = new StructuredDataSet(
            Guid.NewGuid(),
            new List<ColumnSchema>
            {
                new(0, "Name", ColumnDataType.Unknown),
                new(1, "Email", ColumnDataType.Unknown),
                new(2, "Amount", ColumnDataType.Unknown),
                new(3, "OrderId", ColumnDataType.Unknown)
            },
            new List<DataRow>
            {
                new(new[]
                {
                    new DataCell("Alice", "Alice", ColumnDataType.Unknown),
                    new DataCell("alice@example.com", "alice@example.com", ColumnDataType.Unknown),
                    new DataCell("123.45", "123.45", ColumnDataType.Unknown),
                    new DataCell("550e8400-e29b-41d4-a716-446655440000", "550e8400-e29b-41d4-a716-446655440000", ColumnDataType.Unknown)
                })
            });

        var analyzer = new SchemaAnalyzer();
        var analysis = await analyzer.AnalyzeAsync(dataSet, 10, CancellationToken.None);

        var name = analysis.Columns.Single(c => c.Column.Name == "Name");
        Assert.Equal(AnonymizationStrategy.Tokenization, name.SuggestedStrategy);

        var email = analysis.Columns.Single(c => c.Column.Name == "Email");
        Assert.Equal(AnonymizationStrategy.Tokenization, email.SuggestedStrategy);

        var amount = analysis.Columns.Single(c => c.Column.Name == "Amount");
        Assert.Equal(AnonymizationStrategy.NoiseInjection, amount.SuggestedStrategy);

        var orderId = analysis.Columns.Single(c => c.Column.Name == "OrderId");
        Assert.Equal(AnonymizationStrategy.Tokenization, orderId.SuggestedStrategy);
    }
}
