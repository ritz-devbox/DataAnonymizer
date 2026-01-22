using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Application.Models;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Presentation.Cli.Models;
using Microsoft.Extensions.Logging;

namespace DataAnonymizer.Presentation.Cli.Controllers;

public sealed class AnonymizeCommandController
{
    private readonly IAnonymizationService _service;
    private readonly ILogger<AnonymizeCommandController> _logger;

    public AnonymizeCommandController(IAnonymizationService service, ILogger<AnonymizeCommandController> logger)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<int> RunAsync(CliOptions options, CancellationToken cancellationToken)
    {
        var request = new AnonymizationRequest(
            options.InputPath,
            options.OutputPath,
            new AnonymizationOptions
            {
                AnonymizeHeaders = options.AnonymizeHeaders,
                NoiseSettings = new NoiseSettings(options.NoisePercent),
                ColumnOverrides = options.ColumnOverrides
            });

        var response = await _service.AnonymizeAsync(request, cancellationToken);
        _logger.LogInformation("Anonymization completed. Rows={Rows}, Columns={Columns}", response.RowCount, response.ColumnCount);
        return 0;
    }
}
