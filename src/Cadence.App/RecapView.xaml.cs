using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using UserControl = System.Windows.Controls.UserControl;
using System.Windows.Media;
using Cadence.Core;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

public sealed class FindingViewModel
{
    public string Day { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = "info";
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Recap view — weekly recap and findings engine.
/// Matches macOS CadenceUI/Recap/RecapView.swift + RecapModel + Findings engine.
/// </summary>
public partial class RecapView : UserControl
{
    private readonly StoreDb _store;

    public RecapView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
    }

    public void Refresh()
    {
        var allEvents = _store.ReadLedger();
        var today = DateTime.Today;

        // Last 7 days summary
        var weekAgo = today.AddDays(-7);
        var weekEvents = allEvents.Where(e =>
        {
            var d = DateTime.Parse(e.Day);
            return d >= weekAgo && d <= today;
        }).ToList();

        int activityCount = weekEvents.Count(e => e.Kind == Cadence.Core.EntryKind.Activity);
        int planCount = weekEvents.Count(e => e.Kind == Cadence.Core.EntryKind.PlanTask);
        int doneCount = weekEvents.Count(e =>
            e.Kind == Cadence.Core.EntryKind.PlanTask &&
            System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(e.PayloadJson)
                .TryGetProperty("status", out var s) && s.GetString() == "done");
        int sealedDays = weekEvents.Where(e => e.Kind == Cadence.Core.EntryKind.DaySealed)
            .Select(e => e.Day).Distinct().Count();

        RecapText.Text =
            $"Last 7 days: {activityCount} activities logged, {planCount} plan tasks, " +
            $"{doneCount} done ({ (planCount == 0 ? 0 : (int)(doneCount * 100.0 / planCount)) }%), " +
            $"{sealedDays} day{(sealedDays != 1 ? "s" : "")} sealed.";

        // Findings
        var findings = new List<FindingViewModel>();
        foreach (var day in weekEvents.Select(e => e.Day).Distinct())
        {
            var dayEvents = weekEvents.Where(e => e.Day == day).ToList();
            var hasActivity = dayEvents.Any(e => e.Kind == Cadence.Core.EntryKind.Activity);
            var hasPlan = dayEvents.Any(e => e.Kind == Cadence.Core.EntryKind.PlanTask);

            if (hasActivity && !hasPlan)
            {
                findings.Add(new FindingViewModel
                {
                    Day = day,
                    Type = "no_plan",
                    Severity = "info",
                    Message = "Activity recorded but no plan set for the day",
                });
            }
        }

        FindingsList.ItemsSource = findings;
    }
}
