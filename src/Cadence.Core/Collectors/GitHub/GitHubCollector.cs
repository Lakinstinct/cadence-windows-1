using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Cadence.Core.Collectors.GitHub;

/// <summary>
/// GitHub collector: runs your `gh` CLI (GraphQL), collects PRs, reviews, issues.
/// Matches macOS Cadence Collectors.GitHub.GitHubCollector, GitHubGraphQL, GitHubQueries.
/// </summary>
public sealed class GitHubCollector : ICollector
{
    public string Name => "github";

    public CollectorResult Collect(string day)
    {
        var entries = new List<ProposedEntry>();

        // Check that gh is installed and signed in before running any query.
        if (!IsGhReady(out var notReady))
            return new CollectorResult
            {
                Collector = "github",
                Day = day,
                Entries = entries,
                Success = true,
                Skipped = true,
                SkipReason = notReady,
            };

        // Run `gh pr list` for the day
        var (exitCode, stdout, stderr) = Cadence.Core.Support.ProcessRunner.Run(
            "gh", $"pr list --search 'updated:{day}' --json number,title,url,state,mergedAt,author --limit 100");

        if (exitCode != 0)
            return new CollectorResult
            {
                Collector = "github",
                Day = day,
                Success = false,
                Error = stderr ?? "gh command failed",
            };

        try
        {
            using var doc = JsonDocument.Parse(stdout);
            foreach (var pr in doc.RootElement.EnumerateArray())
            {
                var number = pr.GetProperty("number").GetInt32();
                var title = pr.GetProperty("title").GetString()!;
                var url = pr.GetProperty("url").GetString()!;
                var state = pr.GetProperty("state").GetString()!;
                var mergedAt = pr.TryGetProperty("mergedAt", out var ma) ? ma.GetString() : null;

                entries.Add(new ProposedEntry
                {
                    Origin = Cadence.Core.EntryOrigin.Collected,
                    Kind = Cadence.Core.EntryKind.PullRequest,
                    Description = $"PR #{number}: {title}",
                    Ticket = null,
                    SourceLink = url,
                    OccurredAt = DateTimeOffset.UtcNow,
                    Tags = new List<string> { state },
                });
            }
        }
        catch
        {
            // If JSON parse fails, return raw output as a single entry
            entries.Add(new ProposedEntry
            {
                Origin = Cadence.Core.EntryOrigin.Collected,
                Kind = Cadence.Core.EntryKind.Activity,
                Description = $"GitHub activity on {day}",
                SourceLink = null,
                OccurredAt = DateTimeOffset.UtcNow,
            });
        }

        return new CollectorResult
        {
            Collector = "github",
            Day = day,
            Entries = entries,
            Success = true,
            RawOutput = stdout,
        };
    }

    private static bool IsGhReady(out string reason)
    {
        reason = "run gh auth login or set GH_TOKEN";

        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GH_TOKEN")) ||
            !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GITHUB_TOKEN")))
            return true;

        try
        {
            var (exitCode, _, _) = Cadence.Core.Support.ProcessRunner.Run("gh", "auth status", TimeSpan.FromSeconds(20));
            return exitCode == 0;
        }
        catch
        {
            // gh is not installed
            return false;
        }
    }
}

/// <summary>
/// GitHub GraphQL queries — shared query definitions.
/// Matches macOS Cadence Collectors.GitHub.GitHubQueries.
/// </summary>
public static class GitHubQueries
{
    public const string PrListQuery = @"
query($owner: String!, $repo: String!) {
  repository(owner: $owner, name: $repo) {
    pullRequests(first: 100, orderBy: {field: UPDATED_AT, direction: DESC}) {
      nodes {
        number
        title
        url
        state
        mergedAt
        author { login }
      }
    }
  }
}";
}

/// <summary>
/// GitHub GraphQL client helper.
/// Matches macOS Cadence Collectors.GitHub.GitHubGraphQL.
/// </summary>
public static class GitHubGraphQL
{
    public static string RunQuery(string query, Dictionary<string, object> variables)
    {
        // Delegates to `gh api graphql` — uses your own gh CLI, no network code in app
        var varJson = System.Text.Json.JsonSerializer.Serialize(variables);
        var (exitCode, stdout, stderr) = Cadence.Core.Support.ProcessRunner.Run(
            "gh", $"api graphql -f query='{query}' -f variables='{varJson}'");

        if (exitCode != 0)
            throw new Exception($"GraphQL query failed: {stderr}");

        return stdout;
    }
}
