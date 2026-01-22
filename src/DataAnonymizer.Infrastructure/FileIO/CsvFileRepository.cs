using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Infrastructure.FileIO;

public sealed class CsvFileRepository : IFileRepository
{
    private static readonly CsvConfiguration CsvConfig = new(CultureInfo.InvariantCulture)
    {
        HasHeaderRecord = true,
        TrimOptions = TrimOptions.Trim,
        IgnoreBlankLines = true,
        BadDataFound = null
    };

    public async ValueTask<StructuredDataSet> ReadAsync(string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is required.", nameof(path));

        await using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, CsvConfig);

        if (!await csv.ReadAsync())
        {
            throw new InvalidOperationException("CSV file is empty.");
        }

        if (!csv.ReadHeader())
        {
            throw new InvalidOperationException("CSV header is missing.");
        }

        var headers = csv.HeaderRecord ?? Array.Empty<string>();
        var columns = headers
            .Select((header, index) => new ColumnSchema(index, header, ColumnDataType.Unknown))
            .ToList();

        var rows = new List<DataRow>();
        while (await csv.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cells = new DataCell[headers.Length];
            for (var i = 0; i < headers.Length; i++)
            {
                var value = csv.GetField(i);
                cells[i] = new DataCell(value, value, ColumnDataType.Unknown);
            }

            rows.Add(new DataRow(cells));
        }

        var dataSetId = DataSetIdGenerator.FromPath(path);
        return new StructuredDataSet(dataSetId, columns, rows);
    }

    public async ValueTask WriteAsync(StructuredDataSet dataSet, string path, CancellationToken cancellationToken)
    {
        if (dataSet is null) throw new ArgumentNullException(nameof(dataSet));
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is required.", nameof(path));

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");

        await using var stream = File.Create(path);
        await using var writer = new StreamWriter(stream);
        using var csv = new CsvWriter(writer, CsvConfig);

        foreach (var column in dataSet.Columns.OrderBy(c => c.Index))
        {
            csv.WriteField(column.Name);
        }

        csv.NextRecord();

        foreach (var row in dataSet.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var cell in row.Cells)
            {
                csv.WriteField(CellToString(cell));
            }

            csv.NextRecord();
        }

        await writer.FlushAsync();
    }

    private static string? CellToString(DataCell cell)
    {
        if (cell.IsNull)
        {
            return null;
        }

        return cell.Raw ?? cell.Value?.ToString();
    }
}
