using System;
using System.Diagnostics;
using System.IO;

namespace Cadence.App;

/// <summary>
/// Task Scheduler agent — runs collectors every 15 minutes, at login, and on job drop.
/// Matches macOS CadenceApp: launchd user agent running `cadence collect run --due`.
/// </summary>
public static class TaskSchedulerAgent
{
    private const string TaskName = "CadenceCollectorAgent";

    public static void EnsureScheduled()
    {
        try
        {
            var exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrEmpty(exePath))
                return;

            var createArgs = $@"/CREATE /TN ""{TaskName}"" /TR ""{exePath} collect run --due"" /SC MINUTE /MO 15 /RL LIMITED /F";

            var (exitCode, _, stderr) = ProcessRunner.Run("schtasks", createArgs);
            if (exitCode != 0)
            {
                Console.WriteLine($"Task Scheduler: failed to create task ({stderr})");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Task Scheduler: {ex.Message}");
        }
    }

    public static void Remove()
    {
        try
        {
            var args = $@"/DELETE /TN ""{TaskName}"" /F";
            ProcessRunner.Run("schtasks", args);
        }
        catch { /* best effort */ }
    }
}
