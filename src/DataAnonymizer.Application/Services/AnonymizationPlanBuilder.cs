using DataAnonymizer.Application.Models;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Application.Services;

public sealed class AnonymizationPlanBuilder
{
    public AnonymizationPlan Build(SchemaAnalysis analysis, AnonymizationOptions options)
    {
        if (analysis is null) throw new ArgumentNullException(nameof(analysis));
        if (options is null) throw new ArgumentNullException(nameof(options));

        var overrides = options.ColumnOverrides
            .GroupBy(o => o.ColumnName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last().Strategy, StringComparer.OrdinalIgnoreCase);

        var columns = analysis.Columns
            .Select(classification =>
            {
                var strategy = overrides.TryGetValue(classification.Column.Name, out var overrideStrategy)
                    ? overrideStrategy
                    : classification.SuggestedStrategy;

                return new ColumnAnonymization(
                    classification.Column.Index,
                    classification.Column.Name,
                    classification.Column.DataType,
                    strategy
                );
            })
            .ToList();

        return new AnonymizationPlan(columns, options.AnonymizeHeaders);
    }
}
