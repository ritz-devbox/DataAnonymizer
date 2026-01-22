namespace DataAnonymizer.Domain.Models;

public sealed record MappingEntry(string ColumnName, string Original, string Token);
