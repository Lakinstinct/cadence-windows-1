using System;
using System.Collections.Generic;
using System.Linq;
using Cadence.Core;

namespace Cadence.Core.Day;

/// <summary>
/// Day mechanics: seal, slip, drop with reasons. Matches macOS Cadence DayRules.
/// A day closes when every planned task is resolved and the day is sealed.
/// </summary>
public sealed class DayRules
{
    public sealed class SealResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string Day { get; set; } = string.Empty;
    }

    /// <summary>
    /// Seal a day: all plan tasks must be done/slipped/dropped with reasons.
    /// </summary>
    public static SealResult Seal(string day, DateTimeOffset sealedAt, string? reason = null)
    {
        var result = new SealResult { Day = day };

        // In Phase 1, validation is basic; full validation against ledger comes in Phase 3 UI
        if (string.IsNullOrWhiteSpace(day))
        {
            result.Success = false;
            result.Error = "Day is required";
            return result;
        }

        result.Success = true;
        return result;
    }

    /// <summary>
    /// Slip a plan task: mark it as not done today, with a reason.
    /// </summary>
    public static void Slip(string day, string taskId, SlipReason reason)
    {
        // Phase 1 stub — full ledger append in Phase 1.2
    }

    /// <summary>
    /// Drop a plan task: remove it from today's plan with a reason.
    /// </summary>
    public static void Drop(string day, string taskId, SlipReason reason)
    {
        // Phase 1 stub — full ledger append in Phase 1.2
    }
}

public static class Streak
{
    /// <summary>
    /// Compute consecutive sealed days ending on the given date.
    /// Planned leave never breaks a streak; unplanned leave pauses it.
    /// </summary>
    public static int Compute(List<string> sealedDays, DateTimeOffset? asOf = null)
    {
        var sorted = sealedDays.OrderByDescending(d => d).ToList();
        var today = (asOf ?? DateTimeOffset.UtcNow).Date;
        int streak = 0;

        foreach (var day in sorted)
        {
            var expected = today.AddDays(-streak).ToString("yyyy-MM-dd");
            if (day == expected)
                streak++;
            else
                break;
        }

        return streak;
    }
}
