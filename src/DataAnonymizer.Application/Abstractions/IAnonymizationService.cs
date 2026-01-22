using DataAnonymizer.Application.Models;

namespace DataAnonymizer.Application.Abstractions;

public interface IAnonymizationService
{
    ValueTask<AnonymizationResponse> AnonymizeAsync(
        AnonymizationRequest request,
        CancellationToken cancellationToken
    );
}
