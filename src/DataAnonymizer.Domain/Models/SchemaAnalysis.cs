namespace DataAnonymizer.Domain.Models;

public sealed class SchemaAnalysis
{
    public SchemaAnalysis(IReadOnlyList<ColumnClassification> columns)
    {
        Columns = columns ?? throw new ArgumentNullException(nameof(columns));
    }

    public IReadOnlyList<ColumnClassification> Columns { get; }
}
