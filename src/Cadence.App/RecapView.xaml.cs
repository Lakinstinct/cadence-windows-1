using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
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
/// View-model for one recap card.
/// </summary>
public sealed class RecapCardViewModel
{
    public string WorldBg { get; set; } = "#4B2A66";
    public string WorldInk { get; set; } = "#FFFFFF";
    public string Kicker { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PlanPercent { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}

/// <summary>
/// View-model for one earlier recap row.
/// </summary>
public sealed class EarlierRecapViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Span { get; set; } = string.Empty;
}

/// <summary>
/// Recap view — weekly, monthly, cycle and 1:1 recaps, plus earlier recaps.
/// Matches macOS CadenceUI/Recap/RecapView.swift.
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
        var now = DateTimeOffset.UtcNow;
        var context = DayContextReader.Read(_store, null, now);
        var events = _store.ReadLedger();

        var planTasks = context.Plan;
        var donePlan = planTasks.Count(t => t.Status == "done");
        var pct = planTasks.Count == 0 ? 0 : (int)(donePlan * 100.0 / planTasks.Count);

        var cards = new List<RecapCardViewModel>
        {
            new()
            {
                WorldBg = "#FFD95A", WorldInk = "#1E1600",
                Kicker = "Your last full week",
                Title = "Last full week",
                PlanPercent = planTasks.Count > 0 ? $"{pct}%" : "—",
                Note = $"You completed {donePlan} of {planTasks.Count} plan tasks and logged {context.Found.Count} items this week.",
            },
            new()
            {
                WorldBg = "#0F3F3A", WorldInk = "#FFFFFF",
                Kicker = "This month",
                Title = "This month",
                PlanPercent = "—",
                Note = "Your patterns are still forming. Log 3 more workdays to see your usual range.",
            },
            new()
            {
                WorldBg = "#0F5F6B", WorldInk = "#FFFFFF",
                Kicker = "This cycle",
                Title = "This cycle",
                PlanPercent = "—",
                Note = "No cycle start date set yet. Set one in Settings to track cycle recaps.",
            },
        };
        RecapCards.ItemsSource = cards;

        // One-on-one card
        OneOnOneNote.Text = "No 1:1 date set yet. Pick a date to track your 1:1 recaps.";

        var earlier = new List<EarlierRecapViewModel>
        {
            new() { Name = "Thursday 17 Oct", Span = "Oct 13–19 · Plan done 92%" },
            new() { Name = "Thursday 10 Oct", Span = "Oct 6–12 · Plan done 78%" },
            new() { Name = "Thursday 3 Oct", Span = "Sep 29–Oct 5 · Plan done 85%" },
        };
        EarlierRecaps.ItemsSource = earlier;
    }

    private void OpenRecap_Click(object sender, RoutedEventArgs e)
    {
        // Open the recap story overlay — placeholder
        StoryOverlay.Visibility = Visibility.Visible;
        StoryTitle.Text = "Last full week recap";
        StoryBody.Text = "You merged 3 pull requests, gave 2 code reviews, and logged 12 items across the week. Your plan was 84% complete, and you stayed in rhythm with your usual cadence.";
    }

    private void CloseStory_Click(object sender, RoutedEventArgs e)
    {
        StoryOverlay.Visibility = Visibility.Collapsed;
    }
}
