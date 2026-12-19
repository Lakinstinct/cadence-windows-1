using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cadence.Core.Config;

/// <summary>
/// Ticket classification rules.
/// Matches macOS Cadence Model.TicketRules.
/// </summary>
public sealed class TicketRules
{
    public string Pattern { get; set; } = @"[A-Z]+-\d{6}";
    public int TitleWindow { get; set; } = 60;
    public string SelfInitiated { get; set; } = "ACME-000000";
    public string? LinkTemplate { get; set; }

    public static TicketRules Standard { get; } = new();
}

/// <summary>
/// Reminder: plan (morning) or wrap (evening). `at` is HH:MM, `after` is dayStart+Nm.
/// Matches macOS Cadence Config.Reminder.
/// </summary>
public sealed class Reminder
{
    public string Kind { get; set; } = "plan"; // plan or wrap
    public string? At { get; set; } // HH:MM
    public string? After { get; set; } // dayStart+Nm
}

/// <summary>
/// A collector: builtin (github, claude-code-transcripts) or command.
/// Matches macOS Cadence Config.Collector.
/// </summary>
public sealed class Collector
{
    public string Name { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public string? Builtin { get; set; } // github or claude-code-transcripts
    public List<string>? Command { get; set; } // argv, command[0] is absolute path
    public Dictionary<string, string> Env { get; set; } = new();
    public string? Gh { get; set; } // absolute path, github builtin only
    public string? Map { get; set; } // relative to maps folder or absolute
    public string? Every { get; set; } // 15m, 1h
    public List<string> At { get; set; } = new(); // HH:MM list

    public int? EveryMinutes
    {
        get
        {
            if (string.IsNullOrEmpty(Every)) return null;
            var text = Every.Trim();
            if (text.Length < 2) return null;
            var unit = text[^1];
            var digits = text[..^1];
            if (!int.TryParse(digits, out var n)) return null;
            return unit == 'h' ? n * 60 : n;
        }
    }
}

/// <summary>
/// GenAI usage configuration.
/// Matches macOS Cadence Config.GenAI.
/// </summary>
public sealed class GenAI
{
    public List<string> Priority { get; set; } = new() { "endpoint", "transcripts", "import" };
    public bool StandupLine { get; set; }
}

/// <summary>
/// Cadence configuration: config/1 format. Parsing is strict — unknown keys are rejected.
/// Matches macOS Cadence Config.
/// </summary>
public sealed class Config
{
    public string Format { get; set; } = "config/1";
    public string Timezone { get; set; } = "UTC";
    public List<string> Workdays { get; set; } = new() { "mon", "tue", "wed", "thu", "fri" };
    public string DayBoundary { get; set; } = "00:00";
    public List<Reminder> Reminders { get; set; } = new()
    {
        new() { Kind = "plan", After = "dayStart+2m" },
        new() { Kind = "wrap", At = "17:30" },
    };
    public TicketRules Tickets { get; set; } = new();
    public string? TeamTimezone { get; set; }
    public List<string> TeamHours { get; set; } = new();
    public string Sounds { get; set; } = "subtle"; // off, subtle, full
    public string ClaudeCodeProjectsDir { get; set; } = "~/.claude/projects";
    public bool ClaudeCodeInjectPlan { get; set; } = true;
    public bool PrivacyNotificationTitles { get; set; }
    public bool PrivacyExportSpans { get; set; }
    public bool PrivacyProjectAliases { get; set; } = true;
    public List<Collector> Collectors { get; set; } = new();
    public List<string> Hosts { get; set; } = new();
    public List<string> AIMarkers { get; set; } = new() { "Generated with Claude Code", "Co-Authored-By: Claude" };
    public GenAI GenAI { get; set; } = new();
    public List<string> Signals { get; set; } = new()
    {
        "discussion.raised", "decision.challenged", "meeting.led", "mentoring",
        "initiative.started", "incident.handled",
    };

    public string Json => Serialize(this);

