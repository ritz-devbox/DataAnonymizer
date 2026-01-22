namespace DataAnonymizer.Application.Models;

public sealed record AnonymizationResponse(
    Guid DataSetId,
    int RowCount,
    int ColumnCount,
    int MappingEntryCount,
    string OutputPath
);
