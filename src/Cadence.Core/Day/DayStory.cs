using System;
using System.Collections.Generic;
using System.Linq;

namespace Cadence.Core.Day;

/// <summary>
/// The answer (SPEC.md section 5.2): one pure function from the day to one state, a headline, a sentence
/// and a voice line. Sentences are templates with counts filled in, never invented wording. Every surface
/// reads the same story, so the window, the panel, the menu-bar mark and VoiceOver always agree.
/// Matches macOS Cadence Core.Day.DayStory.
/// </summary>
public sealed class DayStory
{
    /// <summary>
    /// The day states, in the order of section 5.2: the first that applies wins.
    /// </summary>
    public enum DayState
    {
        StoreProblem,
        Paused,
        Sealed,
        EditedAfterWrapUp,
        YesterdayOpen,
        ClosedUnsealed,
        Leave,
        Sick,
        Holiday,
        Weekend,
        FirstRun,
        FirstSync,
        Learning,
        SourceBehind,
        OnCall,
        WrapUpDue,
        NothingLogged,
        PlanSettled,
        Morning,
        Planned,
        InRhythm,
        MoreThanUsual,
        FewerThanUsual,
    }

    /// <summary>
    /// A day on which nothing is expected.
    /// </summary>
    public enum DayOff
    {
        Leave,
        Sick,
        Holiday,
        Weekend,
    }

    /// <summary>
    /// The last workday, when it is still open in its grace window or closed without a seal.
    /// </summary>
    public sealed class Previous
    {
        public string Date { get; set; } = string.Empty;
        public bool GraceOpen { get; set; }
        public int SealedBefore { get; set; }
        public int Planned { get; set; }
        public int Done { get; set; }
        public int Items { get; set; }
        public bool Leads { get; set; } = true;
    }

    /// <summary>
    /// A history import while it runs.
    /// </summary>
    public sealed class Import
    {
        public string Label { get; set; } = string.Empty;
        public int Done { get; set; }
        public int Total { get; set; }
    }

    /// <summary>
    /// A source that feeds the count and is in its failure state or overdue.
    /// </summary>
    public sealed class Behind
    {
        public string Source { get; set; } = string.Empty;
        public string LastSync { get; set; } = string.Empty;
    }

    /// <summary>
    /// Everything the answer needs, already read from the store and the app. Counts are of today.
    /// </summary>
    public sealed class Input
    {
        public string Date { get; set; } = string.Empty;
        public bool StoreProblem { get; set; }
        public bool Paused { get; set; }
        public string? SealedAt { get; set; }
        public int LateAdditions { get; set; }
        public Previous? Previous { get; set; }
        public DayOff? DayOff { get; set; }
        public bool FirstRun { get; set; }
        public Import? Importing { get; set; }
        public int CountedWorkdays { get; set; }
        public Behind? Behind { get; set; }
        public bool OnCall { get; set; }
        public string? WrapUpReminder { get; set; }
        public int Planned { get; set; }
        public int Resolved { get; set; }
        public int Done { get; set; }
        public int Carried { get; set; }
        public int Items { get; set; }
        public int AISessions { get; set; }
        /// <summary>
        /// Usual by now, low to high (section 5.1). Nil when there is no range.
        /// </summary>
        public (int Low, int High)? UsualByNow { get; set; }

        public Input() { }
    }

    /// <summary>
    /// Under this many counted workdays there is no range, and Cadence says it is still learning.
    /// </summary>
    public const int LearningDays = 3;

    public DayState State { get; }
    public string Headline { get; }
    public string Sentence { get; }
    /// <summary>
    /// What VoiceOver reads for the menu-bar mark, and the mark's tooltip.
    /// </summary>
    public string Voice { get; }

    public DayStory(Input day)
    {
        var state = StateOf(day);
        var (headline, sentence, voice) = Words(state, day);
        State = state;
        Headline = headline;
        Sentence = sentence;
        Voice = voice;
    }

