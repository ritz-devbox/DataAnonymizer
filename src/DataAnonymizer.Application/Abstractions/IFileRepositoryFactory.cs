namespace DataAnonymizer.Application.Abstractions;

public interface IFileRepositoryFactory
{
    IFileRepository Resolve(string path);
}
