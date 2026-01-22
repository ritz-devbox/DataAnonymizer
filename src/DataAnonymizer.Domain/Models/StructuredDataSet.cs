namespace DataAnonymizer.Domain.Models;

public sealed class StructuredDataSet
{
    public StructuredDataSet(Guid id, IReadOnlyList<ColumnSchema> columns, IReadOnlyList<DataRow> rows)
    {
        Id = id;
        Columns = columns ?? throw new ArgumentNullException(nameof(columns));
        Rows = rows ?? throw new ArgumentNullException(nameof(rows));
    }

    public Guid Id { get; }
    public IReadOnlyList<ColumnSchema> Columns { get; }
    public IReadOnlyList<DataRow> Rows { get; }

    public StructuredDataSet WithColumns(IReadOnlyList<ColumnSchema> columns) => new(Id, columns, Rows);

    public StructuredDataSet WithRows(IReadOnlyList<DataRow> rows) => new(Id, Columns, rows);
}
