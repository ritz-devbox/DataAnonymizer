namespace DataAnonymizer.Application.Models;

public sealed record AnonymizationRequest(
    string InputPath,
    string OutputPath,
    AnonymizationOptions Options
);
