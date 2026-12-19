using System;
using System.Collections.Generic;
using Cadence.Core.Day;
using Xunit;

namespace Cadence.Core.Tests;

public class DayStoryTests
{
    private static DayStory.Input NewInput(string date = "2026-10-01") =>
        new() { Date = date };

    [Fact]
    public void StoreProblemReturnsStoreProblem()
    {
        var input = NewInput();
        input.StoreProblem = true;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.StoreProblem, story.State);
        Assert.Equal("I cannot read your log.", story.Headline);
    }

    [Fact]
    public void PausedReturnsPaused()
    {
        var input = NewInput();
        input.Paused = true;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Paused, story.State);
        Assert.Equal("Capture is paused.", story.Headline);
    }

    [Fact]
    public void SealedReturnsSealed()
    {
        var input = NewInput();
        input.SealedAt = "18:00";
        input.Planned = 3;
        input.Resolved = 3;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Sealed, story.State);
        Assert.Equal("Plan settled, day closed.", story.Headline);
    }

    [Fact]
    public void SealedWithLateAdditionsReturnsEditedAfterWrapUp()
    {
        var input = NewInput();
        input.SealedAt = "18:00";
        input.LateAdditions = 2;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.EditedAfterWrapUp, story.State);
        Assert.Equal("Sealed, with 2 late additions.", story.Headline);
    }

    [Fact]
    public void YesterdayOpenReturnsYesterdayOpen()
    {
        var input = NewInput();
        input.Previous = new DayStory.Previous
        {
            Date = "2026-09-30", GraceOpen = true, SealedBefore = 0, Leads = true
        };
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.YesterdayOpen, story.State);
    }

    [Fact]
    public void ClosedUnsealedReturnsClosedUnsealed()
    {
        var input = NewInput();
        input.Previous = new DayStory.Previous
        {
            Date = "2026-09-30", GraceOpen = false, SealedBefore = 2, Leads = true
        };
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.ClosedUnsealed, story.State);
    }

    [Fact]
    public void LeaveReturnsLeave()
    {
        var input = NewInput();
        input.DayOff = DayStory.DayOff.Leave;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Leave, story.State);
        Assert.Equal("You are on leave.", story.Headline);
    }

    [Fact]
    public void SickReturnsSick()
    {
        var input = NewInput();
        input.DayOff = DayStory.DayOff.Sick;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Sick, story.State);
        Assert.Equal("You are off sick.", story.Headline);
    }

    [Fact]
    public void HolidayReturnsHoliday()
    {
        var input = NewInput();
        input.DayOff = DayStory.DayOff.Holiday;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Holiday, story.State);
    }

    [Fact]
    public void WeekendReturnsWeekend()
    {
        var input = NewInput();
        input.DayOff = DayStory.DayOff.Weekend;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Weekend, story.State);
    }

    [Fact]
    public void FirstRunReturnsFirstRun()
    {
        var input = NewInput();
        input.FirstRun = true;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.FirstRun, story.State);
        Assert.Equal("Hello. I keep time for your work.", story.Headline);
    }

    [Fact]
    public void FirstSyncReturnsFirstSync()
    {
        var input = NewInput();
        input.Importing = new DayStory.Import { Label = "history", Done = 5, Total = 20 };
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.FirstSync, story.State);
        Assert.Equal("Importing history", story.Voice);
    }

    [Fact]
    public void LearningReturnsLearning()
    {
        var input = NewInput();
        input.CountedWorkdays = 1;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Learning, story.State);
    }

    [Fact]
    public void SourceBehindReturnsSourceBehind()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.Behind = new DayStory.Behind { Source = "GitHub", LastSync = "13:40" };
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.SourceBehind, story.State);
    }

    [Fact]
    public void OnCallReturnsOnCall()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.OnCall = true;
        input.Items = 3;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.OnCall, story.State);
    }

    [Fact]
    public void WrapUpDueReturnsWrapUpDue()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.WrapUpReminder = "17:30";
        input.Planned = 2;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.WrapUpDue, story.State);
    }

    [Fact]
    public void NothingLoggedReturnsNothingLogged()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.WrapUpReminder = "17:30";
        input.Planned = 0;
        input.Items = 0;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.NothingLogged, story.State);
    }

    [Fact]
    public void PlanSettledReturnsPlanSettled()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.Planned = 3;
        input.Resolved = 3;
        input.Items = 0;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.PlanSettled, story.State);
    }

    [Fact]
    public void MorningReturnsMorning()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.Planned = 0;
        input.Items = 0;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Morning, story.State);
    }

    [Fact]
    public void PlannedReturnsPlanned()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.Planned = 3;
        input.Items = 0;
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.Planned, story.State);
        Assert.Equal("Your plan is set.", story.Headline);
    }

    [Fact]
    public void InRhythmReturnsInRhythm()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.Items = 5;
        input.UsualByNow = (3, 7);
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.InRhythm, story.State);
    }

    [Fact]
    public void MoreThanUsualReturnsMoreThanUsual()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.Items = 10;
        input.UsualByNow = (3, 7);
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.MoreThanUsual, story.State);
    }

    [Fact]
    public void FewerThanUsualReturnsFewerThanUsual()
    {
        var input = NewInput();
        input.CountedWorkdays = 5;
        input.Items = 1;
        input.UsualByNow = (3, 7);
        var story = new DayStory(input);
        Assert.Equal(DayStory.DayState.FewerThanUsual, story.State);
    }
}

public class CopyRulesTests
{
    [Fact]
    public void AllowsRejectsEnDash()
    {
        Assert.False(CopyRules.Allows("hello\u2013world"));
    }

    [Fact]
    public void AllowsRejectsEmDash()
    {
        Assert.False(CopyRules.Allows("hello\u2014world"));
    }

    [Fact]
    public void AllowsRejectsBannedWord()
    {
        Assert.False(CopyRules.Allows("Your productivity score is high"));
    }

    [Fact]
    public void AllowsRejectsBannedPhrase()
    {
        Assert.False(CopyRules.Allows("you failed the task"));
    }

    [Fact]
    public void AllowsAcceptsCleanText()
    {
        Assert.True(CopyRules.Allows("Plan settled, day closed."));
        Assert.True(CopyRules.Allows("Time to wrap up."));
        Assert.True(CopyRules.Allows("You are on leave."));
    }

    [Fact]
    public void AllowsIsCaseInsensitive()
    {
        Assert.False(CopyRules.Allows("PRODUCTIVITY is bad"));
    }
}
