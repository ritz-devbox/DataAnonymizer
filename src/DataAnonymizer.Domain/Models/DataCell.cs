using DataAnonymizer.Domain.Enums;

namespace DataAnonymizer.Domain.Models;

public sealed record DataCell(object? Value, string? Raw, ColumnDataType DataType)
{
    public bool IsNull => Value is null;
}
