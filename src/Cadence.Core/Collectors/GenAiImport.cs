using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Cadence.Core.Collectors;

/// <summary>
/// Import: GenAI usage endpoint import + October 2026 backfill import.
/// Matches macOS Cadence Collectors: import via map/1, file + map/1 priority.
/// </summary>
public sealed class GenAiImport
{
    public sealed class UsageRecord
    {
        public string Day { get; set; } = string.Empty;
        public string Tool { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int Sessions { get; set; }
        public int Requests { get; set; }
        public long TokensIn { get; set; }
        public long TokensOut { get; set; }
        public string Source { get; set; } = string.Empty; // endpoint, transcripts, import
        public int Priority { get; set; } // 1=endpoint, 2=transcripts, 3=import
    }

    /// <summary>
    /// Import usage data from a file (October backfill or usage endpoint export).
    /// </summary>
    public List<UsageRecord> ImportFile(string filePath, int priority)
    {
        var records = new List<UsageRecord>();
        if (!File.Exists(filePath))
            return records;

        var ext = Path.GetExtension(filePath).ToLowerInvariant();

        if (ext == ".json" || ext == ".jsonl" || ext == ".ndjson")
        {
            foreach (var line in File.ReadLines(filePath))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var root = doc.RootElement;
                    records.Add(new UsageRecord
                    {
                        Day = root.GetProperty("day").GetString()!,
                        Tool = root.GetProperty("tool").GetString()!,
                        Model = root.GetProperty("model").GetString()!,
                        Sessions = root.TryGetProperty("sessions", out var s) ? s.GetInt32() : 1,
                        Requests = root.TryGetProperty("requests", out var r) ? r.GetInt32() : 0,
                        TokensIn = root.TryGetProperty("tokens_in", out var ti) ? ti.GetInt64() : 0,
                        TokensOut = root.TryGetProperty("tokens_out", out var to) ? to.GetInt64() : 0,
                        Source = root.TryGetProperty("source", out var src) ? src.GetString()! : "import",
                        Priority = priority,
                    });
                }
                catch { /* skip malformed */ }
            }
        }
        else if (ext == ".csv")
        {
            var rows = Cadence.Core.Map.MapEngine.ReadCsv(filePath);
            foreach (var row in rows)
            {
                records.Add(new UsageRecord
                {
                    Day = row.TryGetValue("day", out var d) ? d : string.Empty,
                    Tool = row.TryGetValue("tool", out var t) ? t : string.Empty,
                    Model = row.TryGetValue("model", out var m) ? m : string.Empty,
                    Sessions = row.TryGetValue("sessions", out var s) && int.TryParse(s, out var si) ? si : 1,
                    Requests = row.TryGetValue("requests", out var r) && int.TryParse(r, out var ri) ? ri : 0,
                    TokensIn = row.TryGetValue("tokens_in", out var ti) && long.TryParse(ti, out var tii) ? tii : 0,
                    TokensOut = row.TryGetValue("tokens_out", out var to) && long.TryParse(to, out var toi) ? toi : 0,
                    Source = row.TryGetValue("source", out var src) ? src : "import",
                    Priority = priority,
                });
            }
        }

        return records;
    }

    /// <summary>
    /// GenAI usage endpoint — curls your usage endpoint, applies map/1 scaling.
    /// Priority 1 (highest).
    /// </summary>
    public List<UsageRecord> FetchFromEndpoint(string endpointUrl)
    {
        // Delegates to `curl` — your own curl command, no network code in app binary
        var (exitCode, stdout, stderr) = Cadence.Core.Support.ProcessRunner.Run(
            "curl", $"-s \"{endpointUrl}\"");

        if (exitCode != 0)
            return new List<UsageRecord>();

        var records = new List<UsageRecord>();
        try
        {
            using var doc = JsonDocument.Parse(stdout);
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                records.Add(new UsageRecord
                {
                    Day = item.TryGetProperty("day", out var d) ? d.GetString()! : string.Empty,
                    Tool = item.TryGetProperty("tool", out var t) ? t.GetString()! : string.Empty,
                    Model = item.TryGetProperty("model", out var m) ? m.GetString()! : string.Empty,
                    Sessions = item.TryGetProperty("sessions", out var s) ? s.GetInt32() : 1,
                    Requests = item.TryGetProperty("requests", out var r) ? r.GetInt32() : 0,
                    TokensIn = Cadence.Core.Map.MapEngine.Map1(
                        item.TryGetProperty("tokens_in", out var ti) ? ti.GetDecimal() : 0),
                    TokensOut = Cadence.Core.Map.MapEngine.Map1(
                        item.TryGetProperty("tokens_out", out var to) ? to.GetDecimal() : 0),
                    Source = "endpoint",
                    Priority = 1,
                });
            }
        }
        catch { return records; }

        return records;
    }
}
