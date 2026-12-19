using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Cadence.Core.Collectors.Transcripts;

/// <summary>
/// Transcripts collector: scans local Claude Code transcripts (~/.claude/projects).
/// Matches macOS Cadence Collectors.Transcripts.TranscriptsCollector, TranscriptLineScanner.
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
            return new CollectorResult
            {
                Collector = "transcripts",
                Day = day,
                Entries = entries,
                Success = true,
                Note = $"searched {projectsDir}",
            };

        int sessionCount = 0;

        foreach (var projectDir in Directory.GetDirectories(projectsDir))
        {
            foreach (var file in Directory.GetFiles(projectDir, "*.jsonl"))
            {
                try
                {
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
                        }
                        catch { /* skip malformed lines */ }
                    }
                }
                catch { /* skip unreadable files */ }
            }
        }

        return new CollectorResult
        {
            Collector = "transcripts",
            Day = day,
            Entries = entries,
            Success = true,
            Note = entries.Count == 0 ? $"searched {projectsDir}" : null,
        };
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
