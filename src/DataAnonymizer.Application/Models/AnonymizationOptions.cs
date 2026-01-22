using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Application.Models;

public sealed class AnonymizationOptions
{
    public bool AnonymizeHeaders { get; init; }
    public NoiseSettings NoiseSettings { get; init; } = new NoiseSettings(0.05m);
    public IReadOnlyList<ColumnStrategyOverride> ColumnOverrides { get; init; } = Array.Empty<ColumnStrategyOverride>();
}
