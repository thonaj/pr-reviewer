using Octokit;
using PrReviewer.Models;

namespace PrReviewer.Services;

/// <summary>
/// Service for posting review comments to GitHub pull requests.
/// </summary>
public class GitHubCommentService
{
    private readonly GitHubClient _client;
    private readonly string _owner;
    private readonly string _repo;
    private readonly int _prNumber;

    public GitHubCommentService(string token, string owner, string repo, int prNumber)
    {
        _client = new GitHubClient(new ProductHeaderValue("pr-reviewer"))
        {
            Credentials = new Credentials(token)
        };
        _owner = owner;
        _repo = repo;
        _prNumber = prNumber;
    }

    /// <summary>
    /// Posts inline comments on specific lines of the PR.
    /// </summary>
    public async Task PostInlineCommentsAsync(List<Finding> findings)
    {
        if (findings.Count == 0) return;

        try
        {
            // Get the latest commit of the PR
            var pr = await _client.PullRequest.Get(_owner, _repo, _prNumber);
            var latestCommit = pr.Head.Sha;

            var comments = findings
                .Where(f => f.LineStart > 0)
                .Select(finding => new DraftPullRequestReviewComment(
                    FormatInlineComment(finding),
                    finding.FilePath,
                    finding.LineStart
                ))
                .ToList();

            if (comments.Count == 0) return;

            var review = new PullRequestReviewCreate
            {
                CommitId = latestCommit,
                Body = "## 🤖 AI Code Review Results\n\nAutomated review of Clean Architecture and Security issues.",
                Event = PullRequestReviewEvent.Comment,
                Comments = comments
            };

            await _client.PullRequest.Review.Create(_owner, _repo, _prNumber, review);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to post inline comments: {ex.Message}");
        }
    }

    /// <summary>
    /// Posts a summary comment on the PR with the overall review results.
    /// </summary>
    public async Task PostSummaryCommentAsync(ReviewResult result)
    {
        try
        {
            var summary = FormatSummaryComment(result);
            await _client.Issue.Comment.Create(_owner, _repo, _prNumber, summary);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to post summary comment: {ex.Message}");
        }
    }

    private static string FormatInlineComment(Finding finding)
    {
        var severityEmoji = finding.Severity switch
        {
            Severity.Error => "🔴",
            Severity.Warning => "🟡",
            Severity.Info => "🔵",
            _ => "⚪"
        };

        return $"""
**{severityEmoji} [{finding.Severity}] {finding.Rule}**  
**{finding.Title}**  

{finding.Description}

**💡 Suggestion:**  
{finding.Suggestion}
""";
    }

    private static string FormatSummaryComment(ReviewResult result)
    {
        var scoreColor = result.OverallScore switch
        {
            >= 90 => "🟢",
            >= 70 => "🟡",
            _ => "🔴"
        };

        var archSection = result.ArchitectureIssues > 0
            ? string.Join("\n", result.Findings
                .Where(f => f.Category == "architecture")
                .GroupBy(f => f.Rule)
                .Select(g => $"  - **{g.Key}**: {g.Count()} issue(s)"))
            : "  ✅ No architecture issues found.";

        var secSection = result.SecurityIssues > 0
            ? string.Join("\n", result.Findings
                .Where(f => f.Category == "security")
                .GroupBy(f => f.Rule)
                .Select(g => $"  - **{g.Key}**: {g.Count()} issue(s)"))
            : "  ✅ No security issues found.";

        var findingsBySeverity = result.Findings
            .GroupBy(f => f.Severity)
            .ToDictionary(g => g.Key, g => g.Count());

        var errorCount = findingsBySeverity.GetValueOrDefault(Severity.Error, 0);
        var warningCount = findingsBySeverity.GetValueOrDefault(Severity.Warning, 0);
        var infoCount = findingsBySeverity.GetValueOrDefault(Severity.Info, 0);

        return $"""
# 🤖 PR Review Complete

## Overall Score: {scoreColor} **{result.OverallScore}/100**

### 📊 Summary
- **Files Analyzed**: {result.TotalFilesAnalyzed}
- **Total Findings**: {result.TotalFindings}
- 🔴 Errors: {errorCount} | 🟡 Warnings: {warningCount} | 🔵 Info: {infoCount}

---

### 🏗️ Clean Architecture Issues ({result.ArchitectureIssues})
{archSection}

### 🔒 Security Issues ({result.SecurityIssues})
{secSection}

---

### 📝 Review Summary
{result.Summary}

---
*Powered by [PR Reviewer](https://github.com/thonaj/pr-reviewer) using Semantic Kernel & AI*
""";
    }
}
