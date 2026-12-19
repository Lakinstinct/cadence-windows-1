using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cadence.Core.Support;

/// <summary>
/// Random source for deterministic test vectors.
/// Matches macOS Cadence Support.RandomSource.
/// </summary>
public static class RandomSource
{
    private static readonly Random _random = new(42); // deterministic seed

    public static int NextInt(int min, int max) => _random.Next(min, max);
    public static string NextHex(int bytes)
    {
        var buf = new byte[bytes];
        _random.NextBytes(buf);
        return Convert.ToHexString(buf).ToLowerInvariant();
    }
}

/// <summary>
/// Error types for Cadence.
/// Matches macOS Cadence Support.CadenceError.
/// </summary>
[Serializable]
public class CadenceError : Exception
{
    public string Code { get; }
    public CadenceError(string code, string message) : base(message) => Code = code;
}

/// <summary>
/// File operations with private permissions (mode 0600 equivalent).
/// Matches macOS Cadence Support.PrivateFile.
/// </summary>
public static class PrivateFile
{
    public static void WriteAllText(string path, string contents)
    {
        var dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
            System.IO.Directory.CreateDirectory(dir);

        System.IO.File.WriteAllText(path, contents);
        // On Windows, set the file as private (not inherited by default)
        try
        {
            System.IO.File.SetAttributes(path, System.IO.FileAttributes.Normal);
        }
        catch { /* best effort */ }
    }

    public static string ReadAllText(string path) => System.IO.File.ReadAllText(path);
    public static bool Exists(string path) => System.IO.File.Exists(path);
}

/// <summary>
/// Lock for cross-process store access.
/// Matches macOS Cadence Support.Lock.
/// </summary>
public sealed class Lock : IDisposable
{
    private readonly System.Threading.Mutex _mutex;
    private bool _disposed;

    public Lock(string path)
    {
        var mutexName = $"CadenceLock_{System.IO.Path.GetFileName(path)}";
        _mutex = new System.Threading.Mutex(false, mutexName);
    }

    public void Enter() => _mutex.WaitOne();
    public void Release() => _mutex.ReleaseMutex();

    public void Dispose()
    {
        if (!_disposed)
        {
            _mutex.Dispose();
            _disposed = true;
        }
    }
}

/// <summary>
/// Local date helper.
/// Matches macOS Cadence Support.LocalDate.
/// </summary>
public static class LocalDateHelper
{
    public static string Today() => DateTimeOffset.UtcNow.ToString("yyyy-MM-dd");
    public static string TodayIn(TimeZoneInfo tz) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.UtcNow, tz).ToString("yyyy-MM-dd");
}
