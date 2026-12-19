using System;
using System.CommandLine;
using System.Text.Json;
using Cadence.Core;
using Cadence.Core.Collectors;
using Cadence.Core.Collectors.GitHub;
using Cadence.Core.Collectors.Transcripts;
using Cadence.Core.Store;
using StoreDb = Cadence.Core.Store.Store;
using Cadence.MCP;

namespace Cadence.Cli;

public static class Phase2Commands
{
    public static void Add(Command root)
    {
        // --- summary ---
        var summaryCmd = new Command("summary", "Show summary of ledger entries");
        var summaryDay = new Option<string?>("--day", "Day YYYY-MM-DD (default: today)");
        var summaryJson = new Option<bool>("--json", "JSON output");
        summaryCmd.AddOption(summaryDay);
        summaryCmd.AddOption(summaryJson);
        summaryCmd.SetHandler((string? day, bool json) =>
        {
            var d = day ?? Cadence.Core.Time.LocalDate.Today();
            var store = new StoreDb(System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db"));
            var events = store.ReadLedger(d);

            if (json)
            {
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    day = d,
                    entry_count = events.Count,
                    origins = new
                    {
                        observed = events.Count(e => e.Origin == EntryOrigin.Observed),
                        collected = events.Count(e => e.Origin == EntryOrigin.Collected),
                        agent = events.Count(e => e.Origin == EntryOrigin.Agent),
                        self = events.Count(e => e.Origin == EntryOrigin.Self),
                    },
                    kinds = new
                    {
                        activity = events.Count(e => e.Kind == EntryKind.Activity),
                        plan_task = events.Count(e => e.Kind == EntryKind.PlanTask),
                        pull_request = events.Count(e => e.Kind == EntryKind.PullRequest),
                        review = events.Count(e => e.Kind == EntryKind.Review),
                        meeting = events.Count(e => e.Kind == EntryKind.Meeting),
                        initiative = events.Count(e => e.Kind == EntryKind.Initiative),
                        incident = events.Count(e => e.Kind == EntryKind.Incident),
                        genai = events.Count(e => e.Kind == EntryKind.GenAI),
                        leave = events.Count(e => e.Kind == EntryKind.Leave),
                    },
                    head_hash = store.GetHeadHash(),
                }));
            }
            else
            {
                Console.WriteLine($"Summary for {d}: {events.Count} events");
                Console.WriteLine($"  Observed: {events.Count(e => e.Origin == EntryOrigin.Observed)}");
                Console.WriteLine($"  Collected: {events.Count(e => e.Origin == EntryOrigin.Collected)}");
                Console.WriteLine($"  Agent: {events.Count(e => e.Origin == EntryOrigin.Agent)}");
                Console.WriteLine($"  Self: {events.Count(e => e.Origin == EntryOrigin.Self)}");
                Console.WriteLine($"  Head hash: {store.GetHeadHash()}");
            }
        }, summaryDay, summaryJson);
        root.AddCommand(summaryCmd);

        // --- collect run ---
        var collectCmd = new Command("collect", "Run collectors");
        var runCmd = new Command("run", "Run due collectors for a day");
        var runDay = new Option<string?>("--day", "Day YYYY-MM-DD (default: today)");
        var runCollector = new Option<string?>("--collector", "Run only this collector (github, transcripts)");
        var runJson = new Option<bool>("--json", "JSON output");
        runCmd.AddOption(runDay);
        runCmd.AddOption(runCollector);
        runCmd.AddOption(runJson);
        runCmd.SetHandler((string? day, string? collector, bool json) =>
        {
            var d = day ?? Cadence.Core.Time.LocalDate.Today();
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            var store = new StoreDb(dbPath);

            var collectors = new List<ICollector>
            {
                new GitHubCollector(),
                new TranscriptsCollector(),
            };

            var runner = new CollectorRunner(store, collectors);
            List<CollectorResult> results;

            if (!string.IsNullOrEmpty(collector))
                results = new List<CollectorResult> { runner.RunCollector(collector, d) };
            else
                results = runner.RunDue(d);

            if (json)
            {
                Console.WriteLine(JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
            }
            else
            {
                foreach (var r in results)
                {
                    if (r.Error == "not_authenticated")
                        Console.WriteLine($"[{r.Collector}] skipped, not set up - {r.Error}");
                    else if (!r.Success)
                        Console.WriteLine($"[{r.Collector}] FAIL - {r.Entries.Count} entries ({r.Error})");
                    else
                        Console.WriteLine($"[{r.Collector}] ran, {r.Entries.Count} entries");
                }
            }
        }, runDay, runCollector, runJson);
        collectCmd.AddCommand(runCmd);
        root.AddCommand(collectCmd);

        // --- mcp ---
        var mcpCmd = new Command("mcp", "Run MCP server over stdio (no listener)");
        mcpCmd.SetHandler(() =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            var dir = System.IO.Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            using var server = new CadenceMcpServer(dbPath);
            server.Run();
        });
        root.AddCommand(mcpCmd);

        // --- config ---
        var configCmd = new Command("config", "View and edit Cadence configuration");
        var configShow = new Command("show", "Show current configuration");
        configShow.SetHandler(() =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            using var store = new StoreDb(dbPath);
            Console.WriteLine(JsonSerializer.Serialize(store.Config, new JsonSerializerOptions { WriteIndented = true }));
        });
        configCmd.AddCommand(configShow);

        var configCheck = new Command("check", "Check config file permissions");
        configCheck.SetHandler(() =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            var dir = System.IO.Path.GetDirectoryName(dbPath);
            var configPath = System.IO.Path.Combine(dir ?? string.Empty, "config.json");
            var check = Cadence.Core.Config.ConfigStore.Check(configPath);
            Console.WriteLine($"exists={check.Exists} owned={check.OwnedByUser} safe={check.Safe}");
            if (check.Problem is not null)
                Console.WriteLine($"problem: {check.Problem}");
        });
        configCmd.AddCommand(configCheck);

        root.AddCommand(configCmd);

        // --- demo seed ---
        var demoCmd = new Command("demo", "Demo data commands");
        var demoSeedCmd = new Command("seed", "Seed October 2026 ACME demo data into an empty store");
        demoSeedCmd.SetHandler(() =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            using var store = new StoreDb(dbPath);
            try
            {
                Cadence.Core.Demo.DemoSeed.Seed(store);
                Console.WriteLine("Demo data seeded: October 2026 ACME data loaded into " + dbPath);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Demo seed failed: {ex.Message}");
                Environment.ExitCode = 1;
            }
        });
        demoCmd.AddCommand(demoSeedCmd);
        root.AddCommand(demoCmd);

        // --- backup run ---
        var backupCmd = new Command("backup", "Backup commands");
        var backupRunCmd = new Command("run", "Run today's backup (copy snapshot)");
        backupRunCmd.SetHandler(() =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            var dir = System.IO.Path.GetDirectoryName(dbPath);
            var backupDir = System.IO.Path.Combine(dir ?? string.Empty, "backups");
            var backups = new Cadence.Core.Backup.Backups(dbPath, backupDir, TimeZoneInfo.Local.Id);
            try
            {
                var result = backups.RunIfDue();
                if (result.Created)
                    Console.WriteLine($"Backup created: {result.File?.Path} ({result.Events} events, head {result.Head})");
                else
                    Console.WriteLine($"Backup already exists: {result.File?.Path}");
                if (result.Pruned.Count > 0)
                    Console.WriteLine($"Pruned {result.Pruned.Count} old backup(s)");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Backup failed: " + ex.ToString());
                Environment.ExitCode = 1;
            }
        });
        backupCmd.AddCommand(backupRunCmd);

        // --- backup list ---
        var backupListCmd = new Command("list", "List backup files with verification status");
        var backupListVerify = new Option<bool>("--verify", "Verify each backup's integrity") { IsRequired = false };
        backupListCmd.AddOption(backupListVerify);
        backupListCmd.SetHandler((bool verify) =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            var dir = System.IO.Path.GetDirectoryName(dbPath);
            var backupDir = System.IO.Path.Combine(dir ?? string.Empty, "backups");
            var backups = new Cadence.Core.Backup.Backups(dbPath, backupDir, TimeZoneInfo.Local.Id);
            try
            {
                var files = backups.List(verify);
                if (files.Count == 0)
                {
                    Console.WriteLine("No backups found.");
                    return;
                }
                Console.WriteLine($"Day       Path                                  Bytes   Status");
                Console.WriteLine($"--------  ------------------------------------  ------  ------");
                foreach (var f in files)
                {
                    var status = f.Check?.Ok == true ? "OK" : (f.Check?.Ok == false ? "FAIL" : "unchecked");
                    var bytes = f.Bytes.ToString("N0");
                    Console.WriteLine($"{f.Day,-10} {f.Path,-36} {bytes,8}  {status}");
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Backup list failed: " + ex.ToString());
                Environment.ExitCode = 1;
            }
        }, backupListVerify);
        backupCmd.AddCommand(backupListCmd);

        // --- backup verify ---
        var backupVerifyCmd = new Command("verify", "Verify a specific backup file's integrity");
        var backupVerifyFile = new Argument<string>("file", "Path to the backup .db file");
        backupVerifyCmd.AddArgument(backupVerifyFile);
        backupVerifyCmd.SetHandler((string file) =>
        {
            var dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Cadence", "cadence.db");
            var dir = System.IO.Path.GetDirectoryName(dbPath);
            var backupDir = System.IO.Path.Combine(dir ?? string.Empty, "backups");
            var backups = new Cadence.Core.Backup.Backups(dbPath, backupDir, TimeZoneInfo.Local.Id);
            try
            {
                var target = System.IO.Path.GetFullPath(file);
                var entry = backups.List().FirstOrDefault(f => System.IO.Path.GetFullPath(f.Path) == target);
                if (entry == null)
                {
                    Console.Error.WriteLine($"Backup not found: {file}");
                    Environment.ExitCode = 1;
                    return;
                }
                var check = backups.Verify(entry);
                if (check.Ok)
                    Console.WriteLine($"VERIFIED: {entry.Path} ({check.Events} events, head {check.Head})");
                else
                {
                    Console.Error.WriteLine($"INVALID: {entry.Path}");
                    foreach (var p in check.Problems)
                        Console.Error.WriteLine($"  - {p}");
                    Environment.ExitCode = 1;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Backup verify failed: " + ex.ToString());
                Environment.ExitCode = 1;
            }
        }, backupVerifyFile);
        backupCmd.AddCommand(backupVerifyCmd);

        root.AddCommand(backupCmd);
    }
}
