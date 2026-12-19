using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Cadence.Core.Collectors.GitHub;

/// <summary>
/// GitHub collector: runs your `gh` CLI (GraphQL), collects your commits, pull requests and issues for the day.
/// Matches macOS Cadence Collectors.GitHub.GitHubCollector, GitHubGraphQL, GitHubQueries.
/// </summary>
public sealed class GitHubCollector : ICollector
{
    public string Name => "github";

    public CollectorResult Collect(string day)
    {
        // Check that gh is authenticated before shelling out
        var (authExitCode, _, authErr) = Cadence.Core.Support.ProcessRunner.Run("gh", "auth status");
        if (authExitCode != 0)
        {
            Console.WriteLine("GitHub collector not set up: run gh auth login or set GH_TOKEN");
            return new CollectorResult
            {
                Collector = "github",
                Day = day,
                Entries = new List<ProposedEntry>(),
                Success = true,
                Error = "not_authenticated",
            };
        }

        var entries = new List<ProposedEntry>();
        var dayStart = DateTimeOffset.Parse(day + "T00:00:00Z");
        var dayEnd = dayStart.AddDays(1);

        // Your own contributions for the day: commits per repository, pull requests, issues.
        string login;
        string contributionsJson;
        try
        {
            contributionsJson = GitHubGraphQL.RunQuery(GitHubQueries.ContributionsQuery, new Dictionary<string, string>
            {
                ["from"] = dayStart.ToString("o"),
                ["to"] = dayEnd.ToString("o"),
            });

            using var doc = JsonDocument.Parse(contributionsJson);
            var viewer = doc.RootElement.GetProperty("data").GetProperty("viewer");
            login = viewer.GetProperty("login").GetString() ?? "";
            var collection = viewer.GetProperty("contributionsCollection");

            foreach (var repoContribution in collection.GetProperty("commitContributionsByRepository").EnumerateArray())
            {
                var name = repoContribution.GetProperty("repository").GetProperty("nameWithOwner").GetString()!;
                var total = repoContribution.GetProperty("contributions").GetProperty("totalCount").GetInt32();
                if (total <= 0)
                    continue;

                entries.Add(new ProposedEntry
                {
                    Origin = Cadence.Core.EntryOrigin.Collected,
                    Kind = Cadence.Core.EntryKind.Activity,
                    Description = $"{total} commit{(total == 1 ? "" : "s")} to {name}",
                    SourceLink = $"https://github.com/{name}",
                    OccurredAt = dayStart,
                    Tags = new List<string> { "commit" },
                });
            }

            foreach (var node in collection.GetProperty("pullRequestContributions").GetProperty("nodes").EnumerateArray())
            {
                var pr = node.GetProperty("pullRequest");
                var number = pr.GetProperty("number").GetInt32();
                var title = pr.GetProperty("title").GetString()!;
                var url = pr.GetProperty("url").GetString()!;
                var state = pr.GetProperty("state").GetString() ?? "OPEN";
                var merged = pr.TryGetProperty("mergedAt", out var mergedAt) && mergedAt.ValueKind != JsonValueKind.Null;
                var repo = pr.TryGetProperty("repository", out var r) ? r.GetProperty("nameWithOwner").GetString() : null;

                entries.Add(new ProposedEntry
                {
                    Origin = Cadence.Core.EntryOrigin.Collected,
                    Kind = Cadence.Core.EntryKind.PullRequest,
                    Description = $"PR #{number}: {title}" + (repo != null ? $" ({repo})" : ""),
                    SourceLink = url,
                    OccurredAt = dayStart,
                    Tags = new List<string> { merged ? "merged" : state.ToLowerInvariant() },
                });
            }

            foreach (var node in collection.GetProperty("issueContributions").GetProperty("nodes").EnumerateArray())
            {
                var issue = node.GetProperty("issue");
                var number = issue.GetProperty("number").GetInt32();
                var title = issue.GetProperty("title").GetString()!;
                var url = issue.GetProperty("url").GetString()!;
                var state = issue.GetProperty("state").GetString() ?? "OPEN";

                entries.Add(new ProposedEntry
                {
                    Origin = Cadence.Core.EntryOrigin.Collected,
                    Kind = Cadence.Core.EntryKind.Activity,
                    Description = $"Issue #{number}: {title}",
                    SourceLink = url,
                    OccurredAt = dayStart,
                    Tags = new List<string> { "issue", state.ToLowerInvariant() },
                });
            }
        }
        catch (Exception ex)
        {
            return new CollectorResult
            {
                Collector = "github",
                Day = day,
                Entries = entries,
                Success = false,
                Error = $"contributions query failed: {ex.Message}",
            };
        }

        // Pull requests you merged that day, including ones opened before it.
        try
        {
            var mergedJson = GitHubGraphQL.RunQuery(GitHubQueries.MergedPrSearchQuery, new Dictionary<string, string>
            {
                ["q"] = $"author:{login} is:pr merged:{day}",
            });

            using var doc = JsonDocument.Parse(mergedJson);
            var nodes = doc.RootElement.GetProperty("data").GetProperty("search").GetProperty("nodes");
            foreach (var pr in nodes.EnumerateArray())
            {
                var number = pr.GetProperty("number").GetInt32();
                var title = pr.GetProperty("title").GetString()!;
                var url = pr.GetProperty("url").GetString()!;
                var repo = pr.TryGetProperty("repository", out var r) ? r.GetProperty("nameWithOwner").GetString() : null;

                entries.Add(new ProposedEntry
                {
                    Origin = Cadence.Core.EntryOrigin.Collected,
                    Kind = Cadence.Core.EntryKind.PullRequest,
                    Description = $"Merged PR #{number}: {title}" + (repo != null ? $" ({repo})" : ""),
                    SourceLink = url,
                    OccurredAt = dayStart,
                    Tags = new List<string> { "merged" },
                });
            }
        }
        catch (Exception ex)
        {
            return new CollectorResult
            {
                Collector = "github",
                Day = day,
                Entries = entries,
                Success = false,
                Error = $"merged search failed: {ex.Message}",
            };
        }

        return new CollectorResult
        {
            Collector = "github",
            Day = day,
            Entries = entries,
            Success = true,
            RawOutput = contributionsJson,
        };
    }
}

