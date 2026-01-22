using DataAnonymizer.Domain.Enums;
using DataAnonymizer.Domain.Models;

namespace DataAnonymizer.Domain.Services;

public interface IAnonymizationAlgorithm
{
    AnonymizationStrategy Strategy { get; }

    ValueTask<AnonymizationResult> AnonymizeAsync(
        AnonymizationInput input,
        CancellationToken cancellationToken
    );
}
