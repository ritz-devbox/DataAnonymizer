namespace DataAnonymizer.Domain.Models;

public sealed record AnonymizationResult(DataCell Cell, MappingEntry? MappingEntry);
