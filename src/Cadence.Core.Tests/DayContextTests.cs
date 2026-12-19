using System;
using System.Collections.Generic;
using Cadence.Core.Config;
using Cadence.Core.Day;
using Cadence.Core.Store;
using StoreClass = Cadence.Core.Store.Store;
using Xunit;

namespace Cadence.Core.Tests;

public class DayContextTests
{
    private static StoreClass CreateStoreWithEvents(List<(string Type, string Day, string PayloadJson)> events)
    {
        var dbPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence", $"test_{Guid.NewGuid():N}.db");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dbPath)!);
        var store = new StoreClass(dbPath);

        var actor = new Actor { Id = "test", Type = "user" };
        foreach (var (type, day, payload) in events)
        {
            var kind = type switch
            {
                "day.sealed" => EntryKind.Activity,
                "plan.add" => EntryKind.PlanTask,
                "entry.created" => EntryKind.Activity,
                "genai.session" => EntryKind.GenAI,
                "task.resolve" => EntryKind.Activity,
                _ => EntryKind.Activity,
            };
            store.AppendEvent(day, DateTimeOffset.UtcNow, actor, type, payload, kind: kind);
        }

        return store;
    }

    [Fact]
    public void DayContextReadsSealedDay()
    {
        var store = CreateStoreWithEvents(new List<(string Type, string Day, string PayloadJson)>
        {
            ("day.sealed", "2026-10-01", "{}"),
            ("plan.add", "2026-10-01", "{\"description\":\"Test task\",\"ticket\":\"ACME-000000\"}"),
            ("plan.committed", "2026-10-01", "{\"tasks\":[]}"),
            ("entry.created", "2026-10-01", "{\"title\":\"Test entry\",\"kind\":\"activity\"}"),
        });

        var context = DayContextReader.Read(store, "2026-10-01");
        Assert.True(context.View.Day.SealedAt != null, $"SealedAt was null");
        Assert.True(context.Committed);
        Assert.Single(context.View.Entries);
    }

    [Fact]
    public void DayContextCountsPlanTasks()
    {
        var store = CreateStoreWithEvents(new List<(string Type, string Day, string PayloadJson)>
        {
            ("plan.add", "2026-10-01", "{\"description\":\"Task 1\",\"ticket\":\"ACME-000000\"}"),
            ("plan.add", "2026-10-01", "{\"description\":\"Task 2\",\"ticket\":\"ACME-000000\"}"),
        });

        var context = DayContextReader.Read(store, "2026-10-01");
        Assert.Equal(2, context.Plan.Count);
    }

    [Fact]
    public void DayContextCountsAIEntries()
    {
        var store = CreateStoreWithEvents(new List<(string Type, string Day, string PayloadJson)>
        {
            ("genai.session", "2026-10-01", "{}"),
            ("genai.session", "2026-10-01", "{}"),
        });

        var context = DayContextReader.Read(store, "2026-10-01");
        Assert.Equal(2, context.AISessions);
    }

    [Fact]
    public void DayContextPassedReminder()
    {
        var store = CreateStoreWithEvents(new List<(string Type, string Day, string PayloadJson)>
        {
            ("plan.add", "2026-10-01", "{\"description\":\"Task\",\"ticket\":\"ACME-000000\"}"),
        });

        var context = DayContextReader.Read(store, "2026-10-01");
        // Wrap reminder at 17:30. Test at 18:00 (after reminder)
        var reminder = context.PassedReminderAt(new DateTimeOffset(2026, 10, 1, 18, 0, 0, TimeSpan.Zero));
        Assert.Equal("17:30", reminder);
    }

    [Fact]
    public void DayContextStreak()
    {
        var store = CreateStoreWithEvents(new List<(string Type, string Day, string PayloadJson)>
        {
            ("day.sealed", "2026-09-29", "{}"),
            ("day.sealed", "2026-09-30", "{}"),
        });

        var context = DayContextReader.Read(store, "2026-09-30", new DateTimeOffset(2026, 9, 30, 0, 0, 0, TimeSpan.Zero));
        Assert.Equal(2, context.Streak);
    }
}
