using System;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Media;
using UserControl = System.Windows.Controls.UserControl;
using Cadence.Core.Store;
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
        var cards = new List<RecapCardViewModel>
        {
            new()
            {
                WorldBg = "#FFD95A", WorldInk = "#1E1600",
                Kicker = "Thursday 24 Oct, your last full week",
                Title = "Last full week",
                PlanPercent = "84%",
                Note = "You merged 3 PRs, gave 2 reviews, and logged 12 items across the week.",
            },
            new()
            {
                WorldBg = "#0F3F3A", WorldInk = "#FFFFFF",
                Kicker = "October, this month",
                Title = "This month",
                PlanPercent = "—",
                Note = "Your patterns are still forming. Log 3 more workdays to see your usual range.",
            },
            new()
            {
                WorldBg = "#0F5F6B", WorldInk = "#FFFFFF",
                Kicker = "Cycle 3, this cycle",
                Title = "This cycle",
                PlanPercent = "—",
                Note = "No cycle start date set yet. Set one in Settings to track cycle recaps.",
            },
        };
        RecapCards.ItemsSource = cards;

        var earlier = new List<EarlierRecapViewModel>
        {
            new() { Name = "Thursday 17 Oct", Span = "Oct 13–19 · Plan done 92%" },
            new() { Name = "Thursday 10 Oct", Span = "Oct 6–12 · Plan done 78%" },
            new() { Name = "Thursday 3 Oct", Span = "Sep 29–Oct 5 · Plan done 85%" },
        };
        EarlierRecaps.ItemsSource = earlier;
    }
}
