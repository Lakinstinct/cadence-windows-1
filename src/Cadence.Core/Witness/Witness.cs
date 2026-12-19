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

/// <summary>
/// Support helpers: process running for collectors, local date, day boundary, timestamp.
/// Matches macOS Cadence Support.ProcessRunner, Time.LocalDate, Time.DayBoundary, Time.Timestamp.
/// </summary>
}
namespace Cadence.Core.Support
{

public static class ProcessRunner
{
    public static (int ExitCode, string StdOut, string StdErr) Run(string fileName, string arguments, TimeSpan? timeout = null)
    {
        using var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };

        process.Start();
        if (timeout.HasValue)
            process.WaitForExit((int)timeout.Value.TotalMilliseconds);
        else
            process.WaitForExit();

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();

        return (process.ExitCode, stdout, stderr);
    }
}
}
namespace Cadence.Core.Time
{

public static class LocalDate
{
    public static string Today(TimeZoneInfo? tz = null)
    {
        var now = tz != null ? TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz) : DateTimeOffset.UtcNow;
        return now.ToString("yyyy-MM-dd");
    }
}

public static class DayBoundary
{
    public static (DateTimeOffset Start, DateTimeOffset End) ForDay(string day, TimeZoneInfo? tz = null)
    {
        var date = DateTime.Parse(day);
        var start = new DateTimeOffset(date.Year, date.Month, date.Day, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(1).AddTicks(-1);
        return (start, end);
    }
}

public static class Timestamp
{
    public static string NowIso() => DateTimeOffset.UtcNow.ToString("o");
    public static long NowUnixSeconds() => new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
}
}
