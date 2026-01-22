namespace DataAnonymizer.Application.Abstractions;

public interface IKeyStore
{
    ValueTask<byte[]> GetOrCreateKeyAsync(string purpose, CancellationToken cancellationToken);
}
