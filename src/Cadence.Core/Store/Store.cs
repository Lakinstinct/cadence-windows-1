using System;
using System.Collections.Generic;
using Cadence.Core;
using Cadence.Core.Config;
using ConfigClass = Cadence.Core.Config.Config;

namespace Cadence.Core.Store;

/// <summary>
/// An actor in the system — who performed an action. Matches macOS Cadence Store.Actor.
/// </summary>
public sealed record Actor
{
    public string Id { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty; // user, agent, system
    public string? Name { get; init; }
}

/// <summary>
/// A ledger event — the atomic unit of the Cadence store.
/// </summary>
public sealed record Event
{
    public ulong Id { get; init; }
    public string Day { get; init; } = string.Empty;
    public ulong PrevHash { get; init; }
    public ulong EventHash { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public Actor Actor { get; init; } = new();
    public string Type { get; init; } = string.Empty;
    public string PayloadJson { get; init; } = string.Empty;
}

/// <summary>
/// Schema definition and migrations for the SQLite store.
/// Matches macOS Cadence Store.Schema + Store.Migrations.
/// </summary>
public static class Schema
{
    public const int CurrentVersion = 1;

    public static readonly string[] MigrationSql = new[]
    {
        @"
CREATE TABLE IF NOT EXISTS schema_version (
    version INTEGER PRIMARY KEY
);

CREATE TABLE IF NOT EXISTS ledger (
    id INTEGER PRIMARY KEY,
    day TEXT NOT NULL,
    prev_hash INTEGER NOT NULL,
    event_hash INTEGER NOT NULL,
    occurred_at INTEGER NOT NULL,
    actor_id TEXT,
    actor_type TEXT,
    actor_name TEXT,
    type TEXT NOT NULL,
    payload_json TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_ledger_day ON ledger(day);
CREATE INDEX IF NOT EXISTS idx_ledger_occurred_at ON ledger(occurred_at);
CREATE INDEX IF NOT EXISTS idx_ledger_type ON ledger(type);
",
    };
}

/// <summary>
/// Schema migrations.
/// </summary>
public static class Migrations
{
    public static int CurrentVersion => Schema.CurrentVersion;
}

/// <summary>
/// Change tracking for the store — observers can subscribe to changes.
/// Matches macOS Cadence Store.StoreChange, StoreChangeDetector, StoreObserver.
/// </summary>
public sealed record StoreChange
{
    public string Day { get; init; } = string.Empty;
    public ulong EventId { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
}

public interface IStoreObserver
{
    void OnChange(StoreChange change);
}

public sealed class StoreChangeDetector : IDisposable
{
    private readonly SQLiteStore _store;
    private ulong _lastKnownHead;

    public StoreChangeDetector(SQLiteStore store)
    {
        _store = store;
        _lastKnownHead = store.GetHeadHash();
    }

    public StoreChange? Detect()
    {
        var currentHead = _store.GetHeadHash();
        if (currentHead == _lastKnownHead)
            return null;

        var events = _store.ReadLedger();
        var latest = events.LastOrDefault();
        _lastKnownHead = currentHead;

        if (latest == null)
            return null;

        return new StoreChange
        {
            Day = latest.Day,
            EventId = latest.Id,
            OccurredAt = latest.OccurredAt,
        };
    }

    public void Dispose() { }
}

/// <summary>
/// High-level store operations: append events, read by day, day mechanics.
/// </summary>
public sealed class Store : IDisposable
{
    private readonly SQLiteStore _store;
    private readonly StoreChangeDetector _detector;
    private bool _disposed;
    private string? _configPath;

    public Store(string dbPath)
    {
        _store = new SQLiteStore(dbPath);
        _detector = new StoreChangeDetector(_store);

        // Load config from the same folder as the database
        var dir = System.IO.Path.GetDirectoryName(dbPath);
        _configPath = System.IO.Path.Combine(dir ?? string.Empty, "config.json");
        Config = ConfigStore.Load(_configPath, TimeZoneInfo.Local.Id).Config;
    }

    public void VacuumInto(string targetPath) => _store.VacuumInto(targetPath);

    public T? QueryFirst<T>(string sql, Func<Microsoft.Data.Sqlite.SqliteDataReader, T> map) =>
        _store.QueryFirst(sql, map);

    public (long Events, string? Head, List<string> Problems) VerifyChain() =>
        _store.VerifyChain();

    /// <summary>
    /// Loaded configuration (ticket pattern, reminders, collectors, etc.).
    /// Matches macOS Cadence Config.
    /// </summary>
    public ConfigClass Config { get; private set; }

    /// <summary>
    /// Reload config from disk.
    /// </summary>
    public void ReloadConfig()
    {
        if (_configPath is not null)
            Config = ConfigStore.Load(_configPath, TimeZoneInfo.Local.Id).Config;
    }

    public ulong AppendEvent(string day, DateTimeOffset occurredAt, Actor actor, string type, string payloadJson, EntryKind kind = EntryKind.Activity, EntryOrigin origin = EntryOrigin.Self)
    {
        var prevHash = _store.GetHeadHash();
        var eventHash = Cadence.Core.Hashing.Sha256Hasher.HashEvent(
            prevHash, day, occurredAt, origin, kind, payloadJson);

        // Map to LedgerEvent for storage
        var ledgerEvent = new Cadence.Core.LedgerEvent
        {
            Id = 0, // assigned by store
            Day = day,
            PrevHash = prevHash,
            EventHash = eventHash,
            OccurredAt = occurredAt,
            Origin = origin,
            Kind = kind,
            Type = type,
            PayloadJson = payloadJson,
        };

        var id = _store.AppendLedgerEvent(day, prevHash, occurredAt, origin, kind, type, payloadJson);
        return id;
    }

    public System.Collections.Generic.List<Cadence.Core.LedgerEvent> ReadLedger(string? day = null) =>
        _store.ReadLedger(day);

    public ulong GetHeadHash() => _store.GetHeadHash();

    public List<T> QueryRows<T>(string sql, Func<Microsoft.Data.Sqlite.SqliteDataReader, T> map, params (string Name, object Value)[] parameters) =>
        _store.QueryRows(sql, map, parameters);

    public long EventCount() => _store.EventCount();

    public bool IsSealed(string day) => _store.IsSealed(day);

    public StoreChange? DetectChange() => _detector.Detect();

    public void Dispose()
    {
        if (!_disposed)
        {
            _detector.Dispose();
            _store.Dispose();
            _disposed = true;
        }
    }
}

/// <summary>
/// Clock abstraction — time source for the store.
/// Matches macOS Cadence Support.Clock.
/// </summary>
public static class Clock
{
    public static DateTimeOffset Now => DateTimeOffset.UtcNow;
}
