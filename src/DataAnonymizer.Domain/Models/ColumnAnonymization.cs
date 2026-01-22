using DataAnonymizer.Domain.Enums;

namespace DataAnonymizer.Domain.Models;

public sealed record ColumnAnonymization(
    int ColumnIndex,
    string ColumnName,
    ColumnDataType DataType,
    AnonymizationStrategy Strategy
);
