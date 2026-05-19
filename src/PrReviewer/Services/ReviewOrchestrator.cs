using Microsoft.SemanticKernel;
using PrReviewer.Configuration;
using PrReviewer.Models;
using PrReviewer.Plugins;

namespace PrReviewer.Services;

/// <summary>
/// Orchestrates the full PR review process: fetches diffs, runs AI analysis, and posts results.
/// </summary>
public class ReviewOrchestrator
{
    private readonly ReviewOptions _options;
    private readonly DiffService _diffService;
    private readonly GitHubCommentService _commentService;

    public ReviewOrchestrator(ReviewOptions options)
    {
        _options = options;
        _diffService = new DiffService();
        _commentService = new GitHubCommentService(
            options.GitHubToken,
            options.RepoOwner,
            options.RepoName,
            options.PullRequestNumber);
    }

    /// <summary>
    /// Runs the complete PR review process.
    /// </summary>
    public async Task<ReviewResult> RunReviewAsync()
    {
        var result = new ReviewResult();
        
        try
        {
            Console.WriteLine($"🔍 Starting PR review for {_options.RepoOwner}/{_options.RepoName} #{_options.PullRequestNumber}");
            Console.WriteLine($"🤖 Using LLM provider: {_options.LlmProvider}");
            Console.WriteLine($"📋 Architecture check: {_options.CheckArchitecture}");
            Console.WriteLine($"🔒 Security check: {_options.CheckSecurity}");
            Console.WriteLine();

            // Step 1: Get the diff
            Console.WriteLine("📥 Fetching PR diff...");
            var repoPath = Directory.GetCurrentDirectory();
            var (diffOutput, changes) = _diffService.GetDiffForPullRequest(repoPath, _options.PullRequestNumber);
            
            Console.WriteLine($"   Found {changes.Count} changed C# file(s)");
            
            if (changes.Count == 0)
            {
                result.Summary = "No C# files were changed in this PR. Nothing to review.";
                result.OverallScore = 100;
                return result;
            }

            // Limit files to analyze
            var filesToAnalyze = changes
                .Where(c => c.Status != ChangeStatus.Deleted)
                .Take(_options.MaxFilesToAnalyze)
                .ToList();

            if (filesToAnalyze.Count < changes.Count)
            {
                Console.WriteLine($"   ⚠️ Limiting to {_options.MaxFilesToAnalyze} files for analysis");
            }

            // Step 2: Create Semantic Kernel
            Console.WriteLine("🧠 Initializing Semantic Kernel...");
            var kernel = LlmFactory.CreateKernel(_options);
            
            // Step 3: Register plugins using KernelPluginFactory
            var archPlugin = new CleanArchitecturePlugin();
            var securityPlugin = new SecurityPlugin();
            
            kernel.Plugins.Add(KernelPluginFactory.CreateFromObject(archPlugin, "CleanArchitecturePlugin"));
            kernel.Plugins.Add(KernelPluginFactory.CreateFromObject(securityPlugin, "SecurityPlugin"));

            // Step 4: Analyze each file
            var allFindings = new List<Finding>();
            var totalScore = 0;
            var fileCount = 0;

            foreach (var change in filesToAnalyze)
            {
                fileCount++;
                Console.WriteLine($"\n📄 Analyzing [{fileCount}/{filesToAnalyze.Count}]: {change.FilePath}");

                try
                {
                    // Architecture analysis
                    if (_options.CheckArchitecture)
                    {
                        Console.Write("   🏗️  Architecture check... ");
                        var archJson = await kernel.InvokeAsync<string>(
                            "CleanArchitecturePlugin", "analyze_architecture",
                            new()
                            {
                                { "filePath", change.FilePath },
                                { "diff", change.Diff },
                                { "fileContent", change.NewContent }
                            });
                        
                        var (archFindings, archScore, _) = archPlugin.ParseResponse(archJson ?? "{}", change.FilePath);
                        allFindings.AddRange(archFindings);
                        totalScore += archScore;
                        Console.WriteLine($"score: {archScore}/100, issues: {archFindings.Count}");
                    }

                    // Security analysis
                    if (_options.CheckSecurity)
                    {
                        Console.Write("   🔒 Security check... ");
                        var secJson = await kernel.InvokeAsync<string>(
                            "SecurityPlugin", "analyze_security",
                            new()
                            {
                                { "filePath", change.FilePath },
                                { "diff", change.Diff },
                                { "fileContent", change.NewContent }
                            });
                        
                        var (secFindings, secScore, _) = securityPlugin.ParseResponse(secJson ?? "{}", change.FilePath);
                        allFindings.AddRange(secFindings);
                        totalScore += secScore;
                        Console.WriteLine($"score: {secScore}/100, issues: {secFindings.Count}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"   ❌ Error analyzing {change.FilePath}: {ex.Message}");
                }
            }

            // Step 5: Build final result
            var checksCount = (_options.CheckArchitecture ? 1 : 0) + (_options.CheckSecurity ? 1 : 0);
            result.OverallScore = fileCount > 0 ? totalScore / (fileCount * checksCount) : 100;
            result.TotalFilesAnalyzed = fileCount;
            result.TotalFindings = allFindings.Count;
            result.ArchitectureIssues = allFindings.Count(f => f.Category == "architecture");
            result.SecurityIssues = allFindings.Count(f => f.Category == "security");
            result.Errors = allFindings.Count(f => f.Severity == Severity.Error);
            result.Warnings = allFindings.Count(f => f.Severity == Severity.Warning);
            result.Infos = allFindings.Count(f => f.Severity == Severity.Info);
            result.Findings = allFindings;

            // Filter by severity threshold
            var threshold = _options.SeverityThreshold.ToLowerInvariant() switch
            {
                "error" => Severity.Error,
                "warning" => Severity.Warning,
                "info" => Severity.Info,
                _ => Severity.Warning
            };
            
            var filteredFindings = allFindings
                .Where(f => f.Severity >= threshold)
                .ToList();

            // Generate summary
            result.Summary = GenerateSummary(result);

            Console.WriteLine($"\n📊 Review Complete!");
            Console.WriteLine($"   Score: {result.OverallScore}/100");
            Console.WriteLine($"   Findings: {result.TotalFindings} ({result.Errors} errors, {result.Warnings} warnings, {result.Infos} info)");

            // Step 6: Post comments
            if (_options.PostInlineComments && filteredFindings.Count > 0)
            {
                Console.WriteLine("\n💬 Posting inline comments...");
                await _commentService.PostInlineCommentsAsync(filteredFindings);
            }

            if (_options.PostSummaryComment)
            {
                Console.WriteLine("📝 Posting summary comment...");
                await _commentService.PostSummaryCommentAsync(result);
            }

            Console.WriteLine("\n✅ PR review completed successfully!");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"\n❌ Review failed: {ex.Message}");
            Console.Error.WriteLine(ex.StackTrace);
            result.ErrorMessage = ex.Message;
            result.Summary = $"Review failed with error: {ex.Message}";
            result.OverallScore = 0;
        }

        return result;
    }

    private static string GenerateSummary(ReviewResult result)
    {
        var parts = new List<string>();

        if (result.OverallScore >= 90)
            parts.Add("This PR demonstrates excellent adherence to Clean Architecture and security best practices. Great work!");
        else if (result.OverallScore >= 70)
            parts.Add("This PR is generally well-structured but has some areas for improvement.");
        else
            parts.Add("This PR has several issues that should be addressed before merging.");

        if (result.ArchitectureIssues > 0)
            parts.Add($"There are {result.ArchitectureIssues} architecture-related finding(s) to review.");
        
        if (result.SecurityIssues > 0)
            parts.Add($"There are {result.SecurityIssues} security-related finding(s) that should be reviewed carefully.");

        if (result.Errors > 0)
            parts.Add($"{result.Errors} error(s) were found that should be fixed before merging.");

        return string.Join(" ", parts);
    }
}
