using System;
using System.Collections.Generic;
using System.Linq;
using Cadence.Core.Store;

namespace Cadence.Core.Projections;

/// <summary>
/// Projection rebuild: replay all ledger events into day-level projections.
/// Byte-identical rebuild is a Phase 1 exit criterion.
/// </summary>
public sealed class DayProjection
{
    public string Day { get; set; } = string.Empty;
    public int EntryCount { get; set; }
    public int PlanCount { get; set; }
    public int DoneCount { get; set; }
    public int SlippedCount { get; set; }
    public int DroppedCount { get; set; }
    public string Status { get; set; } = "open"; // open, sealed
    public string? SealReason { get; set; }
    public DateTimeOffset? SealedAt { get; set; }
    public ulong HeadHash { get; set; }
}

public sealed class LedgerProjector
{
    public List<DayProjection> Project(List<Cadence.Core.LedgerEvent> events)
    {
        var byDay = events.GroupBy(e => e.Day).ToDictionary(g => g.Key, g => g.ToList());
        var projections = new List<DayProjection>();

        foreach (var (day, dayEvents) in byDay.OrderBy(kvp => kvp.Key))
        {
            var planCount = dayEvents.Count(e => e.Kind == Cadence.Core.EntryKind.PlanTask);
            var doneCount = dayEvents.Count(e => e.Kind == Cadence.Core.EntryKind.PlanTask && IsDone(e));
            var slippedCount = dayEvents.Count(e => e.Kind == Cadence.Core.EntryKind.PlanTask && IsSlipped(e));
            var droppedCount = dayEvents.Count(e => e.Kind == Cadence.Core.EntryKind.PlanTask && IsDropped(e));

            var sealEvent = dayEvents.LastOrDefault(e => e.PayloadJson.Contains("\"action\":\"seal\"", StringComparison.OrdinalIgnoreCase));
            var status = sealEvent != null ? "sealed" : "open";

            projections.Add(new DayProjection
            {
                Day = day,
                EntryCount = dayEvents.Count,
                PlanCount = planCount,
                DoneCount = doneCount,
                SlippedCount = slippedCount,
                DroppedCount = droppedCount,
                Status = status,
                HeadHash = dayEvents.Last().EventHash,
            });
        }

        return projections;
    }

    private static bool IsDone(Cadence.Core.LedgerEvent e) =>
        e.PayloadJson.Contains("\"status\":\"done\"", StringComparison.OrdinalIgnoreCase);

    private static bool IsSlipped(Cadence.Core.LedgerEvent e) =>
        e.PayloadJson.Contains("\"status\":\"slipped\"", StringComparison.OrdinalIgnoreCase);

    private static bool IsDropped(Cadence.Core.LedgerEvent e) =>
        e.PayloadJson.Contains("\"status\":\"dropped\"", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Rebuild all projections from the ledger. Used for verification and cache invalidation.
/// </summary>
public static class Rebuild
{
    public static List<DayProjection> Run(SQLiteStore store)
    {
        var events = store.ReadLedger();
        var projector = new LedgerProjector();
        return projector.Project(events);
    }
}
