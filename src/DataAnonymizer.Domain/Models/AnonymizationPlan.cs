namespace DataAnonymizer.Domain.Models;

public sealed class AnonymizationPlan
{
    public AnonymizationPlan(IReadOnlyList<ColumnAnonymization> columns, bool anonymizeHeaders)
    {
        Columns = columns ?? throw new ArgumentNullException(nameof(columns));
        AnonymizeHeaders = anonymizeHeaders;
    }

    public IReadOnlyList<ColumnAnonymization> Columns { get; }
    public bool AnonymizeHeaders { get; }
}
