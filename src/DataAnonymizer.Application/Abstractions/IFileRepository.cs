using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Application.Abstractions;

public interface IFileRepository
{
    ValueTask<StructuredDataSet> ReadAsync(string path, CancellationToken cancellationToken);

    ValueTask WriteAsync(StructuredDataSet dataSet, string path, CancellationToken cancellationToken);
}
