using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Cadence.Core.Collectors.GitHub;

/// <summary>
/// GitHub collector: runs your `gh` CLI (`gh api graphql`), collecting the viewer's pull request
/// contributions, review contributions and merged pull requests.
/// Matches macOS Cadence Collectors.GitHub.GitHubCollector, GitHubGraphQL, GitHubQueries.
/// </summary>
public sealed class GitHubCollector : ICollector
{
    public string Name => "github";

    public CollectorResult Collect(string day)
    {
        var entries = new List<ProposedEntry>();

        var from = DateTimeOffset.Parse(day + "T00:00:00Z");
        var to = from.AddDays(1);

        try
        {
            var root = GitHubGraphQL.Call(GitHubQueries.Contributions, new[]
            {
                ("from", from.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")),
                ("to", to.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")),
            });

            var viewer = root.GetProperty("data").GetProperty("viewer");
            var login = viewer.TryGetProperty("login", out var loginValue) ? loginValue.GetString() ?? "" : "";
            if (login.Length == 0)
                throw new Exception("gh output has no viewer login");

            var collection = viewer.GetProperty("contributionsCollection");

            foreach (var node in Nodes(collection, "pullRequestContributions"))
            {
                if (!node.TryGetProperty("pullRequest", out var pr))
                    continue;
                var entry = Item(pr, "createdAt", "pr.opened", login);
                if (entry != null) entries.Add(entry);
            }

            foreach (var node in Nodes(collection, "pullRequestReviewContributions"))
            {
                if (!node.TryGetProperty("pullRequestReview", out var review))
                    continue;
                if (!node.TryGetProperty("pullRequest", out var pr))
                    continue;
                // Your own pull requests are skipped, as the Mac does.
                if (pr.TryGetProperty("author", out var author) && author.TryGetProperty("login", out var authorLogin)
                    && string.Equals(authorLogin.GetString(), login, StringComparison.OrdinalIgnoreCase))
                    continue;
                var submitted = review.TryGetProperty("submittedAt", out var sa) ? sa.GetString() : null;
                var entry = Item(pr, "createdAt", "review.given", login, submitted);
                if (entry != null) entries.Add(entry);
            }

            var merged = GitHubGraphQL.Call(GitHubQueries.MergedSearch, new[]
            {
                ("q", $"is:pr author:{login} merged:{from:yyyy-MM-dd}..{to:yyyy-MM-dd}"),
            });
            foreach (var node in Nodes(merged.GetProperty("data").GetProperty("search"), "nodes"))
            {
                var entry = Item(node, "mergedAt", "pr.merged", login);
                if (entry != null) entries.Add(entry);
            }
        }
        catch (Exception ex)
        {
            return new CollectorResult
            {
                Collector = "github",
                Day = day,
                Success = false,
                Error = ex.Message,
            };
        }

        entries.Sort((a, b) => a.OccurredAt.CompareTo(b.OccurredAt));
        return new CollectorResult
        {
            Collector = "github",
            Day = day,
            Entries = entries,
            Success = true,
        };
    }

    private static IEnumerable<JsonElement> Nodes(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var connection))
            yield break;
        if (!connection.TryGetProperty("nodes", out var nodes) || nodes.ValueKind != JsonValueKind.Array)
            yield break;
        foreach (var node in nodes.EnumerateArray())
            yield return node;
    }

    private static ProposedEntry? Item(JsonElement pr, string timeKey, string kind, string login, string? fallbackTime = null)
    {
        var title = pr.TryGetProperty("title", out var t) ? t.GetString() : null;
        if (string.IsNullOrEmpty(title))
            return null;

        var number = pr.TryGetProperty("number", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetInt32() : 0;
        var url = pr.TryGetProperty("url", out var u) ? u.GetString() : null;
        var timeText = pr.TryGetProperty(timeKey, out var tk) && tk.ValueKind == JsonValueKind.String
            ? tk.GetString()
            : fallbackTime;
        var occurredAt = DateTimeOffset.TryParse(timeText, out var parsed) ? parsed : DateTimeOffset.UtcNow;

        return new ProposedEntry
        {
            Origin = Cadence.Core.EntryOrigin.Collected,
            Kind = kind == "review.given" ? Cadence.Core.EntryKind.Review : Cadence.Core.EntryKind.PullRequest,
            Description = $"PR #{number}: {title}",
            SourceLink = url,
            OccurredAt = occurredAt,
            Tags = new List<string> { kind },
        };
    }
}

/// <summary>
/// GitHub GraphQL queries — the two documents the built-in collector sends to `gh api graphql`.
/// Matches macOS Cadence Collectors.GitHub.GitHubQueries.
/// </summary>
public static class GitHubQueries
{
    public const string Contributions = @"
query($from: DateTime!, $to: DateTime!) {
  viewer {
    login
    contributionsCollection(from: $from, to: $to) {
      pullRequestContributions(first: 100) {
        nodes { pullRequest { id number title url isDraft createdAt additions deletions bodyText
                              repository { nameWithOwner } } }
      }
      pullRequestReviewContributions(first: 100) {
        nodes { pullRequestReview { id state submittedAt comments { totalCount } }
                pullRequest { id number title url author { login } repository { nameWithOwner } } }
      }
    }
  }
}";

    public const string MergedSearch = @"
query($q: String!) {
  search(type: ISSUE, first: 100, query: $q) {
    nodes { ... on PullRequest { id number title url mergedAt additions deletions bodyText
                                 repository { nameWithOwner } } }
  }
}";
}

/// <summary>
/// GitHub GraphQL client helper: runs `gh api graphql` through the process runner.
/// Matches macOS Cadence Collectors.GitHub.GitHubGraphQL.
/// Cadence never sees a token: gh holds the login.
/// </summary>
public static class GitHubGraphQL
{
    /// <summary>The gh binary to run. Set CADENCE_GH_PATH for a gh outside PATH.</summary>
    public static string GhPath =>
        Environment.GetEnvironmentVariable("CADENCE_GH_PATH") is { Length: > 0 } path ? path : "gh";

    public static JsonElement Call(string query, IEnumerable<(string Key, string Value)> variables)
    {
        // Build the argument list without a shell: quote each value.
        var built = "api graphql -f " + Quote("query=" + query);
        foreach (var (key, value) in variables)
            built += " -f " + Quote($"{key}={value}");

        var (exitCode, stdout, stderr) = Cadence.Core.Support.ProcessRunner.Run(GhPath, built);
        if (exitCode != 0)
        {
            var detail = (stderr ?? string.Empty).Trim();
            throw new Exception(detail.Length > 0 ? $"gh exited with status {exitCode}: {detail}" : $"gh exited with status {exitCode}");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(stdout);
        }
        catch
        {
            throw new Exception("gh output is not valid JSON");
        }

        var root = document.RootElement;
        if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
        {
            var messages = new List<string>();
            foreach (var error in errors.EnumerateArray())
                if (error.TryGetProperty("message", out var message) && message.GetString() is { Length: > 0 } text)
                    messages.Add(text);
            throw new Exception("GitHub returned errors" + (messages.Count > 0 ? ": " + string.Join("; ", messages) : ""));
        }

        if (!root.TryGetProperty("data", out _))
            throw new Exception("gh output has no data object");

        return root;
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\\\"") + "\"";
}
