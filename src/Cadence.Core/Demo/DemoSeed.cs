using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;

namespace Cadence.Core.Demo;

/// <summary>
/// ACME October 2026 demo data seeder. Everything is synthetic: ACME tickets, git.example.com links,
/// a sample name. Writes go through Store.AppendEvent. The clock moves before each write so recorded
/// times follow the day: start between 09:30 and 10:15, work during the day, wrap-up between 17:20 and 18:30.
/// Refuses any ledger with events beyond its genesis.
/// Matches macOS Cadence Core.Demo.DemoSeed.
/// </summary>
public static class DemoSeed
{
    public const string Timezone = "Asia/Kolkata";
    public const string ProfileName = "Sample Person";
    public const string ProfileRole = "Software Engineer";
    public const string StartInstant = "2026-10-01T03:30:00Z";

    private static readonly string[] ReviewTitles = new[]
    {
        "Reviewed idempotency keys for refunds",
        "Reviewed settlement batch job",
        "Reviewed rate limiter headers",
        "Reviewed retry jitter tests",
        "Reviewed webhook signature check",
        "Reviewed queue metrics",
        "Reviewed partner sandbox fixtures",
        "Reviewed ledger clock fix",
        "Reviewed capture timeout change",
        "Reviewed replay prototype",
        "Reviewed dead letter script",
        "Reviewed settlement schema migration",
    };

    private enum Outcome { Done, Reprioritised, Blocked, Dropped, Carried }

    private sealed class PlannedTask
    {
        public string Title { get; set; } = string.Empty;
        public Outcome Outcome { get; set; }
    }

    private sealed class PR
    {
        public string Repo { get; set; } = string.Empty;
        public int Number { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Ticket { get; set; } = string.Empty;
        public bool SelfInitiated { get; set; }
    }

    private sealed class DayScript
    {
        public string Date { get; set; } = string.Empty;
        public List<PlannedTask> Tasks { get; set; } = new();
        public List<PR> PRs { get; set; } = new();
        public int Reviews { get; set; }
        public int Sessions { get; set; }
        public bool OnCall { get; set; }
        public List<string> Logs { get; set; } = new();
        public string? Note { get; set; }
    }

    private static readonly Random Rng = new(2026);
    private static int Noise(int n) => Rng.Next(n);