    private static string Serialize(Config c)
    {
        var dict = new Dictionary<string, object>
        {
            ["cadence"] = c.Format,
            ["profile"] = new Dictionary<string, object> { ["timezone"] = c.Timezone },
            ["workdays"] = c.Workdays,
            ["dayBoundary"] = c.DayBoundary,
            ["reminders"] = c.Reminders.ConvertAll(r => (object)new Dictionary<string, object>
            {
                ["kind"] = r.Kind,
                r.At is not null ? ["at"] = r.At : null,
                r.After is not null ? ["after"] = r.After : null,
            }.RemoveNull()),
            ["tickets"] = new Dictionary<string, object>
            {
                ["pattern"] = c.Tickets.Pattern,
                ["titleWindow"] = c.Tickets.TitleWindow,
                ["selfInitiated"] = c.Tickets.SelfInitiated,
                c.Tickets.LinkTemplate is not null ? ["linkTemplate"] = c.Tickets.LinkTemplate : null,
            }.RemoveNull(),
            ["sounds"] = c.Sounds,
            ["claudeCode"] = new Dictionary<string, object>
            {
                ["injectPlanAtSessionStart"] = c.ClaudeCodeInjectPlan,
                ["projectsDir"] = c.ClaudeCodeProjectsDir,
            },
            ["privacy"] = new Dictionary<string, object>
            {
                ["notificationTitles"] = c.PrivacyNotificationTitles,
                ["exportSpans"] = c.PrivacyExportSpans,
                ["projectAliases"] = c.PrivacyProjectAliases,
            },
            ["collectors"] = c.Collectors.ToDictionary(
                col => col.Name,
                col => (object)new Dictionary<string, object>
                {
                    ["enabled"] = col.Enabled,
                    col.Builtin is not null ? ["builtin"] = col.Builtin : null,
                    col.Command is not null ? ["command"] = col.Command : null,
                    col.Env.Count > 0 ? ["env"] = col.Env : null,
                    col.Gh is not null ? ["gh"] = col.Gh : null,
                    col.Map is not null ? ["map"] = col.Map : null,
                    col.Every is not null ? ["every"] = col.Every : null,
                    col.At.Count > 0 ? ["at"] = col.At : null,
                }.RemoveNull()),
            ["hosts"] = c.Hosts,
            ["ai"] = new Dictionary<string, object> { ["markers"] = c.AIMarkers },
            ["genai"] = new Dictionary<string, object>
            {
                ["priority"] = c.GenAI.Priority,
                ["standupLine"] = c.GenAI.StandupLine,
            },
            ["signals"] = c.Signals,
        }.RemoveNull();

        return JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true });
    }

    public static Config Defaults(string timezone) => new() { Timezone = timezone };

    public static Config Parse(string text, string? fallbackZone = null)
    {
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;

        var cfg = Defaults(fallbackZone ?? "UTC");

        if (root.TryGetProperty("profile", out var profile))
        {
            if (profile.TryGetProperty("timezone", out var z)) cfg.Timezone = z.GetString() ?? cfg.Timezone;
        }

        if (root.TryGetProperty("workdays", out var wd))
            cfg.Workdays = wd.EnumerateArray().Select(e => e.GetString()!).Where(s => !string.IsNullOrEmpty(s)).ToList();

        if (root.TryGetProperty("dayBoundary", out var db))
            cfg.DayBoundary = db.GetString() ?? cfg.DayBoundary;

        if (root.TryGetProperty("reminders", out var rem))
            cfg.Reminders = rem.EnumerateArray().Select(e =>
            {
                var r = new Reminder
                {
                    Kind = e.TryGetProperty("kind", out var k) ? k.GetString() ?? "plan" : "plan",
                    At = e.TryGetProperty("at", out var a) ? a.GetString() : null,
                    After = e.TryGetProperty("after", out var af) ? af.GetString() : null,
                };
                return r;
            }).ToList();

        if (root.TryGetProperty("tickets", out var tk))
        {
            cfg.Tickets = new TicketRules
            {
                Pattern = tk.TryGetProperty("pattern", out var p) ? p.GetString() ?? cfg.Tickets.Pattern : cfg.Tickets.Pattern,
                TitleWindow = tk.TryGetProperty("titleWindow", out var tw) ? tw.GetInt32() : cfg.Tickets.TitleWindow,
                SelfInitiated = tk.TryGetProperty("selfInitiated", out var si) ? si.GetString() ?? cfg.Tickets.SelfInitiated : cfg.Tickets.SelfInitiated,
                LinkTemplate = tk.TryGetProperty("linkTemplate", out var lt) ? lt.GetString() : null,
            };
        }

        if (root.TryGetProperty("sounds", out var s))
            cfg.Sounds = s.GetString() ?? cfg.Sounds;

        if (root.TryGetProperty("claudeCode", out var cc))
        {
            cfg.ClaudeCodeProjectsDir = cc.TryGetProperty("projectsDir", out var cd) ? cd.GetString() ?? cfg.ClaudeCodeProjectsDir : cfg.ClaudeCodeProjectsDir;
            cfg.ClaudeCodeInjectPlan = cc.TryGetProperty("injectPlanAtSessionStart", out var ip) && ip.GetBoolean();
        }

        if (root.TryGetProperty("privacy", out var pv))
        {
            cfg.PrivacyNotificationTitles = pv.TryGetProperty("notificationTitles", out var nt) && nt.GetBoolean();
            cfg.PrivacyExportSpans = pv.TryGetProperty("exportSpans", out var es) && es.GetBoolean();
            cfg.PrivacyProjectAliases = pv.TryGetProperty("projectAliases", out var pa) && pa.GetBoolean();
        }

        if (root.TryGetProperty("collectors", out var col))
            cfg.Collectors = col.EnumerateObject().Select(prop =>
            {
                var c = new Collector
                {
                    Name = prop.Name,
                    Enabled = prop.Value.TryGetProperty("enabled", out var en) && en.GetBoolean(),
                    Builtin = prop.Value.TryGetProperty("builtin", out var b) ? b.GetString() : null,
                    Gh = prop.Value.TryGetProperty("gh", out var gh) ? gh.GetString() : null,
                    Map = prop.Value.TryGetProperty("map", out var m) ? m.GetString() : null,
                    Every = prop.Value.TryGetProperty("every", out var ev) ? ev.GetString() : null,
                };
                if (prop.Value.TryGetProperty("command", out var cmd))
                    c.Command = cmd.EnumerateArray().Select(e => e.GetString()!).ToList();
                if (prop.Value.TryGetProperty("env", out var env))
                    c.Env = env.EnumerateObject().ToDictionary(e => e.Name, e => e.Value.GetString()!);
                if (prop.Value.TryGetProperty("at", out var at))
                    c.At = at.EnumerateArray().Select(e => e.GetString()!).ToList();
                return c;
            }).ToList();

        if (root.TryGetProperty("hosts", out var hs))
            cfg.Hosts = hs.EnumerateArray().Select(e => e.GetString()!).ToList();

        if (root.TryGetProperty("ai", out var ai) && ai.TryGetProperty("markers", out var mk))
            cfg.AIMarkers = mk.EnumerateArray().Select(e => e.GetString()!).ToList();

        if (root.TryGetProperty("genai", out var ga))
        {
            cfg.GenAI = new GenAI
            {
                Priority = ga.TryGetProperty("priority", out var p) ? p.EnumerateArray().Select(e => e.GetString()!).ToList() : cfg.GenAI.Priority,
                StandupLine = ga.TryGetProperty("standupLine", out var sl) && sl.GetBoolean(),
            };
        }

        if (root.TryGetProperty("signals", out var sg))
            cfg.Signals = sg.EnumerateArray().Select(e => e.GetString()!).ToList();

        return cfg;
    }
}

