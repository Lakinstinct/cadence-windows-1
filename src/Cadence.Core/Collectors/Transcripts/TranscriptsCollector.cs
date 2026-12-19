using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Cadence.Core.Collectors.Transcripts;

/// <summary>
/// Transcripts collector: scans local Claude Code transcripts (~/.claude/projects).
/// Matches macOS Cadence Collectors.Transcripts.TranscriptsCollector, TranscriptLineScanner.
/// A state file under ~/.cadence/collectors remembers which transcripts were already read, so a
/// second run for the same day only reads what changed.
/// </summary>
public sealed class TranscriptsCollector : ICollector
{
    public string Name => "transcripts";

    public CollectorResult Collect(string day)
    {
        var entries = new List<ProposedEntry>();
        var projectsDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".claude", "projects");

        if (!Directory.Exists(projectsDir))
        {
            Console.WriteLine($"Transcripts collector: folder not found, skipping: {projectsDir}");
            return new CollectorResult
            {
                Collector = "transcripts",
                Day = day,
                Entries = entries,
                Success = true,
            };
        }

        var state = TranscriptState.Load();
        var seen = new Dictionary<string, Usage>(StringComparer.OrdinalIgnoreCase);
        int sessionCount = 0;
        int filesRead = 0;
        int filesSkipped = 0;

        foreach (var projectDir in Directory.GetDirectories(projectsDir))
        {
            foreach (var file in Directory.GetFiles(projectDir, "*.jsonl"))
            {
                try
                {
                    var info = new FileInfo(file);
                    var fingerprint = $"{info.Length}:{info.LastWriteTimeUtc.Ticks}";
                    if (state.Files.TryGetValue(file, out var known) && known == fingerprint)
                    {
                        filesSkipped++;
                        continue;
                    }

                    filesRead++;
                    foreach (var line in File.ReadLines(file))
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        try
                        {
                            using var doc = JsonDocument.Parse(line);
                            var root = doc.RootElement;

                            var timestamp = root.TryGetProperty("timestamp", out var ts)
                                ? DateTimeOffset.Parse(ts.GetString()!)
                                : DateTimeOffset.UtcNow;

                            if (timestamp.Date.ToString("yyyy-MM-dd") != day)
                                continue;

                            var type = root.TryGetProperty("type", out var t) ? t.GetString() : "unknown";

                            entries.Add(new ProposedEntry
                            {
                                Origin = Cadence.Core.EntryOrigin.Observed,
                                Kind = Cadence.Core.EntryKind.Activity,
                                Description = $"Claude Code session: {type}",
                                Time = timestamp.ToString("HH:mm"),
                                OccurredAt = timestamp,
                                Tags = new List<string> { "claude-code", type },
                            });
                            sessionCount++;

                            // Token usage rides on assistant messages, per model.
                            if (root.TryGetProperty("message", out var message)
                                && message.TryGetProperty("usage", out var usage))
                            {
                                var model = message.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String
                                    ? m.GetString()!
                                    : "unknown";

                                if (!seen.TryGetValue(model, out var totals))
                                {
                                    totals = new Usage();
                                    seen[model] = totals;
                                }

                                totals.Input += ReadLong(usage, "input_tokens");
                                totals.Output += ReadLong(usage, "output_tokens");
                                totals.CacheWrite += ReadLong(usage, "cache_creation_input_tokens");
                                totals.CacheRead += ReadLong(usage, "cache_read_input_tokens");
                                totals.Messages++;
                            }
                        }
                        catch { /* skip malformed lines */ }
                    }

                    state.Files[file] = fingerprint;
                }
                catch { /* skip unreadable files */ }
            }
        }

        foreach (var pair in seen)
        {
            var total = pair.Value.Input + pair.Value.Output + pair.Value.CacheWrite + pair.Value.CacheRead;
            entries.Add(new ProposedEntry
            {
                Origin = Cadence.Core.EntryOrigin.Observed,
                Kind = Cadence.Core.EntryKind.GenAI,
                Description = $"{pair.Key}: {pair.Value.Messages} messages, {total} tokens "
                    + $"(in {pair.Value.Input}, out {pair.Value.Output}, cache write {pair.Value.CacheWrite}, cache read {pair.Value.CacheRead})",
                OccurredAt = DateTimeOffset.Parse(day + "T00:00:00Z"),
                Tags = new List<string> { "genai.usage", pair.Key },
            });
        }

        if (sessionCount == 0)
            Console.WriteLine($"Transcripts collector: searched {projectsDir}, no sessions for {day}");

        state.Save();

        return new CollectorResult
        {
            Collector = "transcripts",
            Day = day,
            Entries = entries,
            Success = true,
            RawOutput = $"files read {filesRead}, skipped {filesSkipped}",
        };
    }

    private static long ReadLong(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt64()
            : 0;

    private sealed class Usage
    {
        public long Input;
        public long Output;
        public long CacheWrite;
        public long CacheRead;
        public int Messages;
    }
}

/// <summary>
/// The transcripts collector's state file: transcript path to its size and last write.
/// Matches macOS Cadence Collectors.Transcripts' state file.
/// </summary>
public sealed class TranscriptState
{
    public Dictionary<string, string> Files { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    private static string StatePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".cadence", "collectors", "transcripts-state.json");

    public static TranscriptState Load()
    {
        try
        {
            if (File.Exists(StatePath))
            {
                var json = File.ReadAllText(StatePath);
                var loaded = JsonSerializer.Deserialize<TranscriptState>(json);
                if (loaded != null)
                    return loaded;
            }
        }
        catch { /* a corrupt state file just means a full scan */ }

        return new TranscriptState();
    }

    public void Save()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(StatePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(this));
        }
        catch { /* collecting must not fail because the state could not be written */ }
    }
}

/// <summary>
/// Transcript line scanner — parses individual transcript lines.
/// Matches macOS Cadence Collectors.Transcripts.TranscriptLineScanner.
/// </summary>
public static class TranscriptLineScanner
{
    public static bool TryScan(string line, out string? type, out DateTimeOffset? timestamp, out string? content)
    {
        type = null;
        timestamp = null;
        content = null;

        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;

            type = root.TryGetProperty("type", out var t) ? t.GetString() : null;
            timestamp = root.TryGetProperty("timestamp", out var ts)
                ? DateTimeOffset.Parse(ts.GetString()!)
                : (DateTimeOffset?)null;
            content = root.TryGetProperty("content", out var c) ? c.GetString() : null;

            return true;
        }
        catch
        {
            return false;
        }
    }
}
