using System.Globalization;
using DataAnonymizer.Application.Models;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Presentation.Cli.Models;

namespace DataAnonymizer.Presentation.Cli.Controllers;

public sealed class CommandLineParser
{
    public CliOptions Parse(string[] args)
    {
        if (args is null || args.Length == 0)
        {
            return new CliOptions { ShowHelp = true };
        }

        var input = string.Empty;
        var output = string.Empty;
        var anonymizeHeaders = false;
        var noise = 0.05m;
        var overrides = new List<ColumnStrategyOverride>();

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--help":
                case "-h":
                    return new CliOptions { ShowHelp = true };
                case "--input":
                case "-i":
                    input = RequireValue(args, ref i, "input");
                    break;
                case "--output":
                case "-o":
                    output = RequireValue(args, ref i, "output");
                    break;
                case "--anonymize-headers":
                    anonymizeHeaders = true;
                    break;
                case "--noise":
                    var value = RequireValue(args, ref i, "noise");
                    if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out noise))
                    {
                        throw new ArgumentException("Invalid noise value.");
                    }
                    break;
                case "--strategy":
                case "-s":
                    var strategyValue = RequireValue(args, ref i, "strategy");
                    overrides.Add(ParseOverride(strategyValue));
                    break;
                default:
                    throw new ArgumentException($"Unknown argument: {arg}");
            }
        }

        if (string.IsNullOrWhiteSpace(input) || string.IsNullOrWhiteSpace(output))
        {
            return new CliOptions { ShowHelp = true };
        }

        return new CliOptions
        {
            InputPath = input,
            OutputPath = output,
            AnonymizeHeaders = anonymizeHeaders,
            NoisePercent = noise,
            ColumnOverrides = overrides
        };
    }

    private static string RequireValue(string[] args, ref int index, string name)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for {name}.");
        }

        index++;
        return args[index];
    }

    private static ColumnStrategyOverride ParseOverride(string value)
    {
        var parts = value.Split('=', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            throw new ArgumentException("Strategy override must be in the format Column=Strategy.");
        }

        if (!Enum.TryParse<AnonymizationStrategy>(parts[1], true, out var strategy))
        {
            throw new ArgumentException($"Unknown strategy: {parts[1]}.");
        }

        return new ColumnStrategyOverride(parts[0], strategy);
    }
}