    private static readonly List<DayScript> Days = new()
    {
        new()
        {
            Date = "2026-10-01",
            Tasks = new()
            {
                new() { Title = "ACME-482844 Idempotency keys for refunds", Outcome = Outcome.Done },
                new() { Title = "Settlement batch reconciliation notes", Outcome = Outcome.Done },
                new() { Title = "Capture timeout dashboard panel", Outcome = Outcome.Reprioritised },
                new() { Title = "Draft idempotency ADR", Outcome = Outcome.Done },
                new() { Title = "Webhook signature docs cleanup", Outcome = Outcome.Carried },
            },
            PRs = new() { new() { Repo = "refunds", Number = 371, Title = "ACME-482844 Idempotency keys for refunds", Ticket = "ACME-482844" } },
            Reviews = 3, Sessions = 2,
            Logs = new() { "Paired on settlement tests" },
            Note = "Week note: retry budget is the main risk this month",
        },
        new()
        {
            Date = "2026-10-05",
            Tasks = new()
            {
                new() { Title = "ACME-482858 Batch settlement writes", Outcome = Outcome.Done },
                new() { Title = "Retry budget config review", Outcome = Outcome.Blocked },
                new() { Title = "Ledger test clock fix", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "ledger-core", Number = 376, Title = "ACME-482858 Batch settlement writes", Ticket = "ACME-482858" } },
            Reviews = 2, Sessions = 3,
            Logs = new() { "Wrote capture runbook section" },
        },
        new()
        {
            Date = "2026-10-06",
            Tasks = new()
            {
                new() { Title = "Queue backpressure metrics spike", Outcome = Outcome.Done },
                new() { Title = "Replay fixture review", Outcome = Outcome.Reprioritised },
                new() { Title = "ACME-482861 Rate limiter headers", Outcome = Outcome.Done },
                new() { Title = "Partner sandbox fixture audit", Outcome = Outcome.Dropped },
                new() { Title = "Settlement schema migration plan", Outcome = Outcome.Carried },
            },
            PRs = new(),
            Reviews = 2, Sessions = 2,
            Logs = new() { "Alert routing for partner callbacks" },
        },
        new()
        {
            Date = "2026-10-07",
            Tasks = new()
            {
                new() { Title = "Capture path retry tests", Outcome = Outcome.Done },
                new() { Title = "Refund ledger edge cases", Outcome = Outcome.Done },
                new() { Title = "Oncall runbook update", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "webhooks", Number = 380, Title = "Replay fixture cleanup", Ticket = "ACME-000000", SelfInitiated = true } },
            Reviews = 3, Sessions = 0,
            Logs = new() { "Investigated flaky refund test" },
        },
        new()
        {
            Date = "2026-10-08",
            Tasks = new()
            {
                new() { Title = "ACME-482867 Retry jitter tests", Outcome = Outcome.Done },
                new() { Title = "Webhook replay prototype design", Outcome = Outcome.Done },
                new() { Title = "Ledger reconciliation query", Outcome = Outcome.Done },
                new() { Title = "Capture path logging cleanup", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "capture-api", Number = 382, Title = "ACME-482861 Rate limiter headers", Ticket = "ACME-482861" } },
            Reviews = 2, Sessions = 3,
            Logs = new() { "Helped onboard a new starter" },
        },
        new()
        {
            Date = "2026-10-09",
            Tasks = new()
            {
                new() { Title = "Partner callback retries", Outcome = Outcome.Done },
                new() { Title = "Dead letter queue dashboards", Outcome = Outcome.Done },
                new() { Title = "Batch writer idempotency check", Outcome = Outcome.Reprioritised },
                new() { Title = "Refund webhook schema notes", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "capture-api", Number = 384, Title = "ACME-482867 Retry jitter tests", Ticket = "ACME-482867" } },
            Reviews = 3, Sessions = 2,
            Logs = new() { "Drafted partner callback notes" },
        },
        new()
        {
            Date = "2026-10-12",
            Tasks = new()
            {
                new() { Title = "Settlement batch review prep", Outcome = Outcome.Done },
                new() { Title = "Capture timeout alerts", Outcome = Outcome.Done },
                new() { Title = "On call handover notes", Outcome = Outcome.Done },
                new() { Title = "Partner fixture schema", Outcome = Outcome.Done },
            },
            PRs = new(),
            Reviews = 2, Sessions = 3,
            Logs = new() { "Cleaned up webhook fixtures" },
        },
        new()
        {
            Date = "2026-10-13",
            Tasks = new()
            {
                new() { Title = "Replay prototype scope doc", Outcome = Outcome.Done },
                new() { Title = "Refund queue metrics naming", Outcome = Outcome.Dropped },
                new() { Title = "ACME-482882 Settlement schema migration", Outcome = Outcome.Done },
                new() { Title = "Queue backpressure ADR", Outcome = Outcome.Done },
                new() { Title = "Settlement reconciliation backfill", Outcome = Outcome.Carried },
            },
            PRs = new() { new() { Repo = "refunds", Number = 388, Title = "ACME-482879 Refund ledger balance check", Ticket = "ACME-482879" } },
            Reviews = 2, Sessions = 2,
            Logs = new() { "Queue backpressure design review" },
            Note = "Week note: queue sizing decision lands Friday",
        },
        new()
        {
            Date = "2026-10-14",
            Tasks = new()
            {
                new() { Title = "Settlement batch retry guard", Outcome = Outcome.Done },
                new() { Title = "Capture replay limits", Outcome = Outcome.Done },
                new() { Title = "Refund webhook docs", Outcome = Outcome.Done },
                new() { Title = "Ops handover checklist", Outcome = Outcome.Carried },
            },
            PRs = new() { new() { Repo = "ledger-core", Number = 390, Title = "ACME-482882 Settlement schema migration", Ticket = "ACME-482882" } },
            Reviews = 3, Sessions = 3,
            Logs = new() { "Triaged settlement alerts" },
        },
        new()
        {
            Date = "2026-10-15",
            Tasks = new()
            {
                new() { Title = "Partner sandbox fixture audit follow up", Outcome = Outcome.Done },
                new() { Title = "Capture logs sampling", Outcome = Outcome.Done },
                new() { Title = "Settlement writer metrics", Outcome = Outcome.Done },
            },
            PRs = new(),
            Reviews = 2, Sessions = 0,
            Logs = new() { "Updated capture dashboards" },
        },
        new()
        {
            Date = "2026-10-16",
            Tasks = new()
            {
                new() { Title = "Queue backpressure follow up", Outcome = Outcome.Done },
                new() { Title = "Webhook retry backoff", Outcome = Outcome.Blocked },
                new() { Title = "Pairing notes for new starter", Outcome = Outcome.Done },
                new() { Title = "Refund reconciliation spot check", Outcome = Outcome.Carried },
            },
            PRs = new() { new() { Repo = "capture-api", Number = 393, Title = "ACME-482890 Queue backpressure metrics", Ticket = "ACME-482890" } },
            Reviews = 3, Sessions = 2,
            Logs = new() { "Pairing with a new starter on the capture path" },
        },
        new()
        {
            Date = "2026-10-19",
            Tasks = new()
            {
                new() { Title = "ACME-482890 Queue backpressure metrics", Outcome = Outcome.Done },
                new() { Title = "Design review follow up notes", Outcome = Outcome.Done },
            },
            PRs = new(),
            Reviews = 2, Sessions = 3,
            Logs = new() { "Paired on retry budget config" },
        },
        new()
        {
            Date = "2026-10-20",
            Tasks = new()
            {
                new() { Title = "Dead letter replay tooling", Outcome = Outcome.Done },
                new() { Title = "Capture sampling config", Outcome = Outcome.Reprioritised },
                new() { Title = "Partner onboarding checklist", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "webhooks", Number = 397, Title = "Dead letter replay script", Ticket = "ACME-000000", SelfInitiated = true } },
            Reviews = 2, Sessions = 2,
            Logs = new() { "Wrote settlement migration plan" },
            Note = "Week note: partner callbacks are steady and the sandbox is ready",
        },
        new()
        {
            Date = "2026-10-21",
            Tasks = new()
            {
                new() { Title = "ACME-482896 Partner sandbox fixtures", Outcome = Outcome.Done },
                new() { Title = "Ledger test flake triage", Outcome = Outcome.Done },
                new() { Title = "Settlement retry tuning notes", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "refunds", Number = 399, Title = "ACME-482896 Partner sandbox fixtures", Ticket = "ACME-482896" } },
            Reviews = 3, Sessions = 3,
            Logs = new() { "Fixed sandbox seed data" },
        },
        new()
        {
            Date = "2026-10-22",
            Tasks = new()
            {
                new() { Title = "Webhook replay limits", Outcome = Outcome.Done },
                new() { Title = "Capture path SLO draft", Outcome = Outcome.Done },
                new() { Title = "Refund ledger alert tuning", Outcome = Outcome.Done },
            },
            PRs = new(),
            Reviews = 1, Sessions = 2,
            Logs = new() { "Documented replay limits" },
        },
        new()
        {
            Date = "2026-10-26",
            Tasks = new()
            {
                new() { Title = "ACME-482871 Ledger test clock fix", Outcome = Outcome.Done },
                new() { Title = "Retry budget rollout plan", Outcome = Outcome.Done },
                new() { Title = "Replay tool scope call", Outcome = Outcome.Reprioritised },
                new() { Title = "Capture alerts runbook", Outcome = Outcome.Done },
                new() { Title = "Idempotency ADR final", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "ledger-core", Number = 398, Title = "ACME-482871 Ledger test clock fix", Ticket = "ACME-482871" } },
            Reviews = 3, Sessions = 5,
            Logs = new()
            {
                "Retry budget ownership between capture and platform",
                "Weekly capture triage",
                "Sized the settlement batch work",
            },
            Note = "Week note: the retry budget rollout is on track",
        },
        new()
        {
            Date = "2026-10-27",
            Tasks = new()
            {
                new() { Title = "Webhook replay test matrix", Outcome = Outcome.Blocked },
                new() { Title = "Settlement dashboard cleanup", Outcome = Outcome.Dropped },
                new() { Title = "Capture logs review", Outcome = Outcome.Done },
                new() { Title = "ACME-482889 Capture path timeout tuning", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "webhooks", Number = 405, Title = "Webhook replay prototype", Ticket = "ACME-000000", SelfInitiated = true } },
            Reviews = 3, Sessions = 4,
            Logs = new()
            {
                "Webhook replay scope with partners",
                "Capture queue backlog during on call",
                "Paired with a new engineer on ledger tests",
                "Tightened capture timeouts with the team",
            },
            OnCall = true,
        },
        new()
        {
            Date = "2026-10-28",
            Tasks = new()
            {
                new() { Title = "Retry budget rollout checks", Outcome = Outcome.Done },
                new() { Title = "Refund reconciliation report", Outcome = Outcome.Done },
                new() { Title = "Batch writer throughput test", Outcome = Outcome.Done },
                new() { Title = "Architecture notes for settlement writes", Outcome = Outcome.Done },
                new() { Title = "Queue metrics alert review", Outcome = Outcome.Done },
            },
            PRs = new() { new() { Repo = "capture-api", Number = 409, Title = "ACME-482889 Capture path timeout tuning", Ticket = "ACME-482889" } },
            Reviews = 3, Sessions = 5,
            Logs = new()
            {
                "Challenged the single retry policy proposal",
                "Architecture review for settlement writes",
                "Coached on writing a design doc",
                "Pairing on the webhook matrix",
            },
            OnCall = true,
        },
        new()
        {
            Date = "2026-10-29",
            Tasks = new()
            {
                new() { Title = "ACME-482913 Ship retry budget for capture path", Outcome = Outcome.Done },
                new() { Title = "Webhook replay prototype wrap up", Outcome = Outcome.Done },
                new() { Title = "Fixed flaky ledger test with deterministic clock", Outcome = Outcome.Done },
                new() { Title = "Rate limiter review round follow ups", Outcome = Outcome.Reprioritised },
            },
            PRs = new() { new() { Repo = "capture-api", Number = 412, Title = "ACME-482913 Ship retry budget for capture path", Ticket = "ACME-482913" } },
            Reviews = 3, Sessions = 5,
            Logs = new()
            {
                "Idempotency keys for refunds with finance",
                "Wrote up the retry budget decision",
            },
        },
    };


