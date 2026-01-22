using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Application.Services;
using DataAnonymizer.Domain.Services;
using DataAnonymizer.Infrastructure.Configuration;
using DataAnonymizer.Infrastructure.FileIO;
using DataAnonymizer.Infrastructure.Security;
using DataAnonymizer.Infrastructure.Storage;
using DataAnonymizer.Presentation.Cli.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var services = new ServiceCollection();
services.AddLogging(builder =>
{
    builder.AddSimpleConsole(options =>
    {
        options.SingleLine = true;
        options.TimestampFormat = "HH:mm:ss ";
    });
    builder.SetMinimumLevel(LogLevel.Information);
});

services.AddSingleton(new StorageOptions());
services.AddSingleton<CsvFileRepository>();
services.AddSingleton<ExcelFileRepository>();
services.AddSingleton<IFileRepositoryFactory, FileRepositoryFactory>();
services.AddSingleton<IEncryptionService, AesGcmEncryptionService>();
services.AddSingleton<IKeyStore, LocalKeyStore>();
services.AddSingleton<IMappingStore, LocalEncryptedMappingStore>();

services.AddSingleton<ISchemaAnalyzer, SchemaAnalyzer>();
services.AddSingleton<HeaderAnonymizer>();
services.AddSingleton<IAnonymizationAlgorithm, TokenizationAlgorithm>();
services.AddSingleton<IAnonymizationAlgorithm, HashingAlgorithm>();
services.AddSingleton<IAnonymizationAlgorithm, RedactionAlgorithm>();
services.AddSingleton<IAnonymizationAlgorithm, NoiseInjectionAlgorithm>();

services.AddSingleton<AnonymizationPlanBuilder>();
services.AddSingleton<ColumnAnonymizer>();
services.AddSingleton<IAnonymizationService, AnonymizationService>();

services.AddSingleton<CommandLineParser>();
services.AddSingleton<AnonymizeCommandController>();

using var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("CLI");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    var parser = provider.GetRequiredService<CommandLineParser>();
    var options = parser.Parse(args);
    if (options.ShowHelp)
    {
        PrintHelp();
        return 1;
    }

    var controller = provider.GetRequiredService<AnonymizeCommandController>();
    return await controller.RunAsync(options, cts.Token);
}
catch (OperationCanceledException)
{
    logger.LogWarning("Operation canceled.");
    return 1;
}
catch (Exception ex)
{
    logger.LogError(ex, "Unhandled error.");
    PrintHelp();
    return 1;
}

static void PrintHelp()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  DataAnonymizer.Presentation.Cli --input <path> --output <path> [--anonymize-headers] [--noise <percent>] [--strategy <Column=Strategy>]");
    Console.WriteLine();
    Console.WriteLine("Examples:");
    Console.WriteLine("  DataAnonymizer.Presentation.Cli -i input.csv -o output.csv --anonymize-headers");
    Console.WriteLine("  DataAnonymizer.Presentation.Cli -i input.xlsx -o output.xlsx --noise 0.05 --strategy Email=Tokenization");
}
