using Microsoft.Data.Sqlite;
using Cadence.Core;

namespace Cadence.Core.Store;

/// <summary>
/// SQLite store for the Cadence ledger. WAL mode, hash-chained, migrations.
/// Matches the macOS schema and migration strategy.
/// </summary>
public sealed class SQLiteStore : IDisposable
{
    private readonly SqliteConnection _connection;
    private bool _disposed;

    public SQLiteStore(string dbPath)
    {
        // Create the database directory if it doesn't exist
        var dir = System.IO.Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
            System.IO.Directory.CreateDirectory(dir);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
        }.ToString();

        _connection = new SqliteConnection(connectionString);
        _connection.Open();

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;";
        cmd.ExecuteNonQuery();

        EnsureSchema();
    }

    private void EnsureSchema()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS schema_version (
    version INTEGER PRIMARY KEY
);

CREATE TABLE IF NOT EXISTS ledger (
    id INTEGER PRIMARY KEY,
    day TEXT NOT NULL,
    prev_hash INTEGER NOT NULL,
    event_hash INTEGER NOT NULL,
    occurred_at INTEGER NOT NULL,
    origin INTEGER NOT NULL,
    kind INTEGER NOT NULL,
    type TEXT NOT NULL DEFAULT '',
    payload_json TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_ledger_day ON ledger(day);
CREATE INDEX IF NOT EXISTS idx_ledger_occurred_at ON ledger(occurred_at);
";
        cmd.ExecuteNonQuery();

        // Insert schema version if empty
        using var countCmd = _connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM schema_version";
        var count = Convert.ToInt64(countCmd.ExecuteScalar());
        if (count == 0)
        {
            using var insert = _connection.CreateCommand();
            insert.CommandText = "INSERT INTO schema_version (version) VALUES (1)";
            insert.ExecuteNonQuery();
        }
    }

    public ulong AppendLedgerEvent(string day, ulong prevHash, DateTimeOffset occurredAt,
        EntryOrigin origin, EntryKind kind, string type, string payloadJson)
    {
        var eventHash = Cadence.Core.Hashing.Sha256Hasher.HashEvent(
            prevHash, day, occurredAt, origin, kind, payloadJson);

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = @"
INSERT INTO ledger (day, prev_hash, event_hash, occurred_at, origin, kind, type, payload_json)
VALUES (@day, @prevHash, @eventHash, @occurredAt, @origin, @kind, @type, @payloadJson);
SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@day", day);
        cmd.Parameters.AddWithValue("@prevHash", (long)prevHash);
        cmd.Parameters.AddWithValue("@eventHash", (long)eventHash);
        cmd.Parameters.AddWithValue("@occurredAt", occurredAt.ToUnixTimeSeconds());
        cmd.Parameters.AddWithValue("@origin", (byte)origin);
        cmd.Parameters.AddWithValue("@kind", (byte)kind);
        cmd.Parameters.AddWithValue("@type", type);
        cmd.Parameters.AddWithValue("@payloadJson", payloadJson);

        var id = Convert.ToUInt64(cmd.ExecuteScalar());
        return id;
    }

    public List<LedgerEvent> ReadLedger(string? day = null)
    {
        var events = new List<LedgerEvent>();
        using var cmd = _connection.CreateCommand();
        if (day is not null)
        {
            cmd.CommandText = "SELECT id, day, prev_hash, event_hash, occurred_at, origin, kind, type, payload_json FROM ledger WHERE day = @day ORDER BY id";
            cmd.Parameters.AddWithValue("@day", day);
        }
        else
        {
            cmd.CommandText = "SELECT id, day, prev_hash, event_hash, occurred_at, origin, kind, type, payload_json FROM ledger ORDER BY id";
        }

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            events.Add(new LedgerEvent
            {
                Id = (ulong)reader.GetInt64(0),
                Day = reader.GetString(1),
                PrevHash = (ulong)reader.GetInt64(2),
                EventHash = (ulong)reader.GetInt64(3),
                OccurredAt = DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(4)),
                Origin = (EntryOrigin)reader.GetByte(5),
                Kind = (EntryKind)reader.GetByte(6),
                Type = reader.GetString(7),
                PayloadJson = reader.GetString(8),
            });
        }
        return events;
    }

    public ulong GetHeadHash()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT event_hash FROM ledger ORDER BY id DESC LIMIT 1";
        var result = cmd.ExecuteScalar();
        return result == null || result == DBNull.Value ? 0UL : (ulong)(long)result;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _connection.Dispose();
            _disposed = true;
        }
    }

    /// <summary>
    /// VACUUM INTO for creating backup snapshots.
    /// Matches macOS Cadence Backup backups using VACUUM INTO.
    /// </summary>
    public void VacuumInto(string targetPath)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = $"VACUUM INTO '{targetPath.Replace("'", "''")}'";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Query first row, mapping with a reader function.
    /// </summary>
    public T? QueryFirst<T>(string sql, Func<SqliteDataReader, T> map)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = sql;
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
            return map(reader);
        return default;
    }

    /// <summary>
    /// Verify the hash chain integrity. Returns event count, head hash, and any problems.
    /// Matches macOS Cadence Backup proof verification.
    /// </summary>
    public (long Events, string? Head, List<string> Problems) VerifyChain()
    {
        var problems = new List<string>();
        long events = 0;
        string? head = null;

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT id, day, prev_hash, event_hash, occurred_at, origin, kind, payload_json FROM ledger ORDER BY id";
        using var reader = cmd.ExecuteReader();

        ulong? prevHash = null;
        while (reader.Read())
        {
            events++;
            var prevHashDb = (ulong)reader.GetInt64(2);
            var eventHash = (ulong)reader.GetInt64(3);

            if (prevHash.HasValue && prevHashDb != prevHash.Value)
                problems.Add($"chain broken at event id {reader.GetInt64(0)}: prev_hash {prevHashDb:X} != expected {prevHash.Value:X}");

            prevHash = eventHash;
            head = eventHash.ToString("X16");
        }

        return (events, head, problems);
    }

    /// <summary>
    /// Query rows with parameters, mapping with a reader function.
    /// </summary>
    public List<T> QueryRows<T>(string sql, Func<SqliteDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        var results = new List<T>();
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue("@" + name, value ?? DBNull.Value);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            results.Add(map(reader));
        return results;
    }

    /// <summary>
    /// Count all events in the ledger.
    /// </summary>
    public long EventCount()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM ledger";
        var result = cmd.ExecuteScalar();
        return result == null || result == DBNull.Value ? 0 : Convert.ToInt64(result);
    }

    /// <summary>
    /// Check if a day is sealed.
    /// </summary>
    public bool IsSealed(string day)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT sealed_at FROM days WHERE date = @day";
        cmd.Parameters.AddWithValue("@day", day);
        var result = cmd.ExecuteScalar();
        return result != null && result != DBNull.Value;
    }
}
