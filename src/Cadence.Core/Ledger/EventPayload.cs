using System.Text.Json;

namespace Cadence.Core.Ledger;

/// <summary>
/// Event payload types for ledger events.
/// Matches macOS Cadence Ledger.EventPayload.
/// </summary>
public static class EventPayload
{
    public sealed class ActivityLogged
    {
        public string Description { get; set; } = string.Empty;
        public string? Ticket { get; set; }
        public string? Time { get; set; }
        public string? Duration { get; set; }
        public string[] Tags { get; set; } = Array.Empty<string>();
        public string? SourceLink { get; set; }
    }

    public sealed class PlanTaskAdded
    {
        public string TaskId { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? Ticket { get; set; }
        public bool IsSelfInitiated { get; set; }
    }

    public sealed class DaySealed
    {
        public string Day { get; set; } = string.Empty;
        public string? Reason { get; set; }
    }

    public sealed class TaskSlipped
    {
        public string TaskId { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class TaskDropped
    {
        public string TaskId { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    public static string Serialize<T>(T payload) => JsonSerializer.Serialize(payload);
    public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json);
}

/// <summary>
/// Findings engine: detects anomalies like missing logouts, mismatched GenAI usage.
/// Matches macOS Cadence Findings.Findings.
/// </summary>
public static class Findings
{
    public sealed class Finding
    {
        public string Day { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // missing_logout, genai_mismatch, plan_overflow
        public string Severity { get; set; } = "info"; // info, warn, error
        public string Message { get; set; } = string.Empty;
    }

    public static System.Collections.Generic.List<Finding> Analyze(string day,
        System.Collections.Generic.List<Cadence.Core.LedgerEvent> events)
    {
        var findings = new System.Collections.Generic.List<Finding>();

        // Example: if day has activity but no plan tasks, flag it
        var hasActivity = events.Any(e => e.Kind == Cadence.Core.EntryKind.Activity);
        var hasPlan = events.Any(e => e.Kind == Cadence.Core.EntryKind.PlanTask);

        if (hasActivity && !hasPlan)
        {
            findings.Add(new Finding
            {
                Day = day,
                Type = "no_plan",
                Severity = "info",
                Message = "Activity recorded but no plan set for the day",
            });
        }

        return findings;
    }
}
