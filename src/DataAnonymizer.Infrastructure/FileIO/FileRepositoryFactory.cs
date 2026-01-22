using DataAnonymizer.Application.Abstractions;

namespace DataAnonymizer.Infrastructure.FileIO;

public sealed class FileRepositoryFactory : IFileRepositoryFactory
{
    private readonly CsvFileRepository _csvRepository;
    private readonly ExcelFileRepository _excelRepository;

    public FileRepositoryFactory(CsvFileRepository csvRepository, ExcelFileRepository excelRepository)
    {
        _csvRepository = csvRepository ?? throw new ArgumentNullException(nameof(csvRepository));
        _excelRepository = excelRepository ?? throw new ArgumentNullException(nameof(excelRepository));
    }

    public IFileRepository Resolve(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".csv" => _csvRepository,
            ".xlsx" => _excelRepository,
            _ => throw new NotSupportedException($"Unsupported file format: {extension}")
        };
    }
}
