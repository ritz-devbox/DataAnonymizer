using ClosedXML.Excel;
using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Infrastructure.FileIO;

public sealed class ExcelFileRepository : IFileRepository
{
    public ValueTask<StructuredDataSet> ReadAsync(string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is required.", nameof(path));

        return new ValueTask<StructuredDataSet>(Task.Run(() =>
        {
            using var workbook = new XLWorkbook(path);
            var worksheet = workbook.Worksheets.First();
            var range = worksheet.RangeUsed();
            if (range is null)
            {
                throw new InvalidOperationException("Excel worksheet is empty.");
            }

            var headerRow = range.FirstRow();
            var headers = headerRow.Cells().Select(c => c.GetString()).ToList();
            var columns = headers
                .Select((header, index) => new ColumnSchema(index, header, ColumnDataType.Unknown))
                .ToList();

            var rows = new List<DataRow>();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var cells = new DataCell[headers.Count];
                for (var i = 0; i < headers.Count; i++)
                {
                    var cell = row.Cell(i + 1);
                    if (cell.IsEmpty())
                    {
                        cells[i] = new DataCell(null, null, ColumnDataType.Unknown);
                        continue;
                    }

                    var raw = cell.GetFormattedString();
                    object value = cell.DataType switch
                    {
                        XLDataType.Number => (object)cell.GetDouble(),
                        XLDataType.DateTime => cell.GetDateTime(),
                        XLDataType.Boolean => cell.GetBoolean(),
                        _ => cell.GetString()
                    };

                    cells[i] = new DataCell(value, raw, ColumnDataType.Unknown);
                }

                rows.Add(new DataRow(cells));
            }

            var dataSetId = DataSetIdGenerator.FromPath(path);
            return new StructuredDataSet(dataSetId, columns, rows);
        }, cancellationToken));
    }

    public ValueTask WriteAsync(StructuredDataSet dataSet, string path, CancellationToken cancellationToken)
    {
        if (dataSet is null) throw new ArgumentNullException(nameof(dataSet));
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is required.", nameof(path));

        return new ValueTask(Task.Run(() =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");

            using var workbook = new XLWorkbook();
            var worksheet = workbook.AddWorksheet("Anonymized");
            var columns = dataSet.Columns.OrderBy(c => c.Index).ToList();

            for (var i = 0; i < columns.Count; i++)
            {
                worksheet.Cell(1, i + 1).Value = columns[i].Name;
            }

            for (var rowIndex = 0; rowIndex < dataSet.Rows.Count; rowIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = dataSet.Rows[rowIndex];
                for (var colIndex = 0; colIndex < columns.Count; colIndex++)
                {
                    var cell = row.Cells[colIndex];
                    var target = worksheet.Cell(rowIndex + 2, colIndex + 1);
                    if (cell.IsNull)
                    {
                        target.Value = string.Empty;
                        continue;
                    }

                    switch (cell.Value)
                    {
                        case DateTime dt:
                            target.Value = dt;
                            break;
                        case bool b:
                            target.Value = b;
                            break;
                        case decimal dec:
                            target.Value = dec;
                            break;
                        case double dbl:
                            target.Value = dbl;
                            break;
                        case long l:
                            target.Value = l;
                            break;
                        default:
                            target.Value = cell.Raw ?? cell.Value?.ToString() ?? string.Empty;
                            break;
                    }
                }
            }

            workbook.SaveAs(path);
        }, cancellationToken));
    }
}
