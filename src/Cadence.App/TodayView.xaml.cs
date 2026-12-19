using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using UserControl = System.Windows.Controls.UserControl;
using Cadence.Core;
using Cadence.Core.Config;
using Cadence.Core.Day;
using Cadence.Core.Model;
using Cadence.Core.Store;
using Cadence.Core.Time;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.App;

/// <summary>
/// View-model for one plan task row in Today's plan card.
/// </summary>
public sealed class TodayPlanTaskViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Ticket { get; set; }
    public string? Reason { get; set; }
    public bool IsDone { get; set; }
}

/// <summary>
/// View-model for one found entry row in Today's Found card.
/// </summary>
public sealed class TodayFoundViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string FamilyColor { get; set; } = "#8E8E93";
}

/// <summary>
/// Today view — hero (day story), plan vs done, metrics, Found today, log field.
/// Matches macOS CadenceUI/Window/Today/TodayView.swift + TodayContent/TodayHero/PlanCard/MetricCardView/FoundCard/LogCard.
/// </summary>
public partial class TodayView : UserControl
{
    private readonly StoreDb _store;
    private string _today => Cadence.Core.Time.LocalDate.TodayIn(TimeZoneInfo.Local);

    // Brushes bound from XAML via code-behind (set in Refresh)
    private SolidColorBrush _worldBgBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#1C1C1E"));
    private SolidColorBrush _worldInkBrush = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FFFFFF"));

    public TodayView(StoreDb store)
    {
        InitializeComponent();
        _store = store;
        Refresh();
        ApplyHeroBrushes();
    }

    public void Refresh()
    {
        var now = DateTimeOffset.UtcNow;
        var context = DayContextReader.Read(_store, _today, now);
        var input = context.StoryInput(now);
        var story = new DayStory(input);

        // --- Hero: day color world ---
        var world = TodayWorldFor(story.State);
        var bgColor = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(world.Bg);
        var inkColor = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(world.Ink);
        _worldBgBrush.Color = bgColor;
        _worldInkBrush.Color = inkColor;

        // Kicker: date + first activity + on call
        var kickerParts = new List<string> { TodayFormatLongDate(input.Date) };
        kickerParts.Add(story.Headline);
        KickerText.Text = string.Join(", ", kickerParts);
        KickerText.Foreground = _worldInkBrush;

        // Headline
        HeadlineText.Text = story.Headline;
        HeadlineText.Foreground = _worldInkBrush;

        // Sentence
        SentenceText.Text = story.Sentence;
        SentenceText.Foreground = _worldInkBrush;

        // Day status
        var isSealed = input.SealedAt != null;
        DayStatusText.Text = isSealed ? "Sealed" : "Open";
        DayStatusText.Foreground = isSealed
            ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#32D74B"))
            : _worldInkBrush;

        // --- Plan vs done ---
        var plan = context.Plan;
        var done = plan.Count(t => t.Status == "done");
        var pct = plan.Count == 0 ? 0 : (int)(done * 100.0 / plan.Count);

        PlanCountText.Text = plan.Count == 0 ? "—" : $"{plan.Count} task{(plan.Count != 1 ? "s" : "")}";
        DoneCountText.Text = done.ToString();
        PlanDetailText.Text = $"{pct}% of plan complete";
        DoneDetailText.Text = $"{done} of {plan.Count} resolved";

        // Plan task rows
        var planVms = plan.Select(t => new TodayPlanTaskViewModel
        {
            Id = t.Id,
            Title = t.Description,
            Ticket = t.Ticket,
            Reason = t.Status == "slipped" ? (t.SlipReason?.ToString() ?? "slipped") : null,
            IsDone = t.Status == "done",
        }).ToList();
        PlanItems.ItemsSource = planVms;

        // --- Metrics ---
        var items = context.Found;
        var merged = items.Count(e => e.Kind == EntryKind.PullRequest);
        var reviews = items.Count(e => e.Kind == EntryKind.Review);
        DeliveryValue.Text = merged > 0 ? merged.ToString() : "—";
        DeliverySentence.Text = merged > 0 ? "You have merged pull requests today" : "Merged pull requests today";
        ReviewsValue.Text = reviews > 0 ? reviews.ToString() : "—";
        ReviewsSentence.Text = reviews > 0 ? "You have given code and document reviews today" : "Code and document reviews today";

        // --- Found today ---
        var found = items.Where(e => e.Status == EntryStatus.Accepted && e.Family != Family.Presence && e.Family != Family.Ai).ToList();
        FoundItems.ItemsSource = found.Select(e => new TodayFoundViewModel
        {
            Title = e.Description,
            Origin = e.Origin.ToString(),
            FamilyColor = FamilyColor(e.Family),
        }).ToList();
        NoFoundText.Visibility = found.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyHeroBrushes()
    {
        // Find the hero Border and set its background
        var heroBorder = FindVisualChild<Border>(this, b => b.Name == "HeroBorder");
        if (heroBorder != null)
            heroBorder.Background = _worldBgBrush;

        KickerText.Foreground = _worldInkBrush;
        HeadlineText.Foreground = _worldInkBrush;
        SentenceText.Foreground = _worldInkBrush;
    }

    private static T? FindVisualChild<T>(DependencyObject obj, Func<T, bool>? predicate = null) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
        {
            var child = VisualTreeHelper.GetChild(obj, i);
            if (child is T t && (predicate == null || predicate(t)))
                return t;
            var found = FindVisualChild(child, predicate);
            if (found != null) return found;
        }
        return null;
    }

