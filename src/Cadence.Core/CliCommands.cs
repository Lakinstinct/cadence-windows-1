using System.Text;

namespace Cadence.Core;

/// <summary>
/// CLI command definitions. Exact names preserved from macOS Cadence.
/// Each command supports --json where the original did.
/// </summary>
public static class CliCommands
{
    public const string Today = "today";
    public const string Log = "log";
    public const string PlanAdd = "plan add";
    public const string Day = "day";
    public const string Standup = "standup";
    public const string ExportProof = "export proof";
    public const string Verify = "verify";
    public const string CollectRun = "collect run";
    public const string Doctor = "doctor";
    public const string SetupClaudeCode = "setup claude-code";

    public static string HelpText => new StringBuilder()
        .AppendLine("cadence - local work log (Windows port of Cadence)")
        .AppendLine()
        .AppendLine("Commands:")
        .AppendLine($"  {Today}                          Show today's ring, plan and entries")
        .AppendLine($"  {Log} \"<text>\"                   Parse one line and record it")
        .AppendLine($"  {PlanAdd} \"<task>\"               Add a task to today's plan")
        .AppendLine($"  {Day} [YYYY-MM-DD]               Show a specific day")
        .AppendLine($"  {Standup} [--copy]               Print stand-up text with witness code")
        .AppendLine($"  {ExportProof} --from X --to Y    Write a proof file")
        .AppendLine($"  {Verify} <file>                  Verify a proof file")
        .AppendLine($"  {CollectRun}                     Run due collectors")
        .AppendLine($"  {Doctor}                         Check store, permissions, FileVault, agent, hooks, MCP")
        .AppendLine($"  {SetupClaudeCode} [--apply]      Merge Claude Code hooks")
        .AppendLine()
        .AppendLine("Add --json to any command for JSON output.")
        .ToString();
}
