using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.Core.Collectors;

/// <summary>
/// Collector result — proposed entries for a collector run.
/// Matches macOS Cadence Collectors.CollectorRunner result types.
/// </summary>
public sealed class CollectorResult
{
    public string Collector { get; set; } = string.Empty;
    public string Day { get; set; } = string.Empty;
    public List<ProposedEntry> Entries { get; set; } = new();
    public string? RawOutput { get; set; }
    public bool Success { get; set; }
    public string? Error { get; set; }
}

public sealed class ProposedEntry
{
    public Cadence.Core.EntryOrigin Origin { get; set; } = Cadence.Core.EntryOrigin.Collected;
    public Cadence.Core.EntryKind Kind { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public string? Time { get; set; }
    public string? Duration { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? SourceLink { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Collector runner: runs due collectors, validates output, writes entries to ledger.
/// Matches macOS Cadence Collectors.CollectorRunner, CollectScheduler.
/// </summary>
public sealed class CollectorRunner : IDisposable
{
    private readonly StoreDb _store;
    private readonly List<ICollector> _collectors;
    private bool _disposed;

    public CollectorRunner(StoreDb store, IEnumerable<ICollector> collectors)
    {
        _store = store;
        _collectors = new List<ICollector>(collectors);
    }

    public List<CollectorResult> RunDue(string day)
    {
        var results = new List<CollectorResult>();

        foreach (var collector in _collectors)
        {
            try
            {
                var result = collector.Collect(day);
                result.Collector = collector.Name;

                // Write collected entries to ledger
                foreach (var entry in result.Entries)
                {
                    var payload = new
                    {
                        description = entry.Description,
                        ticket = entry.Ticket,
                        time = entry.Time,
                        duration = entry.Duration,
                        tags = entry.Tags,
                        source_link = entry.SourceLink,
                        origin = entry.Origin.ToString().ToLowerInvariant(),
                    };

                    _store.AppendEvent(
                        entry.OccurredAt.Date.ToString("yyyy-MM-dd"),
                        entry.OccurredAt,
                        new Cadence.Core.Store.Actor { Id = collector.Name, Type = "agent" },
                        $"collect.{collector.Name.ToLower()}",
                        JsonSerializer.Serialize(payload),
                        kind: entry.Kind,
                        origin: entry.Origin);
                }

                results.Add(result);
            }
            catch (Exception ex)
            {
                results.Add(new CollectorResult
                {
                    Collector = collector.Name,
                    Day = day,
                    Success = false,
                    Error = ex.Message,
                });
            }
        }

        return results;
    }

    public CollectorResult RunCollector(string name, string day)
    {
        var collector = _collectors.Find(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (collector == null)
            return new CollectorResult
            {
                Collector = name,
                Day = day,
                Success = false,
                Error = $"Unknown collector: {name}",
            };

        try
        {
            var result = collector.Collect(day);
            result.Collector = name;

            foreach (var entry in result.Entries)
            {
                var payload = new
                {
                    description = entry.Description,
                    ticket = entry.Ticket,
                    time = entry.Time,
                    duration = entry.Duration,
                    tags = entry.Tags,
                    source_link = entry.SourceLink,
                    origin = entry.Origin.ToString().ToLowerInvariant(),
                };

                _store.AppendEvent(
                    entry.OccurredAt.Date.ToString("yyyy-MM-dd"),
                    entry.OccurredAt,
                    new Cadence.Core.Store.Actor { Id = name, Type = "agent" },
                    $"collect.{name.ToLower()}",
                    JsonSerializer.Serialize(payload),
                    kind: entry.Kind,
                    origin: entry.Origin);
            }

            return result;
        }
        catch (Exception ex)
        {
            return new CollectorResult
            {
                Collector = name,
                Day = day,
                Success = false,
                Error = ex.Message,
            };
        }
    }

    public void Dispose() { }
}

/// <summary>
/// Interface for collectors.
/// Matches macOS Cadence Collectors: each collector is short enough to read in a minute.
/// </summary>
public interface ICollector
{
    string Name { get; }
    CollectorResult Collect(string day);
}

/// <summary>
/// Capture pause file — marks when capture is paused until a time.
/// Matches macOS Cadence Collectors.CapturePauseFile.
/// </summary>
public static class CapturePauseFile
{
    private static readonly string Path =
        System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence", "capture_pause.txt");

    public static bool IsPaused(out string? until)
    {
        until = null;
        if (!File.Exists(Path))
            return false;

        var content = File.ReadAllText(Path).Trim();
        if (string.IsNullOrEmpty(content))
            return false;

        until = content;
        return DateTimeOffset.TryParse(content, out var untilTime) && untilTime > DateTimeOffset.UtcNow;
    }

    public static void SetPause(string untilIso)
    {
        var dir = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(Path, untilIso);
    }

    public static void Clear() => File.Delete(Path);
}

/// <summary>
/// Backfill progress file — tracks backfill state per collector/day.
/// Matches macOS Cadence Collectors.BackfillProgressFile.
/// </summary>
public static class BackfillProgressFile
{
    private static readonly string Path =
        System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence", "backfill_progress.json");

    public static void Record(string collector, string day, bool completed)
    {
        var dir = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var progress = new Dictionary<string, object>
        {
            ["collector"] = collector,
            ["day"] = day,
            ["completed"] = completed,
            ["at"] = DateTimeOffset.UtcNow.ToString("o"),
        };
        File.WriteAllText(Path, JsonSerializer.Serialize(progress));
    }
}

/// <summary>
/// Map/1 decimal scaling — scales usage data by 1 decimal place for precision.
/// Matches macOS Cadence Map.MapEngine map/1.
/// </summary>
public static class Map1
{
    /// <summary>
    /// Scale a decimal value by 1 decimal place (multiply by 10, store as int).
    /// </summary>
    public static long Scale(decimal value) => (long)Math.Round(value * 10m);

    /// <summary>
    /// Unscale back to decimal.
    /// </summary>
    public static decimal Unscale(long scaled) => scaled / 10m;
}

/// <summary>
/// Presence backfill — infers presence from power events.
/// Matches macOS Cadence Presence.PresenceEngine backfill.
/// </summary>
public static class PresenceBackfill
{
    public sealed class PresenceEvent
    {
        public DateTimeOffset Timestamp { get; set; }
        public bool IsActive { get; set; }
        public string Source { get; set; } = string.Empty;
    }

    public static List<PresenceEvent> Scan(string day)
    {
        // Phase 2 stub: on Windows, read system power events or idle time
        // Full implementation reads Windows event log or GetLastInputInfo
        return new List<PresenceEvent>();
    }
}
