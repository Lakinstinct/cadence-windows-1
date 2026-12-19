using System;
using System.Text;

namespace Cadence.Core.Witness
{

/// <summary>
/// Witness codes: 16-character codes from the ledger head for stand-up verification.
/// Matches macOS Cadence Witness.Witness.
/// Uses Crockford base32 alphabet: 0-9 and A-Z without I, L, O, U (no ambiguous chars).
/// </summary>
public static class Witness
{
    /// <summary>The purpose the stand-up copy uses, as the Mac names it.</summary>
    public const string StandUp = "stand-up";

    /// <summary>
    /// A witness code: the first 16 hex characters of a witness.checkpoint event's hash, lowercase.
    /// Matches macOS Cadence Witness.code(of:), String(hash.prefix(16)).
    /// The Mac keeps the whole 64-character hash; this port stores its 64-bit prefix, whose 8 bytes are the
    /// first 8 digest bytes, so their hex is the same first 16 characters.
    /// </summary>
    public static string Code(ulong eventHash)
    {
        var bytes = BitConverter.GetBytes(eventHash);
        var text = new StringBuilder(16);
        foreach (var b in bytes)
            text.Append(b.ToString("x2"));
        return text.ToString();
    }

    /// <summary>
    /// Verify a witness code against an event hash.
    /// </summary>
    public static bool Verify(string code, ulong eventHash)
    {
        if (string.IsNullOrEmpty(code) || code.Length != 16)
            return false;
        return Code(eventHash) == code.ToLowerInvariant();
    }
}
}
