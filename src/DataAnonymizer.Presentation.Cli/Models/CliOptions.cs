using DataAnonymizer.Application.Models;

namespace DataAnonymizer.Presentation.Cli.Models;

public sealed class CliOptions
{
    public string InputPath { get; init; } = string.Empty;
    public string OutputPath { get; init; } = string.Empty;
    public bool AnonymizeHeaders { get; init; }
    public decimal NoisePercent { get; init; } = 0.05m;
    public IReadOnlyList<ColumnStrategyOverride> ColumnOverrides { get; init; } = Array.Empty<ColumnStrategyOverride>();
    public bool ShowHelp { get; init; }
}
