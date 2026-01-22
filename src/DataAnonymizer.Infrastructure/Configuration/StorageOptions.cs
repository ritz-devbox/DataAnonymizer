namespace DataAnonymizer.Infrastructure.Configuration;

public sealed class StorageOptions
{
    public string BaseDirectory { get; init; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DataAnonymizer");

    public string MappingDirectory => Path.Combine(BaseDirectory, "mappings");
    public string KeyDirectory => Path.Combine(BaseDirectory, "keys");
}
