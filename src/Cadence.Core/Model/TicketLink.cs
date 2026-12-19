using System.Text.Json.Serialization;

namespace Cadence.Core;

/// <summary>
/// Ticket class: assigned (from a real ticket key) or self-initiated (placeholder).
/// Matches macOS Cadence Model.TicketClass.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TicketClass : byte
{
    Assigned = 0,
    SelfInitiated = 1,
}

/// <summary>
/// A ticket reference: key + class. Matches macOS Cadence Model.Ticket.
/// </summary>
public sealed class Ticket
{
    public string Key { get; set; } = string.Empty;
    public TicketClass Class { get; set; } = TicketClass.Assigned;

    public Ticket() { }
    public Ticket(string key, TicketClass @class)
    {
        Key = key;
        Class = @class;
    }
}

/// <summary>
/// Link kind: how a URL is classified.
/// Matches macOS Cadence Model.LinkKind.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LinkKind : byte
{
    Pr = 0,
    Ticket = 1,
    Doc = 2,
    Other = 3,
}

/// <summary>
/// A hyperlink on an entry. Matches macOS Cadence Model.Link.
/// </summary>
public sealed class Link
{
    public LinkKind Kind { get; set; } = LinkKind.Other;
    public string Url { get; set; } = string.Empty;

    public Link() { }
    public Link(LinkKind kind, string url)
    {
        Kind = kind;
        Url = url;
    }

    /// <summary>
    /// A link whose kind is guessed from the URL path.
    /// </summary>
    public static Link Inferred(string url)
    {
        var lower = url.ToLowerInvariant();
        if (lower.Contains("/pull/") || lower.Contains("/pulls/"))
            return new Link(LinkKind.Pr, url);
        if (lower.Contains("/browse/"))
            return new Link(LinkKind.Ticket, url);
        return new Link(LinkKind.Other, url);
    }

    public override bool Equals(object? obj) =>
        obj is Link other && Kind == other.Kind && Url == other.Url;

    public override int GetHashCode() => (Kind, Url).GetHashCode();
}

/// <summary>
/// Entry family: what kind of work an entry represents.
/// Matches macOS Cadence Model.Family.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Family : byte
{
    Delivery = 0,
    Review = 1,
    Initiative = 2,
    Incident = 3,
    Mentoring = 4,
    Learning = 5,
    Ownership = 6,
    Leadership = 7,
    Presence = 8,
    Ai = 9,
    Note = 10,
}

/// <summary>
/// Entry status: accepted, proposed, moved.
/// Matches macOS Cadence Model.EntryStatus.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EntryStatus : byte
{
    Accepted = 0,
    Proposed = 1,
    Moved = 2,
}

/// <summary>
/// Export policy: whether an entry is included in proofs.
/// Matches macOS Cadence Model.ExportPolicy.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ExportPolicy : byte
{
    Include = 0,
    Digest = 1,
    Redact = 2,
}

/// <summary>
/// Presence source: where presence data came from.
/// Matches macOS Cadence Model.PresenceSource.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PresenceSource : byte
{
    Collected = 0,
    Self = 1,
    Agent = 2,
}
