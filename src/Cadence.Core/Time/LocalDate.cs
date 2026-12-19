using System;

namespace Cadence.Core.Time;

/// <summary>
/// Local date helpers.
/// Matches macOS Cadence Time.LocalDate.
/// </summary>
public static class LocalDate
{
    public static string Today(TimeZoneInfo? tz = null)
    {
        var now = tz != null ? TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz) : DateTimeOffset.UtcNow;
        return now.ToString("yyyy-MM-dd");
    }

    public static string TodayIn(TimeZoneInfo tz) =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz).ToString("yyyy-MM-dd");
}

/// <summary>
/// Day boundary helpers.
/// Matches macOS Cadence Time.DayBoundary.
/// </summary>
public static class DayBoundary
{
    public static (DateTimeOffset Start, DateTimeOffset End) ForDay(string day, TimeZoneInfo? tz = null)
    {
        var date = DateTime.Parse(day);
        var start = new DateTimeOffset(date.Year, date.Month, date.Day, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(1).AddTicks(-1);
        return (start, end);
    }
}

/// <summary>
/// Timestamp helpers.
/// Matches macOS Cadence Time.Timestamp.
/// </summary>
public static class Timestamp
{
    public static string NowIso() => DateTimeOffset.UtcNow.ToString("o");
    public static long NowUnixSeconds() => new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
}
