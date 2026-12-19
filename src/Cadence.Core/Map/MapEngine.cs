using System;
using System.IO;
using System.Text.Json;

namespace Cadence.Core.Map;

/// <summary>
/// Map engine: map/1 decimal scaling for usage data.
/// Matches macOS Cadence Map.MapEngine, MapFile, MapPath, CSVReader.
/// </summary>
public static class MapEngine
{
    /// <summary>
    /// Apply map/1 scaling: multiply decimal by 10 for integer storage.
    /// </summary>
    public static long Map1(decimal value) => (long)Math.Round(value * 10m);

    /// <summary>
    /// Read a CSV map file (used for GenAI usage import).
    /// Matches macOS Cadence Map.CSVReader.
    /// </summary>
    public static List<Dictionary<string, string>> ReadCsv(string path)
    {
        var rows = new List<Dictionary<string, string>>();
        if (!File.Exists(path))
            return rows;

        var lines = File.ReadAllLines(path);
        if (lines.Length == 0)
            return rows;

        var headers = lines[0].Split(',');
        for (int i = 1; i < lines.Length; i++)
        {
            var values = lines[i].Split(',');
            var row = new Dictionary<string, string>();
            for (int j = 0; j < headers.Length && j < values.Length; j++)
                row[headers[j].Trim()] = values[j].Trim();
            rows.Add(row);
        }
        return rows;
    }
}

/// <summary>
/// Map file path resolution.
/// Matches macOS Cadence Map.MapPath.
/// </summary>
public static class MapPath
{
    public static string GenAiUsageImport(string fileName) =>
        System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadence", "imports", fileName);
}

/// <summary>
/// Map file model.
/// Matches macOS Cadence Map.MapFile.
/// </summary>
public sealed class MapFile
{
    public string Path { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty; // csv, jsonl, ndjson
    public int Priority { get; set; }
}
