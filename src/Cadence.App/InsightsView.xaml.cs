using System;
using System.Collections.Generic;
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
/// View-model for one insights chapter card.
/// </summary>
public sealed class InsightsChapterViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string Claim { get; set; } = string.Empty;
    public string Comparison { get; set; } = string.Empty;
    public string Picture { get; set; } = string.Empty;
    public string PictureSubtitle { get; set; } = string.Empty;
}

/// <summary>
/// Insights view — chapters with big numbers, claims, comparisons and pictures.
/// Matches macOS CadenceUI/Insights/InsightsView.swift.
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
                Claim = merged > 0 ? "You have merged pull requests today" : "Merged pull requests today",
                Comparison = "Merged pull requests today",
                Picture = merged > 0 ? merged.ToString() : "—",
                PictureSubtitle = "PRs",
            },
            new()
            {
                Label = "Reviews",
                Number = reviews > 0 ? reviews.ToString() : "—",
                Claim = reviews > 0 ? "You have given code and document reviews today" : "Code and document reviews today",
                Comparison = "Code and document reviews today",
                Picture = reviews > 0 ? reviews.ToString() : "—",
                PictureSubtitle = "reviews",
            },
            new()
            {
                Label = "Day length",
                Number = dayLength > 0 ? $"{dayLength}h" : "—",
                Claim = dayLength > 0 ? "First activity to now" : "Starts with your first input",
                Comparison = "First to last activity",
                Picture = dayLength > 0 ? $"{dayLength}h" : "—",
                PictureSubtitle = "hours",
            },
            new()
            {
                Label = "Beyond the plan",
                Number = beyond > 0 ? beyond.ToString() : "—",
                Claim = beyond > 0 ? "You also logged self-started work" : "Meetings, mentoring and incidents",
                Comparison = "Meetings, mentoring and incidents",
                Picture = beyond > 0 ? beyond.ToString() : "—",
                PictureSubtitle = "other things",
            },
        };

        InsightsChapters.ItemsSource = chapters;
    }
}
