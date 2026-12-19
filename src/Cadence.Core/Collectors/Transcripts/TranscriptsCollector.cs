using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cadence.Core.Collectors.Transcripts;

/// <summary>
/// Transcripts collector: reads &lt;projectsDir&gt;/*/*.jsonl (default ~/.claude/projects) and writes one
/// genai.usage record per local day and model.
/// Matches macOS Cadence Collectors.Transcripts.TranscriptsCollector, TranscriptLineScanner.
///
/// Each file's per-message facts are cached in the state file, keyed by file path with the file's size and
/// modification time. A file that has not changed is not read again, yet every total is rebuilt from all cached
/// messages, so a day is always complete and a re-run updates the same rows.
/// </summary>
public sealed class TranscriptsCollector : ICollector
{
    public string Name => "transcripts";

    /// <summary>The folder transcripts are read from. Set CADENCE_PROJECTS_DIR to override.</summary>
    public static string ProjectsDir =>
        Environment.GetEnvironmentVariable("CADENCE_PROJECTS_DIR") is { Length: > 0 } path
            ? path
            : System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects");

    /// <summary>The state file caching each transcript file's size, mtime and per-message usage.</summary>
    public static string StatePath =>
        System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cadence",
            "transcripts-state.json");

    public CollectorResult Collect(string day)
    {
        var entries = new List<ProposedEntry>();
        var projectsDir = ProjectsDir;

        TranscriptState state;
        try
        {
            state = TranscriptState.Load(StatePath);
        }
        catch
        {
            state = new TranscriptState();
        }

        var read = 0;
        foreach (var file in JsonlFiles(projectsDir))
        {
            if (state.Files.TryGetValue(file.Path, out var cached) && cached.Size == file.Size && cached.Mtime == file.Mtime)
                continue;

            var messages = ReadMessages(file.Path);
            if (messages == null)
                continue;

            state.Files[file.Path] = new TranscriptFileState { Size = file.Size, Mtime = file.Mtime, Messages = messages };
            read++;
        }

        if (read > 0)
        {
            try
            {
                state.Save(StatePath);
            }
            catch
            {
                // A state file that cannot be written only costs a re-read next time.
            }
        }

        var totals = new Dictionary<(string Day, string Model), long>();
        foreach (var file in state.Files.Values)
        {
            foreach (var message in file.Messages)
            {
                var local = DateTimeOffset.FromUnixTimeSeconds(message.Timestamp).ToLocalTime();
                var key = (local.ToString("yyyy-MM-dd"), string.IsNullOrEmpty(message.Model) ? "unknown" : message.Model!);
                totals[key] = totals.GetValueOrDefault(key) + message.Output;
            }
        }

        foreach (var key in totals.Keys.OrderBy(k => k.Day).ThenBy(k => k.Model))
        {
            if (key.Day != day)
                continue;
            entries.Add(new ProposedEntry
            {
                Origin = Cadence.Core.EntryOrigin.Observed,
                Kind = Cadence.Core.EntryKind.GenAI,
                Description = $"genai.usage {key.Model}",
                OccurredAt = DateTimeOffset.Parse(key.Day + "T00:00:00").ToLocalTime(),
                Tags = new List<string> { key.Model },
            });
        }

        return new CollectorResult
        {
            Collector = "transcripts",
            Day = day,
            Entries = entries,
            Success = true,
        };
    }

    private sealed record TranscriptFile(string Path, long Size, long Mtime);

    /// <summary>&lt;projectsDir&gt;/*/*.jsonl, sorted by path so ties always resolve the same way.</summary>
    private static IEnumerable<TranscriptFile> JsonlFiles(string projectsDir)
    {
        if (!Directory.Exists(projectsDir))
            yield break;

        foreach (var folder in Directory.GetDirectories(projectsDir).OrderBy(f => f, StringComparer.Ordinal))
        {
            foreach (var name in Directory.GetFiles(folder, "*.jsonl").OrderBy(f => f, StringComparer.Ordinal))
            {
                var info = new FileInfo(name);
                if (!info.Exists)
                    continue;
                yield return new TranscriptFile(name, info.Length, info.LastWriteTimeUtc.Ticks);
            }
        }
    }

    /// <summary>Per message id, the line with the most output tokens. Null when the file cannot be read.</summary>
    private static List<TranscriptMessage>? ReadMessages(string path)
    {
        var byID = new Dictionary<string, TranscriptMessage>();
        try
        {
            foreach (var line in File.ReadLines(path))
            {
                if (line.Length == 0)
                    continue;
                var message = ParseLine(line);
                if (message == null)
                    continue;
                if (byID.TryGetValue(message.ID, out var kept) && kept.Output >= message.Output)
                    continue;
                byID[message.ID] = message;
            }
        }
        catch
        {
            return null;
        }

        return byID.Values.ToList();
    }

    /// <summary>
    /// The five facts kept from one transcript line: timestamp, message id, model and the usage counters.
    /// Everything else, message content above all, is never read into a value.
    /// </summary>
    private static TranscriptMessage? ParseLine(string line)
    {
        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;

            if (!root.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object)
                return null;
            if (!message.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String)
                return null;
            if (!message.TryGetProperty("usage", out var usage) || usage.ValueKind != JsonValueKind.Object)
                return null;
            if (!root.TryGetProperty("timestamp", out var timestamp) || timestamp.ValueKind != JsonValueKind.String)
                return null;
            if (!DateTimeOffset.TryParse(timestamp.GetString(), out var at))
                return null;

            var model = message.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String
                ? m.GetString()
                : null;

            return new TranscriptMessage
            {
                ID = id.GetString()!,
                Model = model,
                Timestamp = at.ToUnixTimeSeconds(),
                Input = Counter(usage, "input_tokens"),
                Output = Counter(usage, "output_tokens"),
            };
        }
        catch
        {
            return null;
        }
    }

    private static long Counter(JsonElement usage, string name) =>
        usage.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt64() : 0;

    private sealed class TranscriptMessage
    {
        public string ID { get; set; } = string.Empty;
        public string? Model { get; set; }
        public long Timestamp { get; set; }
        public long Input { get; set; }
        public long Output { get; set; }
    }

    private sealed class TranscriptFileState
    {
        public long Size { get; set; }
        public long Mtime { get; set; }
        public List<TranscriptMessage> Messages { get; set; } = new();
    }

    private sealed class TranscriptState
    {
        public Dictionary<string, TranscriptFileState> Files { get; set; } = new();

        private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

        public static TranscriptState Load(string path)
        {
            if (!File.Exists(path))
                return new TranscriptState();
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<TranscriptState>(json, Options) ?? new TranscriptState();
        }

        public void Save(string path)
        {
            var directory = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonSerializer.Serialize(this, Options));
        }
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
