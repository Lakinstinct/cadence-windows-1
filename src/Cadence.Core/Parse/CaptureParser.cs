using System.Text.Json;

namespace Cadence.Core.Parse;

/// <summary>
/// Capture parser: turns free-text into structured entry candidates.
/// Matches macOS Cadence capture parser behavior.
/// </summary>
public sealed class CaptureParser
{
    public sealed class Candidate
    {
        public string Raw { get; set; } = string.Empty;
        public string? Ticket { get; set; }
        public string? Time { get; set; }
        public string? Duration { get; set; }
        public List<string> Tags { get; set; } = new();
        public string Description { get; set; } = string.Empty;
    }

    public Candidate Parse(string input)
    {
        var candidate = new Candidate { Raw = input };
        var text = input.Trim();

        // Extract ticket pattern like ACME-123456
        var ticketMatch = System.Text.RegularExpressions.Regex.Match(text, @"\b([A-Z]+-\d{6})\b");
        if (ticketMatch.Success)
        {
            candidate.Ticket = ticketMatch.Groups[1].Value;
            text = text.Replace(ticketMatch.Value, "").Trim();
        }

        // Extract time like @14:30 or 14:30
        var timeMatch = System.Text.RegularExpressions.Regex.Match(text, @"@?(\d{1,2}:\d{2})");
        if (timeMatch.Success)
        {
            candidate.Time = timeMatch.Groups[1].Value;
            text = text.Replace(timeMatch.Value, "").Trim();
        }

        // Extract duration like @1h or 30m
        var durationMatch = System.Text.RegularExpressions.Regex.Match(text, @"@?(\d+[hm])");
        if (durationMatch.Success)
        {
            candidate.Duration = durationMatch.Groups[1].Value;
            text = text.Replace(durationMatch.Value, "").Trim();
        }

        // Extract tags like #tag
        var tagMatches = System.Text.RegularExpressions.Regex.Matches(text, @"#(\w+)");
        foreach (System.Text.RegularExpressions.Match m in tagMatches)
        {
            candidate.Tags.Add(m.Groups[1].Value);
            text = text.Replace(m.Value, "").Trim();
        }

        candidate.Description = text.Trim();
        return candidate;
    }
}
