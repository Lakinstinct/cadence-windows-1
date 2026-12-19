using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using UserControl = System.Windows.Controls.UserControl;
using Application = System.Windows.Application;
using Media = System.Windows.Media;
using Cadence.Core;
using Cadence.Core.Day;
using Cadence.Core.Model;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

/// <summary>
/// View-model for one insights chapter card.
/// </summary>
public sealed class InsightsChapterViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string Trend { get; set; } = string.Empty; // "up", "down", or empty
    public string Claim { get; set; } = string.Empty;
    public string Comparison { get; set; } = string.Empty;
    public string Picture { get; set; } = string.Empty;
    public string PictureSubtitle { get; set; } = string.Empty;
    public bool ShowTable { get; set; }
}

/// <summary>
/// Insights view — chapters with big numbers, claims, comparisons and pictures.
/// Matches macOS CadenceUI/Insights/InsightsView.swift.
/// </summary>
public partial class InsightsView : UserControl
{
    private readonly StoreDb _store;
    private string _range = "week";

    public InsightsView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
        UpdateRangeButtons();
    }

    public void Refresh()
    {
        var now = DateTimeOffset.UtcNow;
        var context = DayContextReader.Read(_store, null, now);
        var events = _store.ReadLedger();

        var items = context.Found;
        var merged = items.Count(e => e.Kind == EntryKind.PullRequest);
        var reviews = items.Count(e => e.Kind == EntryKind.Review);
        var dayLength = items.Count(e => e.Kind == EntryKind.Activity);
        var beyond = items.Count(e => e.Family == Family.Initiative || e.Family == Family.Ownership || e.Family == Family.Leadership);

        var chapters = new List<InsightsChapterViewModel>
        {
            new()
            {
                Label = "Delivery",
                Number = merged > 0 ? merged.ToString() : "—",
                Unit = "PRs",
                Trend = merged > 0 ? "up" : "",
                Claim = merged > 0 ? "You have merged pull requests this week" : "Merged pull requests this week",
                Comparison = "Merged pull requests this week",
                Picture = merged > 0 ? merged.ToString() : "—",
                PictureSubtitle = "PRs",
            },
            new()
            {
                Label = "Reviews",
                Number = reviews > 0 ? reviews.ToString() : "—",
                Unit = "reviews",
                Trend = reviews > 0 ? "up" : "",
                Claim = reviews > 0 ? "You have given code and document reviews this week" : "Code and document reviews this week",
                Comparison = "Code and document reviews this week",
                Picture = reviews > 0 ? reviews.ToString() : "—",
                PictureSubtitle = "reviews",
            },
            new()
            {
                Label = "Day length",
                Number = dayLength > 0 ? $"{dayLength}h" : "—",
                Unit = "",
                Trend = dayLength > 0 ? "up" : "",
                Claim = dayLength > 0 ? "First activity to now this week" : "Starts with your first input",
                Comparison = "First to last activity this week",
                Picture = dayLength > 0 ? $"{dayLength}h" : "—",
                PictureSubtitle = "hours",
            },
            new()
            {
                Label = "Beyond the plan",
                Number = beyond > 0 ? beyond.ToString() : "—",
                Unit = "",
                Trend = beyond > 0 ? "up" : "",
                Claim = beyond > 0 ? "You also logged self-started work this week" : "Meetings, mentoring and incidents",
                Comparison = "Meetings, mentoring and incidents this week",
                Picture = beyond > 0 ? beyond.ToString() : "—",
                PictureSubtitle = "other things",
            },
        };

        InsightsChapters.ItemsSource = chapters;
        EmptyState.Visibility = chapters.All(c => c.Number == "—") ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateRangeButtons()
    {
        SetRangeButton(RangeWeek, _range == "week");
        SetRangeButton(RangeMonth, _range == "month");
        SetRangeButton(RangeCycle, _range == "cycle");
    }

    private static void SetRangeButton(Button btn, bool active)
    {
        btn.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        btn.Background = active ? (Media.SolidColorBrush)Application.Current.FindResource("AccentColor") : null;
        btn.Foreground = active
            ? (Media.SolidColorBrush)Application.Current.FindResource("TextPrimary")
            : (Media.SolidColorBrush)Application.Current.FindResource("TextSecondary");
    }

    private void RangeWeek_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        _range = "week";
        UpdateRangeButtons();
        Refresh();
    }

    private void RangeMonth_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        _range = "month";
        UpdateRangeButtons();
        Refresh();
    }

    private void RangeCycle_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        _range = "cycle";
        UpdateRangeButtons();
        Refresh();
    }
}
