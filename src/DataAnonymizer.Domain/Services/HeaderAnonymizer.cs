using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public sealed class HeaderAnonymizer
{
    public IReadOnlyList<ColumnSchema> Anonymize(IReadOnlyList<ColumnSchema> columns)
    {
        if (columns is null) throw new ArgumentNullException(nameof(columns));

        return columns
            .Select(column => new ColumnSchema(column.Index, $"Field{column.Index + 1}", column.DataType))
            .ToList();
    }
}
