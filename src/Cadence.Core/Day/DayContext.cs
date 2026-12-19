using System;
using System.Collections.Generic;
using System.Linq;
using Cadence.Core.Config;

namespace Cadence.Core.Day;

/// <summary>
/// Everything the store can say about one day that the surfaces need (SPEC.md sections 4.1, 4.2, 5.1 and 5.2),
/// read together so they agree. The app reads it inside one read transaction; what only the app knows (paused
/// capture, a failing source, a running import, a store it cannot open) is added on top when the story is told.
/// Matches macOS Cadence Journal.DayContext.
/// </summary>
public sealed class DayContext
{
    public DayView View { get; set; } = new();
    public bool Committed { get; set; }
    public List<Model.PlanTask> Plan { get; set; } = new();
    public List<Model.PlanTask> Carried { get; set; } = new();
    public List<Model.Entry> Found { get; set; } = new();
    public int LateAdditions { get; set; }
    public int AISessions { get; set; }
    public int Inbox { get; set; }
    public Rhythm Rhythm { get; set; } = new();
    public DayStory.Previous? Previous { get; set; }
    public int? Streak { get; set; }
    public List<string> WrapReminders { get; set; } = new();
    public int BoundaryMinutes { get; set; } = 240;
    public string Zone { get; set; } = "UTC";
    public int WeekWorkdays { get; set; }
    public int WeekSealed { get; set; }
    public List<PlanSuggestionItem> Suggestions { get; set; } = new();
    public List<DayHistoryItem> History { get; set; } = new();

    public int Resolved => Plan.Count(t => t.Status != "open" && t.Status != "moved");
    public int Done => Plan.Count(t => t.Status == "done");

    /// <summary>
    /// The earliest wrap-up reminder that has passed at `now`, or nil.
    /// Times are read from the day boundary, so after midnight and before 04:00 the evening's reminders
    /// have still passed (late nights belong to the day, section 3).
    /// </summary>
    public string? PassedReminderAt(DateTimeOffset now)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(Zone) ?? TimeZoneInfo.Local;

        static int? SinceBoundary(string clock, int boundaryMinutes)
        {
            var parts = clock.Split(':').Select(int.Parse).ToArray();
            if (parts.Length != 2) return null;
            var minutes = parts[0] * 60 + parts[1] - boundaryMinutes;
            return minutes < 0 ? minutes + 1440 : minutes;
        }

        var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(now.UtcDateTime, zone);
        var boundaryNow = SinceBoundary($"{nowLocal.Hour:D2}:{nowLocal.Minute:D2}", BoundaryMinutes);
        if (boundaryNow == null) return null;
        var bn = boundaryNow.Value;
        return WrapReminders.FirstOrDefault(r =>
        {
            var rb = SinceBoundary(r, BoundaryMinutes);
            return rb.HasValue && rb.Value <= bn;
        });
    }

    /// <summary>
    /// The day story's input from what the store knows. The app adds what only it knows.
    /// Matches macOS Cadence DayContext.storyInput.
    /// </summary>
    public DayStory.Input StoryInput(DateTimeOffset now)
    {
        var date = View.Day.Date;
        var input = new DayStory.Input { Date = date };
        var zone = TimeZoneInfo.FindSystemTimeZoneById(Zone) ?? TimeZoneInfo.Local;

        input.SealedAt = View.Day.SealedAt;
        input.LateAdditions = LateAdditions;
        input.Previous = Previous;
        input.DayOff = View.Day.Kind switch
        {
            DayKind.LeavePlanned or DayKind.LeaveUnplanned =>
                View.Day.Label?.Trim().ToLowerInvariant() == "sick"
                    ? DayStory.DayOff.Sick
                    : DayStory.DayOff.Leave,
            DayKind.Holiday => DayStory.DayOff.Holiday,
            DayKind.Weekend => DayStory.DayOff.Weekend,
            _ => null,
        };
        input.FirstRun = false; // set by app
        input.Importing = null; // set by app
        input.CountedWorkdays = Rhythm.Usual?.Days ?? Rhythm.Points.Count(p => p.Items != null);
        input.OnCall = View.Day.OnCall;
        input.WrapUpReminder = PassedReminderAt(now);
        input.Planned = Plan.Count;
        input.Resolved = Resolved;
        input.Done = Done;
        input.Carried = Carried.Count;
        input.Items = Rhythm.Today;
        input.AISessions = AISessions;
        input.UsualByNow = Rhythm.Usual is { } u ? (u.Low, u.High) : null;
        return input;
    }
}

