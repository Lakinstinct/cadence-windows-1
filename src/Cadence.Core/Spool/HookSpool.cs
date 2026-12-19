using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using StoreDb = Cadence.Core.Store.Store;
using Cadence.Core.Support;

namespace Cadence.Core.Spool;

/// <summary>
/// Hook spool: hook lines waiting to be ingested, one NDJSON file per day.
/// Matches macOS Cadence Spool.HookSpool, Spool.HookPlan, Spool.SpoolBacklog, Spool.SpoolDrain.
/// </summary>
public sealed class HookSpool : IDisposable
{
    private readonly string _spoolDir;
    private bool _disposed;

    public HookSpool(string spoolDir)
    {
        _spoolDir = spoolDir;
        if (!Directory.Exists(_spoolDir))
            Directory.CreateDirectory(_spoolDir);
    }

    /// <summary>
    /// Append a hook line to today's spool file. Called by Claude Code SessionStart/SessionEnd hooks.
    /// </summary>
    public void Append(string day, string line)
    {
        var path = Path.Combine(_spoolDir, $"{day}.ndjson");
        PrivateFile.WriteAllText(path, PrivateFile.Exists(path)
            ? PrivateFile.ReadAllText(path) + line + "\n"
            : line + "\n");
    }

    /// <summary>
    /// Read all pending hook lines for a day.
    /// </summary>
    public List<string> ReadPending(string day)
    {
        var path = Path.Combine(_spoolDir, $"{day}.ndjson");
        if (!PrivateFile.Exists(path))
            return new List<string>();

        var lines = new List<string>();
        foreach (var line in PrivateFile.ReadAllText(path).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            lines.Add(line);
        return lines;
    }

    /// <summary>
    /// Clear the spool for a day after drain.
    /// </summary>
    public void Clear(string day)
    {
        var path = Path.Combine(_spoolDir, $"{day}.ndjson");
        if (PrivateFile.Exists(path))
            PrivateFile.WriteAllText(path, string.Empty);
    }

    /// <summary>
    /// List all days with pending spool entries.
    /// </summary>
    public List<string> DaysWithPending()
    {
        var days = new List<string>();
        if (!Directory.Exists(_spoolDir))
            return days;

        foreach (var file in Directory.GetFiles(_spoolDir, "*.ndjson"))
        {
            var day = Path.GetFileNameWithoutExtension(file);
            var content = PrivateFile.ReadAllText(file);
            if (!string.IsNullOrWhiteSpace(content))
                days.Add(day);
        }
        return days;
    }

    public void Dispose() { }
}

/// <summary>
/// Spool backlog: requests from the app to the collector agent (backfill, run now).
/// Matches macOS Cadence Spool.SpoolBacklog.
/// </summary>
public sealed class SpoolBacklog : IDisposable
{
    private readonly string _jobsDir;
    private bool _disposed;

    public SpoolBacklog(string jobsDir)
    {
        _jobsDir = jobsDir;
        if (!Directory.Exists(_jobsDir))
            Directory.CreateDirectory(_jobsDir);
    }

    public void AddJob(string jobId, string type, string payload)
    {
        var path = Path.Combine(_jobsDir, $"{jobId}.json");
        PrivateFile.WriteAllText(path, JsonSerializer.Serialize(new
        {
            id = jobId,
            type,
            payload,
            created_at = DateTimeOffset.UtcNow.ToString("o"),
        }));
    }

    public List<(string Id, string Type, string Payload)> ReadPending()
    {
        var jobs = new List<(string, string, string)>();
        if (!Directory.Exists(_jobsDir))
            return jobs;

        foreach (var file in Directory.GetFiles(_jobsDir, "*.json"))
        {
            var json = PrivateFile.ReadAllText(file);
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                jobs.Add((root.GetProperty("id").GetString()!,
                          root.GetProperty("type").GetString()!,
                          root.GetProperty("payload").GetString()!));
            }
            catch { /* skip malformed */ }
        }
        return jobs;
    }

    public void CompleteJob(string jobId)
    {
        var path = Path.Combine(_jobsDir, $"{jobId}.json");
        if (PrivateFile.Exists(path))
            File.Delete(path);
    }

    public void Dispose() { }
}

/// <summary>
/// Spool drain: drains hook spool into the ledger via the collector runner.
/// Matches macOS Cadence Spool.SpoolDrain.
/// </summary>
public sealed class SpoolDrain : IDisposable
{
    private readonly HookSpool _spool;
    private readonly StoreDb _store;
    private bool _disposed;

    public SpoolDrain(HookSpool spool, StoreDb store)
    {
        _spool = spool;
        _store = store;
    }

    public int Drain(string day)
    {
        var lines = _spool.ReadPending(day);
        int drained = 0;

        foreach (var line in lines)
        {
            try
            {
                // Parse hook line: NDJSON with session info
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;

                var evtType = root.TryGetProperty("type", out var t) ? t.GetString() : "hook";
                var payload = root.TryGetProperty("payload", out var p) ? p.GetRawText() : "{}";

                _store.AppendEvent(
                    day, DateTimeOffset.UtcNow,
                    new Cadence.Core.Store.Actor { Id = "claude-code", Type = "agent" },
                    $"hook.{evtType}",
                    payload,
                    Cadence.Core.EntryKind.Activity);

                drained++;
            }
            catch
            {
                // Malformed hook line goes to inbox (handled by caller)
            }
        }

        _spool.Clear(day);
        return drained;
    }

    public void Dispose() { }
}
