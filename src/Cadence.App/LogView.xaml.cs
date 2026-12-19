using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using Cadence.Core;
using Cadence.Core.Day;
using Cadence.Core.Model;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

/// <summary>
/// View-model for one log day group.
/// </summary>
public sealed class LogDayViewModel
{
    public string Day { get; set; } = string.Empty;
    public string? History { get; set; }
    public List<LogEntryViewModel> Entries { get; set; } = new();
}

/// <summary>
/// View-model for one log entry row.
/// </summary>
public sealed class LogEntryViewModel
{
    public string Time { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public string Origin { get; set; } = string.Empty;
    public Cadence.Core.Family Family { get; set; } = Cadence.Core.Family.Delivery;
    public string FamilyColor { get; set; } = "#8E8E93";
}

/// <summary>
/// Log view — everything, newest first, grouped by day, with search and kind/origin chips.
/// Matches macOS CadenceUI/Log/LogView.swift + LogScreen.
/// </summary>
public partial class LogView : UserControl
{
    private readonly StoreDb _store;

    public LogView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
    }

    public void Refresh()
    {
        var now = DateTimeOffset.UtcNow;
        var context = DayContextReader.Read(_store, null, now);
        var events = _store.ReadLedger();

        // Group entries by day (newest first)
        var entryEvents = events.Where(e => e.Kind == Cadence.Core.EntryKind.Activity)
            .OrderByDescending(e => e.OccurredAt).ToList();

        var byDay = entryEvents.GroupBy(e => e.Day)
            .OrderByDescending(g => g.Key)
            .Select(g => new LogDayViewModel
            {
                Day = FormatDay(g.Key),
                Entries = g.Select(e =>
                {
                    var payload = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(e.PayloadJson);
                    var title = payload.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty;
                    return new LogEntryViewModel
                    {
                        Time = e.OccurredAt.ToString("HH:mm"),
                        Title = title,
                        Ticket = null,
                        Origin = e.Origin.ToString(),
                        Family = Family.Delivery,
                        FamilyColor = FamilyColor(Cadence.Core.Family.Delivery),
                    };
                }).ToList(),
            }).ToList();

        LogDays.ItemsSource = byDay;
    }

    private static string FormatDay(string date)
    {
        if (DateTime.TryParse(date, out var d))
        {
            var today = DateTime.Today;
            if (d.Date == today) return "Today";
            if (d.Date == today.AddDays(-1)) return "Yesterday";
            return d.ToString("dddd, MMMM d");
        }
        return date;
    }

    private static string FamilyColor(Cadence.Core.Family family)
    {
        return family switch
        {
            Cadence.Core.Family.Delivery => "#22C98A",
            Cadence.Core.Family.Review => "#5B93FF",
            Cadence.Core.Family.Initiative => "#FF8438",
            Cadence.Core.Family.Ownership => "#FFBE16",
            Cadence.Core.Family.Leadership => "#FF5FA2",
            Cadence.Core.Family.Ai => "#8A66FF",
            _ => "#8E8E93",
        };
    }
}
