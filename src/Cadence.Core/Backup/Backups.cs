using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.Core.Backup;

/// <summary>
/// A checked look at one backup file.
/// Matches macOS Cadence Backup.BackupCheck.
/// </summary>
public sealed class BackupCheck
{
    public bool Ok => Problems.Count == 0;
    public long Events { get; set; }
    public string? Head { get; set; }
    public List<string> Problems { get; set; } = new();
}

/// <summary>
/// One backup file in the backups folder.
/// Matches macOS Cadence Backup.BackupFile.
/// </summary>
public sealed class BackupFile
{
    public string Day { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long Bytes { get; set; }
    public BackupCheck? Check { get; set; }
}

/// <summary>
/// Result of running a backup.
/// Matches macOS Cadence Backup.BackupResult.
/// </summary>
public sealed class BackupResult
{
    public bool Created { get; set; }
    public BackupFile? File { get; set; }
    public long? Events { get; set; }
    public string? Head { get; set; }
    public List<string> Pruned { get; set; } = new();
}

/// <summary>
/// Daily snapshots of the store made with VACUUM INTO, keeping 14 daily and 8 weekly files.
/// Matches macOS Cadence Backup.Backups.
/// </summary>
public sealed class Backups
{
    public const int DailyKept = 14;
    public const int WeeklyKept = 8;
    public static readonly TimeSpan StaleTemporarySeconds = TimeSpan.FromHours(1);

    private readonly StoreDb _store;
    private readonly string _folder;
    private readonly string _timezone;

    public Backups(StoreDb store, string folder, string timezone = "UTC")
    {
        _store = store;
        _folder = folder;
        _timezone = timezone;
    }

    public static string FileNameFor(string day) => $"cadence-{day}.db";

    public static string? DayFromFileName(string name)
    {
        const string prefix = "cadence-";
        const string suffix = ".db";
        if (!name.StartsWith(prefix) || !name.EndsWith(suffix))
            return null;
        var text = name[prefix.Length..^suffix.Length];
        if (text.Length != 10) return null;
        if (text[4] != '-' || text[7] != '-') return null;
        foreach (var c in text)
            if (c != '-' && (c < '0' || c > '9')) return null;
        return text;
    }

    public static bool IsTemporary(string name)
    {
        if (!name.StartsWith(".cadence-") || !name.EndsWith(".tmp"))
            return false;
        var middle = name[9..^4];
        var parts = middle.Split('.');
        return parts.Length == 3 && DayFromFileName(parts[0] + "." + parts[1]) != null && parts[2].Length == 36;
    }

    public string UrlFor(string day) => Path.Combine(_folder, FileNameFor(day));

