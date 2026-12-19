using System;
using System.IO;

namespace Cadence.Core.Proof;

/// <summary>
/// Standalone proof verifier (Python equivalent on Windows).
/// Usage: dotnet run -- verify <proof-file.json>
/// </summary>
public static class VerifyProof
{
    public static int Main(string[] args)
    {
        if (args.Length < 1 || args[0] != "verify")
        {
            Console.Error.WriteLine("Usage: cadence verify <proof-file.json>");
            return 1;
        }

        var path = args.Length > 1 ? args[1] : throw new ArgumentException("Missing proof file path");
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"Proof file not found: {path}");
            return 1;
        }

        var json = File.ReadAllText(path);
        var exporter = new ProofExport();
        var valid = exporter.Verify(json);

        if (valid)
        {
            Console.WriteLine($"VERIFIED: {path} — chain intact, {File.ReadAllText(path).Length} bytes");
            return 0;
        }

        Console.Error.WriteLine($"INVALID: {path} — chain broken or tampered");
        return 1;
    }
}