    /// <summary>
    /// Seeds October 2026 into an empty store. Refuses any store with events beyond its genesis.
    /// Matches macOS Cadence Core.Demo.DemoSeed.seed.
    /// </summary>
    public static void Seed(StoreDb store)
    {
        var events = store.ReadLedger();
        if (events.Count > 1)
            throw new InvalidOperationException("the demo seed needs an empty store; use a new CADENCE_HOME");
        if (events.Count == 1 && events[0].Kind != Cadence.Core.EntryKind.Activity)
            throw new InvalidOperationException("the demo seed needs an empty store; use a new CADENCE_HOME");

        var dayEntries = new Dictionary<string, List<string>>(); // day -> ids of carried tasks

        foreach (var script in Days)
        {
            var day = DateTime.Parse(script.Date);
            var start = 570 + Noise(46); // 09:30 to 10:15
            var seal = 1040 + Noise(71); // 17:20 to 18:30

            var occurredAt = day.AddHours(start / 60).AddMinutes(start % 60);
            AppendEvent(store, day, occurredAt, "day.start", Cadence.Core.EntryKind.Activity,
                new { action = "start_day", day = script.Date });

            // Plan the day
            var ids = new Dictionary<int, string?>();
            for (int i = 0; i < script.Tasks.Count; i++)
            {
                var task = script.Tasks[i];
                occurredAt = day.AddHours((start + 1 + i) / 60).AddMinutes((start + 1 + i) % 60);
                var taskId = Guid.NewGuid().ToString("N")[..12];
                if (task.Outcome != Outcome.Carried)
                    ids[i] = taskId;

                AppendEvent(store, day, occurredAt, "plan.add", Cadence.Core.EntryKind.PlanTask,
                    new
                    {
                        description = task.Title,
                        day = script.Date,
                        action = "plan_add",
                        estimate_min = i % 3 == 0 ? 60 : (int?)null,
                        origin = "self",
                    });
            }

            // Work operations
            var ops = new List<(string Op, string? TaskId, string? Reason, string? Description, string? Ticket, string? SourceLink, int? ReviewIndex)>();
            foreach (var carriedId in dayEntries.GetValueOrDefault(script.Date, new List<string>()))
                ops.Add(("resolve", carriedId, "done", null, null, null, null));

            foreach (var task in script.Tasks)
            {
                // Find the id for this task
                var taskIdx = script.Tasks.IndexOf(task);
                if (ids.TryGetValue(taskIdx, out var id) && id != null)
                {
                    switch (task.Outcome)
                    {
                        case Outcome.Done: ops.Add(("resolve", id, "done", null, null, null, null)); break;
                        case Outcome.Reprioritised: ops.Add(("resolve", id, "slipped", "reprioritised", null, null, null)); break;
                        case Outcome.Blocked: ops.Add(("resolve", id, "slipped", "blocked", null, null, null)); break;
                        case Outcome.Dropped: ops.Add(("resolve", id, "dropped", null, null, null, null)); break;
                        case Outcome.Carried: break;
                    }
                }
            }

            // PRs
            foreach (var pr in script.PRs)
                ops.Add(("merge", null, null, pr.Title, pr.Ticket, $"https://git.example.com/acme/{pr.Repo}/pull/{pr.Number}", null));

            // Reviews
            for (int r = 0; r < script.Reviews; r++)
                ops.Add(("review", null, null, ReviewTitles[r % ReviewTitles.Length], null, null, r));

            // Logs
            foreach (var log in script.Logs)
                ops.Add(("log", null, null, log, null, null, null));

            if (script.Note != null)
                ops.Add(("log", null, null, script.Note, null, null, null));

            // Interleave ops
            var span = Math.Max(seal - 45 - (start + 30), 1);
            var step = Math.Max(span / Math.Max(ops.Count, 1), 1);
            for (int k = 0; k < ops.Count; k++)
            {
                occurredAt = day.AddHours((start + 30 + k * step + Noise(3)) / 60).AddMinutes((start + 30 + k * step + Noise(3)) % 60);
                RunOp(store, day, occurredAt, script.Date, ops[k]);
            }

            // AI sessions and usage
            if (script.Sessions > 0)
            {
                occurredAt = day.AddHours((seal - 15) / 60).AddMinutes((seal - 15) % 60);
                var compact = script.Date.Replace("-", "");
                for (int n = 0; n < script.Sessions; n++)
                {
                    var began = start + 60 + n * 30;
                    var sessionOccurred = day.AddHours(began / 60).AddMinutes(began % 60);
                    AppendEvent(store, day, sessionOccurred, "genai.session", Cadence.Core.EntryKind.GenAI,
                        new
                        {
                            session_id = $"demo-{compact}-{n + 1}",
                            tool = "claude-code",
                            day = script.Date,
                            started_at = sessionOccurred.ToString("o"),
                            ended_at = sessionOccurred.AddMinutes(22).ToString("o"),
                            turns = 3 + n,
                            origin = "agent",
                        });
                }
                AppendEvent(store, day, occurredAt, "genai.usage", Cadence.Core.EntryKind.GenAI,
                    new
                    {
                        day = script.Date,
                        tool = "claude-code",
                        model = "*",
                        source = "transcripts",
                        sessions = script.Sessions,
                        tokens_in = 150_000 + script.Sessions * 7_000,
                        tokens_out = 12_000 + script.Sessions * 900,
                        origin = "collected",
                    });
            }

            // Seal the day
            occurredAt = day.AddHours((seal - 5) / 60).AddMinutes((seal - 5) % 60);
            AppendEvent(store, day, occurredAt, "day.seal", Cadence.Core.EntryKind.Activity,
                new { action = "seal", day = script.Date });

            // Stand-up
            var standupOccurred = day.AddHours(seal / 60).AddMinutes(seal % 60);
            var headHash = store.GetHeadHash();
            var witness = Cadence.Core.Witness.Witness.Generate(headHash);
            AppendEvent(store, day, standupOccurred, "standup", Cadence.Core.EntryKind.Activity,
                new { action = "standup", day = script.Date, witness });

            // Carry over open tasks
            var carriedIds = new List<string>();
            foreach (var task in script.Tasks)
            {
                var taskIdx = script.Tasks.IndexOf(task);
                if (ids.TryGetValue(taskIdx, out var id) && id != null && task.Outcome == Outcome.Carried)
                    carriedIds.Add(id);
            }
            if (carriedIds.Count > 0)
                dayEntries[script.Date] = carriedIds;
        }
    }

