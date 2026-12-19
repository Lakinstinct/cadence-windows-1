using System.Text.Json;

namespace Cadence.MCP;

/// <summary>
/// MCP server entry point — stdio only, no listener.
/// Matches macOS Cadence MCP: `cadence mcp` runs over stdio.
/// </summary>
public static class CadenceMcp
{
    public static int Main(string[] args)
    {
        var dbPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence", "cadence.db");

        // Ensure directory exists
        var dir = System.IO.Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
            System.IO.Directory.CreateDirectory(dir);

        using var server = new CadenceMcpServer(dbPath);
        server.Run();
        return 0;
    }
}
