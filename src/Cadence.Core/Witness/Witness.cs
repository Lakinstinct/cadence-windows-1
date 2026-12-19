using System;
using System.Security.Cryptography;
using System.Text;

namespace Cadence.Core.Witness
{

/// <summary>
/// Witness codes: 16-character codes from the ledger head for stand-up verification.
/// Matches macOS Cadence Witness.Witness.
/// </summary>
public static class Witness
{
    private static readonly char[] Alphabet =
        "23456789ABCDEFGHJKLMNPQRSTUVWXYZ".ToCharArray(); // no ambiguous chars

    /// <summary>
    /// Generate a 16-character witness code from a head hash.
    /// </summary>
    public static string Generate(ulong headHash)
    {
        var bytes = BitConverter.GetBytes(headHash);
        var sb = new StringBuilder(16);
        for (int i = 0; i < 16; i++)
        {
            var index = bytes[i % bytes.Length] % Alphabet.Length;
            sb.Append(Alphabet[index]);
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
