using DataAnonymizer.Domain.Enums;

namespace DataAnonymizer.Domain.Models;

public sealed record ColumnSchema(int Index, string Name, ColumnDataType DataType);
