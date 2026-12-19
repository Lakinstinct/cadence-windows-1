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
