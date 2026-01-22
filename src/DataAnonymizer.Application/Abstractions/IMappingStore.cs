using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Application.Abstractions;

public interface IMappingStore
{
    ValueTask SaveAsync(Guid dataSetId, IReadOnlyList<MappingEntry> entries, CancellationToken cancellationToken);
}
