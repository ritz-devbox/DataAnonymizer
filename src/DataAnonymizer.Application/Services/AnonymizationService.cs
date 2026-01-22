using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Application.Models;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Domain.Services;
using Microsoft.Extensions.Logging;

namespace DataAnonymizer.Application.Services;

public sealed class AnonymizationService : IAnonymizationService
{
    private readonly IFileRepositoryFactory _fileRepositoryFactory;
    private readonly ISchemaAnalyzer _schemaAnalyzer;
    private readonly AnonymizationPlanBuilder _planBuilder;
    private readonly ColumnAnonymizer _columnAnonymizer;
    private readonly IMappingStore _mappingStore;
    private readonly HeaderAnonymizer _headerAnonymizer;
    private readonly ILogger<AnonymizationService> _logger;

    public AnonymizationService(
        IFileRepositoryFactory fileRepositoryFactory,
        ISchemaAnalyzer schemaAnalyzer,
        AnonymizationPlanBuilder planBuilder,
        ColumnAnonymizer columnAnonymizer,
        IMappingStore mappingStore,
        HeaderAnonymizer headerAnonymizer,
        ILogger<AnonymizationService> logger)
    {
        _fileRepositoryFactory = fileRepositoryFactory ?? throw new ArgumentNullException(nameof(fileRepositoryFactory));
        _schemaAnalyzer = schemaAnalyzer ?? throw new ArgumentNullException(nameof(schemaAnalyzer));
        _planBuilder = planBuilder ?? throw new ArgumentNullException(nameof(planBuilder));
        _columnAnonymizer = columnAnonymizer ?? throw new ArgumentNullException(nameof(columnAnonymizer));
        _mappingStore = mappingStore ?? throw new ArgumentNullException(nameof(mappingStore));
        _headerAnonymizer = headerAnonymizer ?? throw new ArgumentNullException(nameof(headerAnonymizer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async ValueTask<AnonymizationResponse> AnonymizeAsync(
        AnonymizationRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));

        _logger.LogInformation("Anonymization started.");

        var inputRepository = _fileRepositoryFactory.Resolve(request.InputPath);
        var dataSet = await inputRepository.ReadAsync(request.InputPath, cancellationToken);

        var sampleSize = Math.Min(200, dataSet.Rows.Count);
        var analysis = await _schemaAnalyzer.AnalyzeAsync(dataSet, sampleSize, cancellationToken);
        var plan = _planBuilder.Build(analysis, request.Options);

        var anonymizedRows = new List<DataRow>(dataSet.Rows.Count);
        var mappings = new List<MappingEntry>();

        foreach (var row in dataSet.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var cells = row.Cells.ToArray();
            foreach (var column in plan.Columns)
            {
                var (cell, mapping) = await _columnAnonymizer.AnonymizeAsync(
                    column,
                    cells[column.ColumnIndex],
                    request.Options.NoiseSettings,
                    cancellationToken);

                cells[column.ColumnIndex] = cell;
                if (mapping is not null)
                {
                    mappings.Add(mapping);
                }
            }

            anonymizedRows.Add(new DataRow(cells));
        }

        var outputColumns = plan.Columns
            .OrderBy(c => c.ColumnIndex)
            .Select(c => new ColumnSchema(c.ColumnIndex, c.ColumnName, c.DataType))
            .ToList();

        if (plan.AnonymizeHeaders)
        {
            outputColumns = _headerAnonymizer.Anonymize(outputColumns).ToList();
        }

        var outputDataSet = new StructuredDataSet(dataSet.Id, outputColumns, anonymizedRows);
        var outputRepository = _fileRepositoryFactory.Resolve(request.OutputPath);
        await outputRepository.WriteAsync(outputDataSet, request.OutputPath, cancellationToken);

        if (mappings.Count > 0)
        {
            await _mappingStore.SaveAsync(dataSet.Id, mappings, cancellationToken);
        }

        _logger.LogInformation(
            "Anonymization completed. Rows={RowCount}, Columns={ColumnCount}, Mappings={MappingCount}",
            outputDataSet.Rows.Count,
            outputDataSet.Columns.Count,
            mappings.Count);

        return new AnonymizationResponse(
            outputDataSet.Id,
            outputDataSet.Rows.Count,
            outputDataSet.Columns.Count,
            mappings.Count,
            request.OutputPath);
    }
}
