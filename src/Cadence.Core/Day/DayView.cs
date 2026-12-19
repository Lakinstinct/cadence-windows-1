using System;
using System.Collections.Generic;

namespace Cadence.Core.Day;

/// <summary>
/// A presence span as a day shows it. Matches macOS Cadence Journal.PresenceRange.
/// </summary>
public sealed class PresenceRange
{
    public string Start { get; set; } = string.Empty;
    public string End { get; set; } = string.Empty;
    public Cadence.Core.PresenceSource Source { get; set; } = Cadence.Core.PresenceSource.Collected;
}

/// <summary>
/// Everything recorded for one day. Matches macOS Cadence Journal.DayView.
/// </summary>
public sealed class DayView
{
    public Day Day { get; set; } = new();
    public List<Model.PlanTask> Tasks { get; set; } = new();
    public List<Model.Entry> Entries { get; set; } = new();
    public List<PresenceRange> Presence { get; set; } = new();
}

/// <summary>
/// One day's seal or reopening in history.
/// Matches macOS Cadence Journal.DayHistoryItem.
/// </summary>
public sealed class DayHistoryItem
{
    public string Date { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // day.sealed or day.reopened
    public string? At { get; set; } // HH:MM local time
    public string? Actor { get; set; }
}

/// <summary>
/// One history import while it runs.
/// Matches macOS Cadence DayStory.Import.
/// </summary>
public sealed class ImportProgress
{
    public string Label { get; set; } = string.Empty;
    public int Done { get; set; }
    public int Total { get; set; }
}

/// <summary>
/// Something the morning plan may suggest.
/// Matches macOS Cadence Journal.PlanSuggestionItem.
/// </summary>
public sealed class PlanSuggestionItem
{
    public string Title { get; set; } = string.Empty;
    public Cadence.Core.Family Family { get; set; } = Cadence.Core.Family.Delivery;
    public string Reason { get; set; } = string.Empty;
}
