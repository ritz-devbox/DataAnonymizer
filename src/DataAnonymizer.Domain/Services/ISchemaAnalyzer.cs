using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public interface ISchemaAnalyzer
{
    ValueTask<SchemaAnalysis> AnalyzeAsync(
        StructuredDataSet dataSet,
        int sampleSize,
        CancellationToken cancellationToken
    );
}
