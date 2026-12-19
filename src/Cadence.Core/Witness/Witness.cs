using System;
using System.Security.Cryptography;
using System.Text;

namespace Cadence.Core.Witness;

/// <summary>
/// Witness codes: 16-character codes from the ledger head for stand-up verification.
/// Matches macOS Cadence Witness.Witness.
/// </summary>
public static class Witness
{
    // Crockford base32: 0-9 and A-Z without I, L, O and U.
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>
    /// Generate a 16-character witness code from a head hash.
    /// </summary>
    public static string Generate(ulong headHash)
    {
        // Spread the 8 hash bytes over 16 symbols so no position repeats another.
        var digest = SHA256.HashData(BitConverter.GetBytes(headHash));
        var sb = new StringBuilder(16);
        var bit = 0;
        for (int i = 0; i < 16; i++)
        {
            var value = 0;
            for (int b = 0; b < 5; b++)
            {
                var byteIndex = bit >> 3;
                var bitIndex = 7 - (bit & 7);
                value = (value << 1) | ((digest[byteIndex] >> bitIndex) & 1);
                bit++;
            }
            sb.Append(Alphabet[value]);
        }
        return sb.ToString();
    }

    /// <summary>
    /// Verify a witness code against a head hash.
    /// </summary>
    public static bool Verify(string code, ulong headHash)
    {
        if (string.IsNullOrEmpty(code) || code.Length != 16)
            return false;
        return Generate(headHash) == code;
    }
}
