namespace DataAnonymizer.Domain.Models;

public sealed record AnonymizationInput(
    ColumnSchema Column,
    DataCell Cell,
    byte[] Key,
    NoiseSettings NoiseSettings
);
