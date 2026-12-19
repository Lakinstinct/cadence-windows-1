using System;
using System.Text.Json;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.Core.Journal;

/// <summary>
/// Day context — everything known about a specific day.
/// Matches macOS Cadence Journal.DayContext.
/// </summary>
public sealed class DayContext
{
    public string Day { get; set; } = string.Empty;
    public int EntryCount { get; set; }
    public int PlanCount { get; set; }
    public int DoneCount { get; set; }
    public int SlippedCount { get; set; }
    public int DroppedCount { get; set; }
    public string Status { get; set; } = "open";
    public string? SealReason { get; set; }
    public DateTimeOffset? SealedAt { get; set; }
    public ulong HeadHash { get; set; }
    public string? Summary { get; set; }
}

/// <summary>
/// Day mechanics: seal, slip, drop — writing ledger events.
/// Matches macOS Cadence Journal.DayMechanics.
/// Uses Cadence.Core.SlipReason.
/// </summary>
public sealed class DayMechanics
{
    private readonly StoreDb _store;

    public DayMechanics(StoreDb store)
    {
        _store = store;
    }

    public sealed class SealResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string Day { get; set; } = string.Empty;
        public ulong EventId { get; set; }
    }

    /// <summary>
    /// Seal a day: append a seal event to the ledger.
    /// </summary>
    public SealResult Seal(string day, DateTimeOffset sealedAt, string? reason = null, Actor? actor = null)
    {
        var result = new SealResult { Day = day };

        if (string.IsNullOrWhiteSpace(day))
        {
            result.Success = false;
            result.Error = "Day is required";
            return result;
        }

        var payload = new
        {
            action = "seal",
            day,
            reason,
            sealed_at = sealedAt.ToString("o"),
        };
        var payloadJson = JsonSerializer.Serialize(payload);

        var eventId = _store.AppendEvent(
            day, sealedAt, actor ?? new Actor { Id = "system", Type = "system" }, "day.sealed", payloadJson);

        result.Success = true;
        result.EventId = eventId;
        return result;
    }

    /// <summary>
    /// Slip a plan task: append a slip event with reason.
    /// </summary>
    public sealed class SlipResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string Day { get; set; } = string.Empty;
        public string TaskId { get; set; } = string.Empty;
        public Cadence.Core.SlipReason Reason { get; set; }
        public ulong EventId { get; set; }
    }

    public SlipResult Slip(string day, string taskId, Cadence.Core.SlipReason reason, DateTimeOffset occurredAt, Actor? actor = null)
    {
        var result = new SlipResult { Day = day, TaskId = taskId, Reason = reason };

        var payload = new
        {
            type = "plan.resolved",
            day,
            task_id = taskId,
            status = "slipped",
            reason = reason.ToString(),
            reason_note = (string?)null,
            links = Array.Empty<string>(),
            occurred_at = occurredAt.ToString("o"),
        };
        var payloadJson = JsonSerializer.Serialize(payload);

        var eventId = _store.AppendEvent(
            day, occurredAt, actor ?? new Actor { Id = "system", Type = "system" }, "plan.resolved", payloadJson);

        result.Success = true;
        result.EventId = eventId;
        return result;
    }

    /// <summary>
    /// Drop a plan task: append a drop event with reason.
    /// </summary>
    public sealed class DropResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string Day { get; set; } = string.Empty;
        public string TaskId { get; set; } = string.Empty;
        public Cadence.Core.SlipReason Reason { get; set; }
        public ulong EventId { get; set; }
    }

    public DropResult Drop(string day, string taskId, Cadence.Core.SlipReason reason, DateTimeOffset occurredAt, Actor? actor = null)
    {
        var result = new DropResult { Day = day, TaskId = taskId, Reason = reason };

        var payload = new
        {
            type = "plan.resolved",
            day,
            task_id = taskId,
            status = "dropped",
            reason = reason.ToString(),
            reason_note = (string?)null,
            links = Array.Empty<string>(),
            occurred_at = occurredAt.ToString("o"),
        };
        var payloadJson = JsonSerializer.Serialize(payload);

        var eventId = _store.AppendEvent(
            day, occurredAt, actor ?? new Actor { Id = "system", Type = "system" }, "plan.resolved", payloadJson);

        result.Success = true;
        result.EventId = eventId;
        return result;
    }
}

/// <summary>
/// Day ring: the visual summary of a day's progress.
/// Matches macOS Cadence Journal.DayRing.
/// </summary>
public sealed class DayRing
{
    public string Day { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Done { get; set; }
    public int Slipped { get; set; }
    public int Dropped { get; set; }
    public int Remaining => Total - Done - Slipped - Dropped;
    public double CompletionPercent => Total == 0 ? 0 : (double)Done / Total * 100;
    public string Status { get; set; } = "open";
}

/// <summary>
/// Day summary rendering — text summary of a day.
/// Matches macOS Cadence Journal.Summary + SummaryRendering.
/// </summary>
public static class DaySummary
{
    public static string Render(DayContext context)
    {
        var lines = new System.Text.StringBuilder();
        lines.AppendLine($"Day: {context.Day}");
        lines.AppendLine($"Status: {context.Status}");
        lines.AppendLine($"Plan: {context.PlanCount} tasks ({context.DoneCount} done, {context.SlippedCount} slipped, {context.DroppedCount} dropped)");
        if (!string.IsNullOrEmpty(context.Summary))
            lines.AppendLine($"Summary: {context.Summary}");
        return lines.ToString();
    }
}
