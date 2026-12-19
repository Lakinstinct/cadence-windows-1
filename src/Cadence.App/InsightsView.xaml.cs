using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using System.Windows.Media;
using System.Windows.Media;
using Cadence.Core;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

public sealed class ConsistencyTile
{
    public string Date { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Color { get; set; } = "#2C2C2E";
}

/// <summary>
/// Insights view — streak, consistency calendar, plan vs done, GenAI usage.
/// Matches macOS CadenceUI/Insights/InsightsView.swift + InsightsModel + charts.
/// </summary>
public partial class InsightsView : UserControl
{
    private readonly StoreDb _store;

    public InsightsView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
    }

    public void Refresh()
    {
        // Streak: count consecutive sealed days
        var allEvents = _store.ReadLedger();
        var sealedDays = allEvents
            .Where(e => e.Kind == Cadence.Core.EntryKind.DaySealed)
            .Select(e => e.Day)
            .Distinct()
            .OrderByDescending(d => d)
            .ToList();

        int streak = 0;
        var today = DateTime.Today;
        foreach (var day in sealedDays)
        {
            var expected = today.AddDays(-streak).ToString("yyyy-MM-dd");
            if (day == expected)
                streak++;
            else
                break;
        }
        StreakCount.Text = $"{streak} day{(streak != 1 ? "s" : "")}";

        // Plan vs done (last 7 days)
        var weekAgo = today.AddDays(-7);
        int planCount = 0, doneCount = 0;
        foreach (var evt in allEvents)
        {
            var evtDay = DateTime.Parse(evt.Day);
            if (evtDay < weekAgo || evtDay > today)
                continue;

            if (evt.Kind == Cadence.Core.EntryKind.PlanTask)
            {
                planCount++;
                var payload = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(evt.PayloadJson);
                if (payload.TryGetProperty("status", out var s) && s.GetString() == "done")
                    doneCount++;
            }
        }
        if (planCount == 0)
            PlanVsDoneText.Text = "—";
        else
        {
            var pct = (int)(doneCount * 100.0 / planCount);
            PlanVsDoneText.Text = $"{pct}%";
        }
        PlanVsDoneNote.Text = $"{doneCount} of {planCount} plan tasks done (7 days)";

        // GenAI usage count
        var genAiCount = allEvents.Count(e => e.Kind == Cadence.Core.EntryKind.GenAI);
        GenAICount.Text = $"{genAiCount} session{(genAiCount != 1 ? "s" : "")}";

        // Consistency calendar tiles (last 28 days)
        var tiles = new List<ConsistencyTile>();
        for (int i = 27; i >= 0; i--)
        {
            var d = today.AddDays(-i);
            var dayStr = d.ToString("yyyy-MM-dd");
            var hasSealed = sealedDays.Contains(dayStr);
            var hasActivity = allEvents.Any(e => e.Day == dayStr && e.Kind == Cadence.Core.EntryKind.Activity);
            string color;
            string label;
            if (hasSealed)
            {
                color = "#32D74B";
                label = $"{dayStr}: sealed";
            }
            else if (hasActivity)
            {
                color = "#0A84FF";
                label = $"{dayStr}: activity";
            }
            else
            {
                color = "#2C2C2E";
                label = $"{dayStr}: no activity";
            }
            tiles.Add(new ConsistencyTile { Date = dayStr, Label = label, Color = color });
        }
        ConsistencyTiles.ItemsSource = tiles;
    }
}