    /// <summary>
    /// The order of section 5.2.
    /// </summary>
    private static DayState StateOf(Input d)
    {
        if (d.StoreProblem) return DayState.StoreProblem;
        if (d.Paused) return DayState.Paused;
        if (d.SealedAt != null)
            return d.LateAdditions > 0 ? DayState.EditedAfterWrapUp : DayState.Sealed;
        if (d.Previous != null && d.Previous.Leads)
            return d.Previous.GraceOpen ? DayState.YesterdayOpen : DayState.ClosedUnsealed;
        switch (d.DayOff)
        {
            case DayOff.Leave: return DayState.Leave;
            case DayOff.Sick: return DayState.Sick;
            case DayOff.Holiday: return DayState.Holiday;
            case DayOff.Weekend: return DayState.Weekend;
            case null: break;
        }
        if (d.FirstRun) return DayState.FirstRun;
        if (d.Importing != null) return DayState.FirstSync;
        if (d.CountedWorkdays < LearningDays) return DayState.Learning;
        if (d.Behind != null) return DayState.SourceBehind;
        if (d.OnCall) return DayState.OnCall;
        if (d.WrapUpReminder != null)
            return d.Planned > 0 || d.Items > 0 ? DayState.WrapUpDue : DayState.NothingLogged;
        if (d.Planned > 0 && d.Resolved >= d.Planned) return DayState.PlanSettled;
        if (d.Items == 0) return d.Planned > 0 ? DayState.Planned : DayState.Morning;
        if (!d.UsualByNow.HasValue) return DayState.InRhythm;
        if (d.Items > d.UsualByNow.Value.High) return DayState.MoreThanUsual;
        if (d.Items < d.UsualByNow.Value.Low) return DayState.FewerThanUsual;
        return DayState.InRhythm;
    }

    private static (string Headline, string Sentence, string Voice) Words(DayState state, Input d)
    {
        var items = Count(d.Items, "item");
        var open = Math.Max(0, d.Planned - d.Resolved);
        string? stillOpen = d.Planned == 0
            ? null
            : open == 0 ? "Your plan is settled."
                : $"{Count(open, "planned task")} {(open == 1 ? "is" : "are")} still open.";
        var usual = d.UsualByNow.HasValue
            ? $"usually {d.UsualByNow.Value.Low} to {d.UsualByNow.Value.High} by now"
            : "";
        static string? Join(params string?[] parts) => string.Join(" ", parts.Where(p => p != null));

        switch (state)
        {
            case DayState.StoreProblem:
                return ("I cannot read your log.",
                    "Your data is still on disk and nothing has been changed. Here is what to try.",
                    "Cadence needs attention");
            case DayState.Paused:
                return ("Capture is paused.",
                    "Presence and collectors are off until you resume. Anything you log by hand still counts.",
                    "Capture paused");
            case DayState.Sealed:
                return (
                    d.Planned > 0 ? "Plan settled, day closed." : "Day closed.",
                    $"Sealed at {d.SealedAt ?? "-"}. Everything is accounted for.",
                    "Day sealed");
            case DayState.EditedAfterWrapUp:
                var one = d.LateAdditions == 1;
                var late = one ? "one late addition" : $"{d.LateAdditions} late additions";
                var arrived = one ? "One item arrived" : $"{d.LateAdditions} items arrived";
                var marked = one ? "It is marked as late" : "They are marked as late";
                return (
                    $"Sealed, with {late}.",
                    $"{arrived} after your wrap-up. {marked}, and your sealed numbers do not change.",
                    $"Day sealed, {late}");
            case DayState.YesterdayOpen:
                var name = WeekdayName(d.Previous?.Date ?? d.Date);
                return ($"{name} is still open.",
                    "You can wrap it up today, until 23:59. It will be marked as sealed the next morning.",
                    $"{name} still open");
            case DayState.ClosedUnsealed:
                var name2 = WeekdayName(d.Previous?.Date ?? d.Date);
                var before = d.Previous?.SealedBefore ?? 0;
                var record = before > 0
                    ? $"{Count(before, "day")} {(before == 1 ? "was" : "were")} sealed before it, and that record stands."
                    : null;
                return (
                    $"{name2} closed unsealed.",
                    Join("That is all it means: its entries are kept, and it is marked as not sealed.", record),
                    $"{name2} closed unsealed");
            case DayState.Leave:
                return ("You are on leave.", "Nothing is expected today.", "On leave");
            case DayState.Sick:
                return ("You are off sick.", "Nothing is expected today. Rest up.", "Off sick");
            case DayState.Holiday:
                return ("It is a holiday.", "Nothing is expected today.", "Holiday");
            case DayState.Weekend:
                return ("It is the weekend.",
                    "Anything you log shows as a small mark, and it never counts toward your workdays.",
                    "Weekend");
            case DayState.FirstRun:
                return ("Hello. I keep time for your work.",
                    "Your work log lives on this Mac. A few steps and we are ready.",
                    "Cadence, set up needed");
            case DayState.FirstSync:
                var i = d.Importing ?? new Import { Label = "-", Done = 0, Total = 0 };
                return (
                    "Your history is coming in.",
                    $"Importing {i.Label}: {i.Done} of {Count(i.Total, "workday")} so far, each marked as backfilled. You can use Cadence while this runs.",
                    "Importing history");
            case DayState.Learning:
                var logged = d.CountedWorkdays == 0 ? "No workdays logged yet." : $"{Count(d.CountedWorkdays, "workday")} logged so far.";
                return (
                    "Still learning your rhythm.",
                    $"{logged} After {LearningDays}, you will see your usual range.",
                    $"Cadence, {items} logged");
            case DayState.SourceBehind:
                var b = d.Behind ?? new Behind { Source = "A source", LastSync = "-" };
                var synced = b.LastSync == "-" ? "It has not synced yet" : $"Last synced at {b.LastSync}";
                return (
                    $"{b.Source} is behind.",
                    $"{items} so far. {synced}, so this count may be low.",
                    $"{items} logged, {b.Source} is behind");
            case DayState.OnCall:
                return ("On call today.",
                    $"Incidents get logged as they happen. {items} so far, and your plan can wait if it needs to.",
                    "On call");
            case DayState.WrapUpDue:
                return (
                    "Time to wrap up.",
                    Join($"It is past your {d.WrapUpReminder ?? "-"} reminder.", stillOpen, "It takes under a minute."),
                    "Wrap-up due");
            case DayState.NothingLogged:
                return (
                    "Nothing logged today.",
                    "That can be true, or a source may be off. You can seal it as it is, or mark today as not working.",
                    "Nothing logged today");
            case DayState.PlanSettled:
                return ("Your plan is settled.",
                    "Everything you planned is done or moved. Wrap up whenever you are ready.",
                    "Plan settled");
            case DayState.Morning:
                var carried = d.Carried > 0 ? $"{Count(d.Carried, "task")} carried from yesterday." : null;
                return (
                    $"{WeekdayName(d.Date)} is wide open.",
                    Join(carried, "Pick what matters and the rest gets logged for you."),
                    "Plan your day");
            case DayState.Planned:
                return (
                    "Your plan is set.",
                    $"{Count(d.Planned, "task")} for today, and nothing logged yet. Merges, reviews and sessions appear as they happen.",
                    $"{Count(d.Planned, "task")} planned");
            case DayState.InRhythm:
                var voice = d.Planned > 0 ? $"{d.Done} of {d.Planned} planned done, {items} logged" : $"{items} logged";
                if (!d.UsualByNow.HasValue) return ("Right in your rhythm.", $"{items} logged so far.", voice);
                return ("Right in your rhythm.", Join($"{items} logged, about your usual for now.", stillOpen), voice);
            case DayState.MoreThanUsual:
                return (
                    "More logged than usual.",
                    Join($"{items} so far, and {usual}. That is a count, not a verdict.", stillOpen),
                    $"{items} logged, more than usual");
            case DayState.FewerThanUsual:
                var ai = d.AISessions > 0 ? $", including {Count(d.AISessions, "Claude Code session")}" : "";
                return (
                    "Fewer items logged so far.",
                    $"{items}, and {usual}. Long-running work does not show here{ai}.",
                    $"{items} logged");
            default:
                throw new InvalidOperationException($"Unknown day story state: {state}");
        }
    }