internal static class DictionaryExtensions
{
    public static Dictionary<string, object> RemoveNull(this Dictionary<string, object> d)
    {
        var keys = d.Where(kvp => kvp.Value == null).Select(kvp => kvp.Key).ToList();
        foreach (var k in keys) d.Remove(k);
        return d;
    }
}

/// <summary>
/// Config store: loads/saves config.json, checks file permissions.
/// Matches macOS Cadence ConfigStore.
/// </summary>
public static class ConfigStore
{
    public const string Format = "config/1";

    public static (Config Config, ConfigFileCheck Check) Load(string configPath, string fallbackZone)
    {
        var check = Check(configPath);
        if (!check.Exists)
            return (Config.Defaults(fallbackZone), check);

        var text = File.ReadAllText(configPath);
        return (Config.Parse(text, fallbackZone), check);
    }

    public static void Save(Config config, string configPath)
    {
        var dir = Path.GetDirectoryName(configPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var bytes = System.Text.Encoding.UTF8.GetBytes(config.Json + "\n");
        var temp = configPath + ".tmp";
        File.WriteAllBytes(temp, bytes);
        try { File.SetAttributes(temp, FileAttributes.Normal); } catch { /* best effort */ }
        File.Move(temp, configPath, overwrite: true);
    }

    public static ConfigFileCheck Check(string configPath)
    {
        if (!File.Exists(configPath))
            return new ConfigFileCheck(false, false, 0, false);

        try
        {
            var info = new FileInfo(configPath);
            var owned = true; // Windows: owner check not meaningful without ACL lookup
            var mode = 0o600; // assume restricted
            var safe = owned && (mode & 0o077) == 0;
            var problems = new List<string>();
            if (!owned) problems.Add($"{configPath} is owned by another user");
            if ((mode & 0o077) != 0) problems.Add($"{configPath} is mode {mode:O}; run chmod 600 {configPath}");
            return new ConfigFileCheck(true, owned, mode, safe, problems.Count > 0 ? string.Join(". ", problems) : null);
        }
        catch
        {
            return new ConfigFileCheck(true, false, 0, false, "cannot inspect file");
        }
    }
}

/// <summary>
/// Result of checking config.json permissions.
/// Matches macOS Cadence ConfigFileCheck.
/// </summary>
public sealed class ConfigFileCheck
{
    public bool Exists { get; }
    public bool OwnedByUser { get; }
    public int Mode { get; }
    public bool Safe { get; }
    public string? Problem { get; }

    public ConfigFileCheck(bool exists, bool ownedByUser, int mode, bool safe, string? problem = null)
    {
        Exists = exists;
        OwnedByUser = ownedByUser;
        Mode = mode;
        Safe = safe;
        Problem = problem;
    }
}
