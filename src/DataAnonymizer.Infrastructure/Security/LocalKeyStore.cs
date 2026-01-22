using System.Security.Cryptography;
using System.Text.Json;
using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace DataAnonymizer.Infrastructure.Security;

public sealed class LocalKeyStore : IKeyStore
{
    private readonly StorageOptions _options;
    private readonly ILogger<LocalKeyStore> _logger;
    private readonly SemaphoreSlim _mutex = new(1, 1);

    public LocalKeyStore(StorageOptions options, ILogger<LocalKeyStore> logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async ValueTask<byte[]> GetOrCreateKeyAsync(string purpose, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(purpose)) throw new ArgumentException("Purpose is required.", nameof(purpose));

        Directory.CreateDirectory(_options.KeyDirectory);
        var path = Path.Combine(_options.KeyDirectory, "keystore.json");

        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var model = await LoadAsync(path, cancellationToken);
            if (!model.Keys.TryGetValue(purpose, out var protectedKey))
            {
                var key = RandomNumberGenerator.GetBytes(32);
                var protectedBytes = ProtectedData.Protect(key, null, DataProtectionScope.CurrentUser);
                model.Keys[purpose] = Convert.ToBase64String(protectedBytes);
                await SaveAsync(path, model, cancellationToken);
                _logger.LogInformation("Generated new key for purpose {Purpose}.", purpose);
                return key;
            }

            var bytes = Convert.FromBase64String(protectedKey);
            return ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser);
        }
        finally
        {
            _mutex.Release();
        }
    }

    private static async ValueTask<KeyStoreModel> LoadAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return new KeyStoreModel();
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        return JsonSerializer.Deserialize<KeyStoreModel>(json) ?? new KeyStoreModel();
    }

    private static async ValueTask SaveAsync(string path, KeyStoreModel model, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(path, json, cancellationToken);
    }

    private sealed class KeyStoreModel
    {
        public Dictionary<string, string> Keys { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