    private static ColorWorld TodayWorldFor(DayStory.DayState state)
    {
        return state switch
        {
            DayStory.DayState.FirstRun or DayStory.DayState.FirstSync or DayStory.DayState.Learning => new ColorWorld("lilac", "#D9CCFF", "#1A1033"),
            DayStory.DayState.Morning or DayStory.DayState.Planned => new ColorWorld("butter", "#FFD95A", "#1E1600"),
            DayStory.DayState.InRhythm or DayStory.DayState.MoreThanUsual => new ColorWorld("coral", "#FF9A6B", "#25100A"),
            DayStory.DayState.FewerThanUsual or DayStory.DayState.Weekend => new ColorWorld("sage", "#BFE3CF", "#0B2418"),
            DayStory.DayState.PlanSettled => new ColorWorld("mint", "#7FDDB1", "#04241A"),
            DayStory.DayState.WrapUpDue => new ColorWorld("rose", "#FFB3A8", "#2A0D08"),
            DayStory.DayState.Sealed or DayStory.DayState.EditedAfterWrapUp => new ColorWorld("forest", "#0F3F3A", "#FFFFFF"),
            DayStory.DayState.YesterdayOpen or DayStory.DayState.ClosedUnsealed => new ColorWorld("plum", "#4B2A66", "#FFFFFF"),
            DayStory.DayState.OnCall => new ColorWorld("teal", "#0F5F6B", "#FFFFFF"),
            DayStory.DayState.Leave or DayStory.DayState.Sick or DayStory.DayState.Holiday => new ColorWorld("sky", "#A9D3F5", "#06202F"),
            DayStory.DayState.Paused or DayStory.DayState.SourceBehind or DayStory.DayState.NothingLogged => new ColorWorld("stone", "#D6D7DE", "#16171C"),
            DayStory.DayState.StoreProblem => new ColorWorld("ink", "#26262E", "#FFFFFF"),
            _ => new ColorWorld("stone", "#D6D7DE", "#16171C"),
        };
    }

    private static string FamilyColor(Family family)
    {
        return family switch
        {
            Family.Delivery => "#22C98A",
            Family.Review => "#5B93FF",
            Family.Initiative => "#FF8438",
            Family.Ownership => "#FFBE16",
            Family.Leadership => "#FF5FA2",
            Family.Ai => "#8A66FF",
            _ => "#8E8E93",
        };
    }

    private static string TodayFormatLongDate(string date)
    {
        if (DateTime.TryParse(date, out var d))
            return d.ToString("dddd, MMMM d, yyyy");
        return date;
    }
}

/// <summary>
/// A colour world for a day state (matches macOS CadenceWorld).
/// </summary>
public sealed class ColorWorld
{
    public string Name { get; }
    public string Bg { get; }
    public string Ink { get; }

    public ColorWorld(string name, string bg, string ink)
    {
        Name = name;
        Bg = bg;
        Ink = ink;
    }
}
