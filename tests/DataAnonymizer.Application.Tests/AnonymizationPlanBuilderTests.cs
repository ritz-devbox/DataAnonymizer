using DataAnonymizer.Application.Models;
using DataAnonymizer.Application.Services;
using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;
using Xunit;

namespace DataAnonymizer.Application.Tests;

public sealed class AnonymizationPlanBuilderTests
{
    [Fact]
    public void Build_UsesOverrides_WhenProvided()
    {
        var analysis = new SchemaAnalysis(new List<ColumnClassification>
        {
            new(new ColumnSchema(0, "Email", ColumnDataType.Text), AnonymizationStrategy.Hashing, "test")
        });

        var options = new AnonymizationOptions
        {
            ColumnOverrides = new List<ColumnStrategyOverride>
            {
                new("Email", AnonymizationStrategy.Redaction)
            }
        };

        var builder = new AnonymizationPlanBuilder();
        var plan = builder.Build(analysis, options);

        Assert.Single(plan.Columns);
        Assert.Equal(AnonymizationStrategy.Redaction, plan.Columns[0].Strategy);
    }
}
