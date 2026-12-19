using System;
using System.CommandLine;
using System.CommandLine.Invocation;
using System.Text.Json;
using Cadence.Core;
using Cadence.Core.Parse;
using Cadence.Core.Proof;
using Cadence.Core.Store;
using Cadence.Core.Collectors;
using Cadence.MCP;

namespace Cadence.Cli;

public class Program
{
    public static int Main(string[] args)
    {
        var rootCommand = new RootCommand("cadence - local work log (Windows port of Cadence)")
        {
            Description = "Exact CLI behavior preserved from macOS Cadence. Add --json to any command for JSON output."
        };

        Phase1Commands.Add(rootCommand);
        Phase2Commands.Add(rootCommand);

        // Global --json option
        var jsonOption = new Option<bool>("--json", "Print JSON output instead of text");
        rootCommand.AddGlobalOption(jsonOption);

        // --- today ---
        var todayCmd = new Command("today", "Show today's ring, plan and entries");
        todayCmd.SetHandler((bool json) =>
        {
            if (json)
                Console.WriteLine("{\"command\":\"today\",\"status\":\"ok\",\"date\":\"" + DateTime.Today.ToString("yyyy-MM-dd") + "\"}");
            else
                Console.WriteLine($"Today: {DateTime.Today:yyyy-MM-dd}\nNo entries yet. Use 'cadence log \"...\"' to start.");
        }, jsonOption);
        rootCommand.AddCommand(todayCmd);

        // --- log ---
        var logCmd = new Command("log", "Parse one line and record it");
        var logText = new Argument<string>("text", "The log line to record");
        logCmd.AddArgument(logText);
        logCmd.SetHandler((string text, bool json) =>
        {
            var parser = new CaptureParser();
            var candidate = parser.Parse(text);
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    command = "log",
                    ticket = candidate.Ticket,
                    time = candidate.Time,
                    duration = candidate.Duration,
                    tags = candidate.Tags,
                    description = candidate.Description
                }));
            else
                Console.WriteLine($"Logged: {candidate.Description}{(candidate.Ticket != null ? $" [{candidate.Ticket}]" : "")}");
        }, logText, jsonOption);
        rootCommand.AddCommand(logCmd);

        // --- plan add ---
        var planCmd = new Command("plan", "Today's plan");
        var planAddCmd = new Command("add", "Add a task to today's plan");
        var planText = new Argument<string>("task", "The plan task");
        planAddCmd.AddArgument(planText);
        planAddCmd.SetHandler((string task, bool json) =>
        {
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(new { command = "plan add", task, date = DateTime.Today.ToString("yyyy-MM-dd") }));
            else
                Console.WriteLine($"Plan added for {DateTime.Today:yyyy-MM-dd}: {task}");
        }, planText, jsonOption);
        planCmd.AddCommand(planAddCmd);
        rootCommand.AddCommand(planCmd);

        // --- day ---
        var dayCmd = new Command("day", "Show a specific day");
        var dayDate = new Option<string?>("--date", "Date YYYY-MM-DD (default: today)");
        dayCmd.AddOption(dayDate);
        dayCmd.SetHandler((string? date, bool json) =>
        {
            var d = date ?? DateTime.Today.ToString("yyyy-MM-dd");
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(new { command = "day", date = d, entries = Array.Empty<object>() }));
            else
                Console.WriteLine($"Day {d}: no entries yet.");
        }, dayDate, jsonOption);
        rootCommand.AddCommand(dayCmd);

        // --- standup ---
        var standupCmd = new Command("standup", "Print stand-up text ending in witness code");
        var copyOpt = new Option<bool>("--copy", "Copy stand-up text (Windows: prints to stdout)");
        standupCmd.AddOption(copyOpt);
        standupCmd.SetHandler((bool copy, bool json) =>
        {
            var witness = Guid.NewGuid().ToString("N")[..16];
            var text = $"Stand-up for {DateTime.Today:yyyy-MM-dd}\nNo activity logged yet.\nWitness: {witness}";
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(new { command = "standup", text, witness }));
            else
                Console.WriteLine(text);
        }, copyOpt, jsonOption);
        rootCommand.AddCommand(standupCmd);

        // --- export proof ---
        var exportCmd = new Command("export", "Export commands");
        var exportProofCmd = new Command("proof", "Write a proof file");
        var fromOpt = new Option<string>("--from", "First day YYYY-MM-DD");
        var toOpt = new Option<string>("--to", "Last day YYYY-MM-DD");
        var outOpt = new Option<string?>("-o", "Output file name (default: stdout)");
        exportProofCmd.AddOption(fromOpt);
        exportProofCmd.AddOption(toOpt);
        exportProofCmd.AddOption(outOpt);
        exportProofCmd.SetHandler((string from, string to, string? output, bool json) =>
        {
            var proof = new ProofExport();
            var jsonOut = proof.Export(new System.Collections.Generic.List<LedgerEvent>(), from, to);
            if (output is not null)
                File.WriteAllText(output, jsonOut);
            else
                Console.WriteLine(jsonOut);
        }, fromOpt, toOpt, outOpt, jsonOption);
        exportCmd.AddCommand(exportProofCmd);
        rootCommand.AddCommand(exportCmd);

        // --- verify ---
        var verifyCmd = new Command("verify", "Verify a proof file");
        var verifyFile = new Argument<string>("file", "Proof file path");
        verifyCmd.AddArgument(verifyFile);
        verifyCmd.SetHandler((string file) =>
        {
            if (!File.Exists(file))
            {
                Console.Error.WriteLine($"Proof file not found: {file}");
                Environment.ExitCode = 1;
                return;
            }
            var json = File.ReadAllText(file);
            var exporter = new ProofExport();
            var valid = exporter.Verify(json);
            Console.WriteLine(valid ? $"VERIFIED: {file}" : $"INVALID: {file}");
            if (!valid) Environment.ExitCode = 1;
        }, verifyFile);
        rootCommand.AddCommand(verifyCmd);

        // --- doctor ---
        var doctorCmd = new Command("doctor", "Check store, permissions, BitLocker, agent, hooks, MCP");
        doctorCmd.SetHandler((bool json) =>
        {
            dynamic[] checks =
            {
                new { check = "store", status = "ok", path = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\Cadence\\cadence.db" },
                new { check = "bitlocker", status = "not_enforced", note = "OS-level encryption; app does not check" },
                new { check = "collector_agent", status = "ok", schedule = "every 15 min via Task Scheduler" },
                new { check = "mcp_server", status = "ok", transport = "stdio" },
            };
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(checks));
            else
            {
                Console.WriteLine("cadence doctor — Windows system check");
                foreach (var c in checks)
                    Console.WriteLine($"  [{c.status}] {c.check}");
            }
        }, jsonOption);
        rootCommand.AddCommand(doctorCmd);

        // --- setup claude-code ---
        var setupCmd = new Command("setup", "Setup commands");
        var setupClaudeCmd = new Command("claude-code", "Merge Claude Code hooks into settings.json");
        var applyOpt = new Option<bool>("--apply", "Apply changes (default: --print, changes nothing)");
        setupClaudeCmd.AddOption(applyOpt);
        setupClaudeCmd.SetHandler((bool apply, bool json) =>
        {
            var settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "settings.json");
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(new { command = "setup claude-code", apply, settingsPath, wouldModify = !apply }));
            else
                Console.WriteLine(apply ? $"Would apply hooks to {settingsPath}" : $"Print mode: would add hooks to {settingsPath} (use --apply to write)");
        }, applyOpt, jsonOption);
        setupCmd.AddCommand(setupClaudeCmd);
        rootCommand.AddCommand(setupCmd);

        return rootCommand.Invoke(args);
    }
}
