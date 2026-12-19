using System;

namespace Cadence.Core.Day;

/// <summary>
/// The kind of a day: workday, weekend, holiday, or leave.
/// Matches macOS Cadence Model.DayKind.
/// </summary>
public enum DayKind
{
    Workday,
    Weekend,
    Holiday,
    LeavePlanned,
    LeaveUnplanned,
}

/// <summary>
/// A day in the calendar: its date, kind, seal state, label, and on-call flag.
/// Matches macOS Cadence Journal.Day.
/// </summary>
public sealed class Day
{
    public string Date { get; set; } = string.Empty; // YYYY-MM-DD
    public DayKind Kind { get; set; } = DayKind.Workday;
    public string? SealedAt { get; set; } // HH:MM local time, or null
    public string? Label { get; set; } // for leave days
    public bool OnCall { get; set; }
}

/// <summary>
/// Rhythm data: usual range by now, today's count, points history.
/// Matches macOS Cadence Journal.Rhythm.
/// </summary>
public sealed class Rhythm
{
    /// <summary>
    /// Usual range: low..high items by now, plus how many workdays contributed.
    /// </summary>
    public (int Low, int High, int Days)? Usual { get; set; }
    public int Today { get; set; }
    public List<RhythmPoint> Points { get; set; } = new();
}

/// <summary>
/// One point in the rhythm history: date and item count (or null if not yet computed).
/// </summary>
public sealed class RhythmPoint
{
    public string Date { get; set; } = string.Empty;
    public int? Items { get; set; }
}
