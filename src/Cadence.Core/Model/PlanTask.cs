using System;
using System.Text.Json;

namespace Cadence.Core.Model;

/// <summary>
/// A plan task for a day. Matches macOS Cadence PlanTask model.
/// </summary>
public sealed class PlanTask
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public string Day { get; set; } = string.Empty; // YYYY-MM-DD
    public string Description { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public bool IsSelfInitiated { get; set; }
    public string Status { get; set; } = "open"; // open, done, slipped, dropped
    public SlipReason? SlipReason { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; } // self, agent

    public string ToJson() => JsonSerializer.Serialize(this);
    public static PlanTask FromJson(string json) => JsonSerializer.Deserialize<PlanTask>(json)!;
}

/// <summary>
/// Slip reason for a plan task.
/// </summary>
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum SlipReason : byte
{
    None = 0,
    Blocked = 1,
    Deprioritized = 2,
    Overflow = 3,
    WrongEstimate = 4,
}

/// <summary>
/// A single journal entry in the ledger.
/// </summary>
public sealed class Entry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public string Day { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public EntryOrigin Origin { get; set; }
    public EntryKind Kind { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public string? Time { get; set; }
    public string? Duration { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? SourceLink { get; set; } // for collected entries
}

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum EntryOrigin : byte
{
    Observed = 0,
    Collected = 1,
    Agent = 2,
    Self = 3,
}

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum EntryKind : byte
{
    Activity = 0,
    PlanTask = 1,
    PullRequest = 2,
    Review = 3,
    Meeting = 4,
    Initiative = 5,
    Incident = 6,
    GenAI = 7,
    Leave = 8,
}
