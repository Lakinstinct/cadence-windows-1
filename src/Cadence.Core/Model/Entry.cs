using System.Text.Json;

namespace Cadence.Core.Model;

/// <summary>
/// A single journal entry in the ledger.
/// Uses EntryOrigin, EntryKind, Ticket, Link, Family, EntryStatus, ExportPolicy from Cadence.Core.
/// Matches macOS Cadence Model.Entry.
/// </summary>
public sealed class Entry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    public string Day { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public Cadence.Core.EntryOrigin Origin { get; set; }
    public Cadence.Core.EntryKind Kind { get; set; }
    public Cadence.Core.Family Family { get; set; } = Cadence.Core.Family.Delivery;
    public string Description { get; set; } = string.Empty;
    public string? TicketKey { get; set; }
    public Cadence.Core.TicketClass? TicketClass { get; set; }
    public string? Time { get; set; }
    public string? Duration { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? SourceLink { get; set; } // for collected entries
    public List<Cadence.Core.Link> Links { get; set; } = new();
    public Cadence.Core.EntryStatus Status { get; set; } = Cadence.Core.EntryStatus.Accepted;
    public bool Backfilled { get; set; }
    public bool AfterSeal { get; set; }
    public Cadence.Core.ExportPolicy Export { get; set; } = Cadence.Core.ExportPolicy.Include;

    public string ToJson() => JsonSerializer.Serialize(this);
    public static Entry FromJson(string json) => JsonSerializer.Deserialize<Entry>(json)!;
}
