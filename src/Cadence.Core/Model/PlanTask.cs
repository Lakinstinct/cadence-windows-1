using System;
using System.Text.Json;

namespace Cadence.Core.Model;

/// <summary>
/// A plan task for a day. Matches macOS Cadence PlanTask model.
/// Uses EntryOrigin, EntryKind, SlipReason from Cadence.Core (LedgerEvent.cs).
/// </summary>
public sealed class PlanTask
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public string Day { get; set; } = string.Empty; // YYYY-MM-DD
    public string Description { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public bool IsSelfInitiated { get; set; }
    public string Status { get; set; } = "open"; // open, done, slipped, dropped
    public Cadence.Core.SlipReason? SlipReason { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; } // self, agent

    public string ToJson() => JsonSerializer.Serialize(this);
    public static PlanTask FromJson(string json) => JsonSerializer.Deserialize<PlanTask>(json)!;
}

/// <summary>
/// A single journal entry in the ledger.
/// Uses EntryOrigin, EntryKind from Cadence.Core (LedgerEvent.cs).
/// </summary>
public sealed class Entry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public string Day { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public Cadence.Core.EntryOrigin Origin { get; set; }
    public Cadence.Core.EntryKind Kind { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public string? Time { get; set; }
    public string? Duration { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? SourceLink { get; set; } // for collected entries
}
