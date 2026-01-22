using System.Security.Cryptography;
using System.Text;

namespace DataAnonymizer.Infrastructure.FileIO;

internal static class DataSetIdGenerator
{
    public static Guid FromPath(string path)
    {
        var normalized = Path.GetFullPath(path).Replace('\\', '/').ToLowerInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        var bytes = new byte[16];
        Array.Copy(hash, bytes, bytes.Length);
        return new Guid(bytes);
    }
}
