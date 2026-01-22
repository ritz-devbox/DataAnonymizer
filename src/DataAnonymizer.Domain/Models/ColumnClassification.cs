using DataAnonymizer.Domain.Enums;

namespace DataAnonymizer.Domain.Models;

public sealed record ColumnClassification(
    ColumnSchema Column,
    AnonymizationStrategy SuggestedStrategy,
    string? Reason
);
