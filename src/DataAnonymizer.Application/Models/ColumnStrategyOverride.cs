using DataAnonymizer.Domain.Enums;

namespace DataAnonymizer.Application.Models;

public sealed record ColumnStrategyOverride(string ColumnName, AnonymizationStrategy Strategy);
