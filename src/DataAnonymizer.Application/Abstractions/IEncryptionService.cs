namespace DataAnonymizer.Application.Abstractions;

public interface IEncryptionService
{
    ValueTask<EncryptedPayload> EncryptAsync(byte[] plaintext, byte[] key, CancellationToken cancellationToken);
    ValueTask<byte[]> DecryptAsync(EncryptedPayload payload, byte[] key, CancellationToken cancellationToken);
}

public sealed record EncryptedPayload(byte[] Nonce, byte[] Ciphertext, byte[] Tag);
