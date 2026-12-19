using System.Security.Cryptography;
using System.Text;

namespace Cadence.Core.Hashing;

/// <summary>
/// SHA-256 event hashing for the hash-chained ledger.
/// </summary>
public static class Sha256Hasher
{
    public static ulong HashEvent(ulong prevHash, string day, DateTimeOffset occurredAt,
        EntryOrigin origin, EntryKind kind, string payloadJson)
    {
        var bytes = new List<byte>();
        bytes.AddRange(BitConverter.GetBytes(prevHash).Reverse()); // big-endian
        bytes.AddRange(Encoding.UTF8.GetBytes(day));
        bytes.AddRange(BitConverter.GetBytes(((DateTimeOffset)occurredAt).ToUnixTimeSeconds()).Reverse());
        bytes.AddRange(new[] { (byte)origin, (byte)kind });
        bytes.AddRange(Encoding.UTF8.GetBytes(payloadJson));

        var hash = SHA256.HashData(bytes.ToArray());
        // Take first 8 bytes as ulong (big-endian -> little-endian for storage)
        return BitConverter.ToUInt64(hash, 0);
    }

    public static string HashToHex(ulong hash) =>
        BitConverter.GetBytes(hash).Reverse().Aggregate("", (s, b) => s + b.ToString("x2"));
}
