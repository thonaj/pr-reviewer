using PrReviewer.Configuration;
using PrReviewer.Services;

// Parse command line arguments
var options = ParseArguments(args);

if (options == null)
{
    PrintUsage();
    return 1;
}

// Run the review
var orchestrator = new ReviewOrchestrator(options);
var result = await orchestrator.RunReviewAsync();

// Output result as JSON for logging
var resultJson = System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions
{
    WriteIndented = true
});
Console.WriteLine($"\n---RESULT---\n{resultJson}\n---END RESULT---");

return result.ErrorMessage != null ? 1 : 0;

static ReviewOptions? ParseArguments(string[] args)
{
    var options = new ReviewOptions();
    
    for (int i = 0; i < args.Length; i++)
    {
        switch (args[i].ToLowerInvariant())
        {
            case "--provider":
            case "-p":
                if (++i < args.Length) options.LlmProvider = args[i];
                break;
            case "--api-key":
            case "-k":
                if (++i < args.Length) options.ApiKey = args[i];
                break;
            case "--model":
            case "-m":
                if (++i < args.Length) options.Model = args[i];
                break;
            case "--github-token":
            case "-t":
                if (++i < args.Length) options.GitHubToken = args[i];
                break;
            case "--owner":
            case "-o":
                if (++i < args.Length) options.RepoOwner = args[i];
                break;
            case "--repo":
            case "-r":
                if (++i < args.Length) options.RepoName = args[i];
                break;
            case "--pr":
            case "-n":
                if (++i < args.Length && int.TryParse(args[i], out var pr)) options.PullRequestNumber = pr;
                break;
            case "--severity":
            case "-s":
                if (++i < args.Length) options.SeverityThreshold = args[i];
                break;
            case "--max-files":
                if (++i < args.Length && int.TryParse(args[i], out var max)) options.MaxFilesToAnalyze = max;
                break;
            case "--no-architecture":
                options.CheckArchitecture = false;
                break;
            case "--no-security":
                options.CheckSecurity = false;
                break;
            case "--no-inline":
                options.PostInlineComments = false;
                break;
            case "--no-summary":
                options.PostSummaryComment = false;
                break;
            case "--endpoint":
                if (++i < args.Length) options.CustomEndpoint = args[i];
                break;
            case "--help":
            case "-h":
                return null;
        }
    }

    // Validate required arguments
    var missing = new List<string>();
    if (string.IsNullOrEmpty(options.ApiKey)) missing.Add("--api-key");
    if (string.IsNullOrEmpty(options.GitHubToken)) missing.Add("--github-token");
    if (string.IsNullOrEmpty(options.RepoOwner)) missing.Add("--owner");
    if (string.IsNullOrEmpty(options.RepoName)) missing.Add("--repo");
    if (options.PullRequestNumber == 0) missing.Add("--pr");

    if (missing.Count > 0)
    {
        Console.Error.WriteLine($"❌ Missing required arguments: {string.Join(", ", missing)}");
        return null;
    }

    return options;
}

static void PrintUsage()
{
    Console.WriteLine("""
PR Reviewer - AI-powered code review for Clean Architecture and Security
=======================================================================

Usage: PrReviewer [options]

Required:
  --api-key, -k <key>         LLM provider API key
  --github-token, -t <token>  GitHub personal access token
  --owner, -o <owner>         GitHub repository owner (e.g., thonaj)
  --repo, -r <repo>           GitHub repository name (e.g., repo-parser)
  --pr, -n <number>           Pull request number

Optional:
  --provider, -p <provider>   LLM provider (openai, anthropic, google, grok, deepseek)
                                Default: openai
  --model, -m <model>         Model name (provider-specific)
                                Default: gpt-4o (openai), claude-sonnet-4-20250514 (anthropic),
                                         gemini-2.5-pro-exp-03-25 (google), grok-3-beta (grok),
                                         deepseek-chat (deepseek)
  --severity, -s <level>      Minimum severity to report (info, warning, error)
                                Default: warning
  --max-files <number>        Maximum files to analyze (default: 20)
  --endpoint <url>            Custom API endpoint URL
  --no-architecture           Skip Clean Architecture analysis
  --no-security               Skip security analysis
  --no-inline                 Skip posting inline PR comments
  --no-summary                Skip posting summary comment
  --help, -h                  Show this help message

Examples:
  PrReviewer -k $OPENAI_API_KEY -t $GITHUB_TOKEN -o thonaj -r repo-parser -n 42
  PrReviewer -p anthropic -k $ANTHROPIC_API_KEY -t $GITHUB_TOKEN -o thonaj -r ai-search -n 7
  PrReviewer -p grok -k $GROK_API_KEY -t $GITHUB_TOKEN -o thonaj -r repo-parser -n 12 --no-security
""");
}
