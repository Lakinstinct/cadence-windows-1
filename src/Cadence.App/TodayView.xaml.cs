using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using Cadence.Core;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

public sealed class TodayEntryViewModel
{
    public string Time { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
}

/// <summary>
/// Today view — ring, plan vs done, entries.
/// Matches macOS CadenceUI/Window/Today/TodayView.swift + TodayHero/TodayCards/TodayInput.
/// </summary>
public partial class TodayView : UserControl
{
    private readonly StoreDb _store;
    private string _today => Cadence.Core.Time.LocalDate.Today();

    public TodayView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
    }

    public void Refresh()
    {
        var events = _store.ReadLedger(_today);

        // Day status
        var isSealed = events.Any(e => e.Kind == Cadence.Core.EntryKind.DaySealed);
        DayStatusText.Text = isSealed ? "Sealed" : "Open";
        DayStatusText.Foreground = isSealed
            ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#32D74B"))
            : new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FFFFFF"));

        // Plan vs done
        var planEvents = events.Where(e => e.Kind == Cadence.Core.EntryKind.PlanTask).ToList();
        var doneEvents = planEvents.Where(e =>
        {
            var payload = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(e.PayloadJson);
            return payload.TryGetProperty("status", out var s) && s.GetString() == "done";
        }).ToList();

        PlanCountText.Text = $"{planEvents.Count} task{(planEvents.Count != 1 ? "s" : "")}";
        DoneCountText.Text = doneEvents.Count.ToString();

        var pct = planEvents.Count == 0 ? 0 : (int)(doneEvents.Count * 100.0 / planEvents.Count);
        PlanDetailText.Text = $"{pct}% of plan complete";
        DoneDetailText.Text = $"{doneEvents.Count} of {planEvents.Count} resolved";

        // Entries
        TodayEntries.ItemsSource = null;
        var entryVms = new List<TodayEntryViewModel>();
        foreach (var evt in events.Where(e => e.Kind == Cadence.Core.EntryKind.Activity).OrderBy(e => e.OccurredAt))
        {
            var payload = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(evt.PayloadJson);
            entryVms.Add(new TodayEntryViewModel
            {
                Time = evt.OccurredAt.ToString("HH:mm"),
                Description = payload.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                Origin = evt.Origin.ToString(),
            });
        }
        TodayEntries.ItemsSource = entryVms;

        NoEntriesText.Visibility = entryVms.Count == 0 ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }
}