/// <summary>
/// GitHub GraphQL queries — shared query definitions.
/// Matches macOS Cadence Collectors.GitHub.GitHubQueries.
/// </summary>
public static class GitHubQueries
{
    public const string ContributionsQuery = @"
query($from: DateTime!, $to: DateTime!) {
  viewer {
    login
    contributionsCollection(from: $from, to: $to) {
      commitContributionsByRepository(maxRepositories: 100) {
        repository { nameWithOwner }
        contributions(first: 1) { totalCount }
      }
      pullRequestContributions(first: 100) {
        nodes { pullRequest { number title url state mergedAt repository { nameWithOwner } } }
      }
      issueContributions(first: 100) {
        nodes { issue { number title url state repository { nameWithOwner } } }
      }
    }
  }
}";

    public const string MergedPrSearchQuery = @"
query($q: String!) {
  search(query: $q, type: ISSUE, first: 100) {
    nodes {
      ... on PullRequest { number title url repository { nameWithOwner } }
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
    public static string RunQuery(string query, Dictionary<string, string> variables)
    {
        // Delegates to `gh api graphql` — uses your own gh CLI, no network code in app
        var argv = new List<string> { "api", "graphql", "-f", $"query={query}" };
        foreach (var pair in variables)
            argv.Add($"-f={pair.Key}={pair.Value}");

        var (exitCode, stdout, stderr) = Cadence.Core.Support.ProcessRunner.Run(
            "gh", string.Join(" ", argv.Select(Quote)));

        if (exitCode != 0)
            throw new Exception($"GraphQL query failed: {stderr}");

        return stdout;
    }

    private static string Quote(string value) =>
        value.Contains(' ') || value.Contains('"') || value.Contains('\n')
            ? "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""
            : value;
}
