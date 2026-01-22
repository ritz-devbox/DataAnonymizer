using System.Security.Cryptography;
using System.Text;

namespace DataAnonymizer.Domain.Services;

public static class DeterministicPrf
{
    public static byte[] Expand(byte[] key, string seed, int length)
    {
        if (length <= 0) return Array.Empty<byte>();

        using var hmac = new HMACSHA256(key);
        var result = new byte[length];
        var offset = 0;
        var counter = 0;

        while (offset < length)
        {
            var data = Encoding.UTF8.GetBytes($"{seed}:{counter}");
            var hash = hmac.ComputeHash(data);
            var take = Math.Min(hash.Length, length - offset);
            Array.Copy(hash, 0, result, offset, take);
            offset += take;
            counter++;
        }

        return result;
    }

    public static double NextUnitDouble(byte[] key, string seed)
    {
        var bytes = Expand(key, seed, sizeof(ulong));
        var value = BitConverter.ToUInt64(bytes, 0);
        return value / (double)ulong.MaxValue;
    }
}