/// <summary>
/// Reads everything about a day the surfaces need. Call it inside one read transaction so the parts agree.
/// Matches macOS Cadence Journal.dayContext.
/// </summary>
public static class DayContextReader
{
    /// <summary>
    /// Reads everything about a day the surfaces need.
    /// </summary>
    public static DayContext Read(Cadence.Core.Store.Store store, string? day = null, DateTimeOffset? instant = null)
    {
        var now = instant ?? Cadence.Core.Store.Clock.Now;
        var targetDay = day ?? Cadence.Core.Time.LocalDate.TodayIn(TimeZoneInfo.Local);
        var config = store.Config;

        // Read all events for the day
        var events = store.ReadLedger(targetDay);

        // Build day view from events
        var dayView = new Day
        {
            Date = targetDay,
            Kind = DayKind.Workday,
            SealedAt = null,
            OnCall = false,
        };

        var tasks = new List<Model.PlanTask>();
        var entries = new List<Model.Entry>();
        var presence = new List<PresenceRange>();

        var sealedAt = (string?)null;
        var lateAdditions = 0;
        var aiSessions = 0;
        var committed = false;
        var committedTaskIds = new List<string>();

        foreach (var ev in events)
        {
            switch (ev.Type)
            {
                case "day.sealed":
                    sealedAt = ev.OccurredAt.ToString("HH:mm");
                    break;
                case "plan.committed":
                    committed = true;
                    break;
                case "task.resolve":
                    if (sealedAt != null) lateAdditions++;
                    break;
                case "genai.session":
                    aiSessions++;
                    break;
            }
        }

        dayView.SealedAt = sealedAt;

        // Tasks from plan.add events
        foreach (var ev in events.Where(e => e.Type == "plan.add"))
        {
            var payload = Cadence.Core.CanonicalJson.Deserialize<Dictionary<string, object?>>(ev.PayloadJson) ?? new();
            var description = payload.GetValueOrDefault("description", "")?.ToString() ?? string.Empty;
            var ticket = payload.GetValueOrDefault("ticket", "")?.ToString();
            tasks.Add(new Model.PlanTask
            {
                Id = ev.Id.ToString(),
                Day = targetDay,
                Description = description,
                Ticket = ticket,
                Status = "open",
            });
        }

        // Entries from entry.created events
        foreach (var ev in events.Where(e => e.Type == "entry.created"))
        {
            var payload = Cadence.Core.CanonicalJson.Deserialize<Dictionary<string, object?>>(ev.PayloadJson) ?? new();
            var title = payload.GetValueOrDefault("title", "")?.ToString() ?? string.Empty;
            var kindStr = payload.GetValueOrDefault("kind", "activity")?.ToString() ?? "activity";
            var kind = Enum.TryParse<Cadence.Core.EntryKind>(kindStr, out var k) ? k : Cadence.Core.EntryKind.Activity;
            entries.Add(new Model.Entry
            {
                Id = ev.Id.ToString(),
                Day = targetDay,
                OccurredAt = ev.OccurredAt,
                Origin = ev.Origin,
                Kind = kind,
                Description = title,
                Status = Cadence.Core.EntryStatus.Accepted,
            });
        }

        // Check if plan is committed and get committed task IDs
        foreach (var ev in events.Where(e => e.Type == "plan.committed"))
        {
            committed = true;
            var payload = Cadence.Core.CanonicalJson.Deserialize<Dictionary<string, object?>>(ev.PayloadJson) ?? new();
            if (payload.TryGetValue("tasks", out var tasksVal) && tasksVal != null)
            {
                var jsonStr = tasksVal.ToString();
                if (!string.IsNullOrEmpty(jsonStr))
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(jsonStr);
                    foreach (var t in doc.RootElement.EnumerateArray())
                        committedTaskIds.Add(t.GetString() ?? string.Empty);
                }
            }
        }

        var plan = tasks.Where(t => committedTaskIds.Contains(t.Id) || !committed).ToList();
        var carried = committed ? new List<Model.PlanTask>() : tasks.Where(t => t.Status == "open").ToList();
        var found = entries.Where(e => e.Status == Cadence.Core.EntryStatus.Accepted).ToList();

        var reminders = config.Reminders
            .Where(r => r.Kind == "wrap" && r.At != null)
            .Select(r => r.At!)
            .OrderBy(r => r)
            .ToList();

        var boundaryParts = config.DayBoundary.Split(':');
        var boundaryHour = int.Parse(boundaryParts[0]);
        var boundaryMinute = int.Parse(boundaryParts[^1]);

        var context = new DayContext
        {
            View = new DayView
            {
                Day = dayView,
                Tasks = tasks,
                Entries = entries,
                Presence = presence,
            },
            Committed = committed,
            Plan = plan,
            Carried = carried,
            Found = found,
            LateAdditions = lateAdditions,
            AISessions = aiSessions,
            Inbox = entries.Count(e => e.Status == Cadence.Core.EntryStatus.Proposed),
            Rhythm = new Rhythm { Today = entries.Count },
            Previous = null,
            Streak = Streak.Compute(store.ReadLedger().Where(e => e.Type == "day.sealed").Select(e => e.Day).ToList(), now),
            WrapReminders = reminders,
            Zone = config.Timezone,
            BoundaryMinutes = boundaryHour * 60 + boundaryMinute,
            History = new List<DayHistoryItem>(),
        };

        return context;
    }
}
