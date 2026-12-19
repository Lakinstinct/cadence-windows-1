using System;

namespace Cadence.Core.Support;

/// <summary>
/// Process runner for collectors — runs gh, curl, etc.
/// Matches macOS Cadence Support.ProcessRunner.
/// </summary>
public static class ProcessRunner
{
    public static (int ExitCode, string StdOut, string StdErr) Run(string fileName, string arguments, TimeSpan? timeout = null)
    {
        using var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };

        process.Start();
        bool exited;
        if (timeout.HasValue)
            exited = process.WaitForExit((int)timeout.Value.TotalMilliseconds);
        else
            exited = process.WaitForExit();

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();

        return (process.ExitCode, stdout, stderr);
    }
}