    private static void RunOp(StoreDb store, DateTime day, DateTimeOffset occurredAt, string dayStr, (string Op, string? TaskId, string? Reason, string? Description, string? Ticket, string? SourceLink, int? ReviewIndex) op)
    {
        switch (op.Op)
        {
            case "resolve":
                AppendEvent(store, day, occurredAt, "task.resolve", Cadence.Core.EntryKind.PlanTask,
                    new { action = "resolve", task_id = op.TaskId, reason = op.Reason, day = dayStr });
                break;
            case "merge":
                AppendEvent(store, day, occurredAt, "pr.merge", Cadence.Core.EntryKind.PullRequest,
                    new { description = op.Description, ticket = op.Ticket, source_link = op.SourceLink, origin = "collected" });
                break;
            case "review":
                AppendEvent(store, day, occurredAt, "review.given", Cadence.Core.EntryKind.Review,
                    new { description = op.Description, source_link = $"github:review:{dayStr}:{op.ReviewIndex + 1}", origin = "collected" });
                break;
            case "log":
                AppendEvent(store, day, occurredAt, "activity.log", Cadence.Core.EntryKind.Activity,
                    new { description = op.Description, origin = "self" });
                break;
        }
    }

    private static void AppendEvent(StoreDb store, DateTime day, DateTimeOffset occurredAt, string type, Cadence.Core.EntryKind kind, object payload)
    {
        var payloadJson = System.Text.Json.JsonSerializer.Serialize(payload);
        store.AppendEvent(day.ToString("yyyy-MM-dd"), occurredAt,
            new Cadence.Core.Store.Actor { Id = "demo", Type = "agent" }, type, payloadJson, kind: kind);
    }
}