    private static string Count(int n, string noun) => $"{n} {noun}{(n == 1 ? "" : "s")}";

    private static string WeekdayName(string dateStr)
    {
        if (DateTime.TryParse(dateStr, out var date))
            return date.DayOfWeek switch
            {
                DayOfWeek.Monday => "Monday",
                DayOfWeek.Tuesday => "Tuesday",
                DayOfWeek.Wednesday => "Wednesday",
                DayOfWeek.Thursday => "Thursday",
                DayOfWeek.Friday => "Friday",
                DayOfWeek.Saturday => "Saturday",
                DayOfWeek.Sunday => "Sunday",
                _ => dateStr,
            };
        return dateStr;
    }
}

/// <summary>
/// The copy rules of section 6.6 that a machine can check: no en or em dash, and none of the banned words.
/// Matches macOS Cadence Core.Day.CopyRules.
/// </summary>
public static class CopyRules
{
    /// <summary>
    /// Whole words or phrases, matched without regard to case.
    /// </summary>
    public static readonly string[] Banned = { "productivity", "score", "missed", "you failed" };

    public static bool Allows(string text)
    {
        if (text.Contains("\u2013") || text.Contains("\u2014"))
            return false;
        var words = System.Text.RegularExpressions.Regex.Split(text.ToLowerInvariant(), @"[^a-z']+")
            .Where(w => w.Length > 0)
            .ToList();
        return !Banned.Any(phrase =>
        {
            var parts = phrase.Split(' ');
            if (words.Count < parts.Length) return false;
            return Enumerable.Range(0, words.Count - parts.Length + 1)
                .Any(i => words.Skip(i).Take(parts.Length).SequenceEqual(parts));
        });
    }
}
