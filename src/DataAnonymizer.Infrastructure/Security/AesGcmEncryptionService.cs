using System.Security.Cryptography;
using DataAnonymizer.Application.Abstractions;

namespace DataAnonymizer.Infrastructure.Security;

public sealed class AesGcmEncryptionService : IEncryptionService
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public ValueTask<EncryptedPayload> EncryptAsync(byte[] plaintext, byte[] key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        return ValueTask.FromResult(new EncryptedPayload(nonce, ciphertext, tag));
    }

    public ValueTask<byte[]> DecryptAsync(EncryptedPayload payload, byte[] key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var plaintext = new byte[payload.Ciphertext.Length];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(payload.Nonce, payload.Ciphertext, payload.Tag, plaintext);
        return ValueTask.FromResult(plaintext);
    }
}
