using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Infrastructure.FileIO;
using Xunit;

namespace DataAnonymizer.Infrastructure.Tests;

public sealed class CsvFileRepositoryTests
{
    [Fact]
    public async Task WriteThenRead_RoundTripsValues()
    {
        var repository = new CsvFileRepository();
        var tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.csv");

        var dataSet = new StructuredDataSet(
            Guid.NewGuid(),
            new List<ColumnSchema>
            {
                new(0, "Name", ColumnDataType.Text),
                new(1, "Amount", ColumnDataType.Decimal)
            },
            new List<DataRow>
            {
                new(new[]
                {
                    new DataCell("Alice", "Alice", ColumnDataType.Text),
                    new DataCell("123.45", "123.45", ColumnDataType.Decimal)
                })
            });

        try
        {
            await repository.WriteAsync(dataSet, tempPath, CancellationToken.None);
            var read = await repository.ReadAsync(tempPath, CancellationToken.None);

            Assert.Equal(2, read.Columns.Count);
            Assert.Equal("Name", read.Columns[0].Name);
            Assert.Equal("Amount", read.Columns[1].Name);
            Assert.Single(read.Rows);
            Assert.Equal("Alice", read.Rows[0].Cells[0].Raw);
            Assert.Equal("123.45", read.Rows[0].Cells[1].Raw);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
