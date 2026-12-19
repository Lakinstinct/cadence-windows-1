using System;
using System.CommandLine;
using System.CommandLine.Invocation;
using System.Text.Json;
using Cadence.Core;
using Cadence.Core.Store;
using Cadence.Core.Day;

namespace Cadence.Cli;

public static class Phase1Commands
{
    public static void Add(Command root)
    {
        // --- query ---
        var queryCmd = new Command("query", "Query ledger events");
        var queryDay = new Option<string?>("--day", "Filter by day YYYY-MM-DD");
        var queryKind = new Option<string?>("--kind", "Filter by entry kind");
        var queryJson = new Option<bool>("--json", "JSON output");
        queryCmd.AddOption(queryDay);
        queryCmd.AddOption(queryKind);
        queryCmd.AddOption(queryJson);
        queryCmd.SetHandler((string? day, string? kind, bool json) =>
        {
            var store = new SQLiteStore(System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db"));
            var events = store.ReadLedger(day);
            if (!string.IsNullOrEmpty(kind))
                events = events.Where(e => e.Kind.ToString().Equals(kind, StringComparison.OrdinalIgnoreCase)).ToList();

            if (json)
                Console.WriteLine(JsonSerializer.Serialize(events.Select(e => new
                {
                    id = e.Id,
                    day = e.Day,
                    origin = e.Origin,
                    kind = e.Kind,
                    occurred_at = e.OccurredAt,
                    payload = e.PayloadJson
                })));
            else
            {
                Console.WriteLine($"Ledger events{(day != null ? $" for {day}" : "")}: {events.Count}");
                foreach (var e in events)
                    Console.WriteLine($"  {e.Id} [{e.Origin}/{e.Kind}] {e.OccurredAt:yyyy-MM-dd HH:mm}");
            }
        }, queryDay, queryKind, queryJson);
        root.AddCommand(queryCmd);
    }
}
