using System.Text;
using System.Text.Json;
using DataAnonymizer.Application.Abstractions;
using DataAnonymizer.Domain.Models;
using DataAnonymizer.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace DataAnonymizer.Infrastructure.Storage;

public sealed class LocalEncryptedMappingStore : IMappingStore
{
    private readonly StorageOptions _options;
    private readonly IEncryptionService _encryptionService;
    private readonly IKeyStore _keyStore;
    private readonly ILogger<LocalEncryptedMappingStore> _logger;

    public LocalEncryptedMappingStore(
        StorageOptions options,
        IEncryptionService encryptionService,
        IKeyStore keyStore,
        ILogger<LocalEncryptedMappingStore> logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _encryptionService = encryptionService ?? throw new ArgumentNullException(nameof(encryptionService));
        _keyStore = keyStore ?? throw new ArgumentNullException(nameof(keyStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async ValueTask SaveAsync(Guid dataSetId, IReadOnlyList<MappingEntry> entries, CancellationToken cancellationToken)
    {
        if (entries is null) throw new ArgumentNullException(nameof(entries));
        if (entries.Count == 0) return;

        Directory.CreateDirectory(_options.MappingDirectory);

        var path = Path.Combine(_options.MappingDirectory, $"{dataSetId}.mapping");
        var existing = await LoadExistingAsync(path, cancellationToken);
        var merged = Merge(existing, entries);

        var payload = new MappingPayload
        {
            DataSetId = dataSetId,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Entries = merged.ToList()
        };

        var plaintext = JsonSerializer.Serialize(payload, JsonOptions);
        var key = await _keyStore.GetOrCreateKeyAsync("mapping-store", cancellationToken);
        var encrypted = await _encryptionService.EncryptAsync(Encoding.UTF8.GetBytes(plaintext), key, cancellationToken);

        var envelope = new MappingEnvelope
        {
            Nonce = Convert.ToBase64String(encrypted.Nonce),
            Ciphertext = Convert.ToBase64String(encrypted.Ciphertext),
            Tag = Convert.ToBase64String(encrypted.Tag)
        };

        var envelopeJson = JsonSerializer.Serialize(envelope, JsonOptions);
        await File.WriteAllTextAsync(path, envelopeJson, cancellationToken);

        _logger.LogInformation("Stored {Count} mapping entries.", merged.Count);
    }

    private async ValueTask<IReadOnlyList<MappingEntry>> LoadExistingAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return Array.Empty<MappingEntry>();
        }

        var key = await _keyStore.GetOrCreateKeyAsync("mapping-store", cancellationToken);
        var json = await File.ReadAllTextAsync(path, cancellationToken);
        var envelope = JsonSerializer.Deserialize<MappingEnvelope>(json, JsonOptions);
        if (envelope is null)
        {
            return Array.Empty<MappingEntry>();
        }

        var payload = new EncryptedPayload(
            Convert.FromBase64String(envelope.Nonce),
            Convert.FromBase64String(envelope.Ciphertext),
            Convert.FromBase64String(envelope.Tag));

        var plaintext = await _encryptionService.DecryptAsync(payload, key, cancellationToken);
        var payloadJson = Encoding.UTF8.GetString(plaintext);
        var model = JsonSerializer.Deserialize<MappingPayload>(payloadJson, JsonOptions);
        return model?.Entries ?? new List<MappingEntry>();
    }

    private static IReadOnlyList<MappingEntry> Merge(
        IReadOnlyList<MappingEntry> existing,
        IReadOnlyList<MappingEntry> incoming)
    {
        var map = new Dictionary<string, MappingEntry>(StringComparer.OrdinalIgnoreCase);

        void AddRange(IEnumerable<MappingEntry> entries)
        {
            foreach (var entry in entries)
            {
                var key = $"{entry.ColumnName}|{entry.Original}";
                if (!map.ContainsKey(key))
                {
                    map[key] = entry;
                }
            }
        }

        AddRange(existing);
        AddRange(incoming);

        return map.Values.ToList();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    private sealed class MappingEnvelope
    {
        public string Nonce { get; set; } = string.Empty;
        public string Ciphertext { get; set; } = string.Empty;
        public string Tag { get; set; } = string.Empty;
    }

    private sealed class MappingPayload
    {
        public Guid DataSetId { get; set; }
        public DateTimeOffset CreatedAtUtc { get; set; }
        public List<MappingEntry> Entries { get; set; } = new();
    }
}