    public string Today()
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(_timezone);
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz).ToString("yyyy-MM-dd");
    }

    public BackupResult RunIfDue()
    {
        return Run(force: false);
    }

    public BackupResult Run(bool force)
    {
        PrepareFolder();
        var day = Today();
        var target = UrlFor(day);

        if (!force && File.Exists(target))
        {
            return new BackupResult
            {
                Created = false,
                File = Describe(target),
                Events = null,
                Head = null,
                Pruned = new List<string>(),
            };
        }

        var before = SourceHead();
        var temp = Path.Combine(_folder, $".{FileNameFor(day)}.{Guid.NewGuid():N}.tmp");

        try
        {
            _store.VacuumInto(temp);
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }

        var check = Examine(temp, before);
        if (!check.Ok)
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw new InvalidOperationException($"backup for {day} failed verification: {string.Join("; ", check.Problems)}");
        }

        FileSync(temp);
        if (File.Exists(target)) File.Delete(target);
        File.Move(temp, target);

        var pruned = Prune();
        return new BackupResult
        {
            Created = true,
            File = Describe(target),
            Events = check.Events,
            Head = check.Head,
            Pruned = pruned,
        };
    }

    public List<BackupFile> List(bool verify = false)
    {
        var files = Entries();
        if (verify)
        {
            for (int i = 0; i < files.Count; i++)
                files[i].Check = Verify(files[i]);
        }
        return files;
    }

    public BackupCheck Verify(BackupFile file)
    {
        return Examine(file.Path, null);
    }

    public List<string> Prune()
    {
        var files = Entries();
        var keep = new HashSet<string>(files.Take(DailyKept).Select(f => f.Path));

        var newestPerWeek = new List<(string Week, BackupFile File)>();
        foreach (var file in files.Skip(DailyKept))
        {
            var week = WeekStart(file.Day);
            if (newestPerWeek.Any(x => x.Week == week)) continue;
            newestPerWeek.Add((week, file));
        }
        foreach (var entry in newestPerWeek.OrderByDescending(x => x.Week).Take(WeeklyKept))
            keep.Add(entry.File.Path);

        var removed = new List<string>();
        foreach (var file in files)
        {
            if (!keep.Contains(file.Path))
            {
                if (File.Exists(file.Path)) File.Delete(file.Path);
                removed.Add(file.Path);
            }
        }

        RemoveStaleTemporaries();
        return removed;
    }

    private static string WeekStart(string day)
    {
        var d = DateTime.Parse(day);
        var diff = (7 + (d.DayOfWeek - DayOfWeek.Monday)) % 7;
        return d.AddDays(-diff).ToString("yyyy-MM-dd");
    }

    private void PrepareFolder()
    {
        if (!Directory.Exists(_folder))
            Directory.CreateDirectory(_folder);
    }

    private List<BackupFile> Entries()
    {
        var files = new List<BackupFile>();
        if (!Directory.Exists(_folder))
            return files;

        foreach (var name in Directory.GetFiles(_folder))
        {
            var day = DayFromFileName(Path.GetFileName(name));
            if (day == null) continue;
            var info = new FileInfo(name);
            files.Add(new BackupFile
            {
                Day = day,
                Path = name,
                Bytes = info.Length,
            });
        }
        return files.OrderByDescending(f => f.Day).ToList();
    }

    private static BackupFile? Describe(string path)
    {
        var name = Path.GetFileName(path);
        var day = DayFromFileName(name);
        if (day == null) return null;
        try
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.Directory) == FileAttributes.Directory)
                return null;
            var info = new FileInfo(path);
            return new BackupFile
            {
                Day = day,
                Path = path,
                Bytes = info.Length,
            };
        }
        catch { return null; }
    }

    private (long Seq, string Hash)? SourceHead()
    {
        try
        {
            return _store.QueryFirst("SELECT seq, hash FROM events ORDER BY seq DESC LIMIT 1", reader =>
            {
                var seq = reader.GetInt64(0);
                var hash = reader.GetString(1);
                return (seq, hash);
            });
        }
        catch { return null; }
    }

    private BackupCheck Examine(string path, (long Seq, string Hash)? expecting)
    {
        var check = new BackupCheck();
        try
        {
            using var copy = new StoreDb(path);
            var integrity = copy.QueryFirst("PRAGMA integrity_check", reader => reader.GetString(0)) ?? "no result";
            if (integrity != "ok")
                check.Problems.Add($"integrity_check: {integrity}");

            var report = copy.VerifyChain();
            check.Events = report.Events;
            check.Head = report.Head;
            check.Problems.AddRange(report.Problems);

            if (expecting.HasValue)
            {
                var row = copy.QueryFirst($"SELECT hash FROM events WHERE seq = {expecting.Value.Seq}", reader => reader.GetString(0));
                if (row != expecting.Value.Hash)
                    check.Problems.Add("does not contain the source chain head");
            }
        }
        catch (Exception ex)
        {
            check.Problems.Add($"cannot be read: {ex.Message}");
        }
        return check;
    }

    private static bool FileSync(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            // On Windows, flush file buffers
            fs.Flush(true);
            return true;
        }
        catch { return false; }
    }

    private void RemoveStaleTemporaries()
    {
        if (!Directory.Exists(_folder)) return;
        foreach (var name in Directory.GetFiles(_folder))
        {
            if (!IsTemporary(Path.GetFileName(name))) continue;
            try
            {
                var info = new FileInfo(name);
                if (info.LastWriteTime < DateTime.UtcNow - StaleTemporarySeconds)
                    File.Delete(name);
            }
            catch { /* best effort */ }
        }
    }
}
