namespace PrReviewer.Configuration;

/// <summary>
/// Configuration options for the PR review process.
/// </summary>
public class ReviewOptions
{
    /// <summary>
    /// The LLM provider to use. Supported: openai, anthropic, google, grok, deepseek.
    /// </summary>
    public string LlmProvider { get; set; } = "openai";

    /// <summary>
    /// The API key for the selected LLM provider.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// The model name to use (provider-specific).
    /// </summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// Whether to check for Clean Architecture violations.
    /// </summary>
    public bool CheckArchitecture { get; set; } = true;

    /// <summary>
    /// Whether to check for security vulnerabilities.
    /// </summary>
    public bool CheckSecurity { get; set; } = true;

    /// <summary>
    /// Minimum severity level to report. One of: info, warning, error.
    /// </summary>
    public string SeverityThreshold { get; set; } = "warning";

    /// <summary>
    /// GitHub token for API access.
    /// </summary>
    public string GitHubToken { get; set; } = string.Empty;

    /// <summary>
    /// GitHub repository owner (e.g., "thonaj").
    /// </summary>
    public string RepoOwner { get; set; } = string.Empty;

    /// <summary>
    /// GitHub repository name (e.g., "repo-parser").
    /// </summary>
    public string RepoName { get; set; } = string.Empty;

    /// <summary>
    /// Pull request number.
    /// </summary>
    public int PullRequestNumber { get; set; }

    /// <summary>
    /// Custom endpoint URL (for OpenAI-compatible providers like Grok, DeepSeek).
    /// </summary>
    public string? CustomEndpoint { get; set; }

    /// <summary>
    /// Maximum number of files to analyze in a single run.
    /// </summary>
    public int MaxFilesToAnalyze { get; set; } = 20;

    /// <summary>
    /// Whether to post inline comments on the PR.
    /// </summary>
    public bool PostInlineComments { get; set; } = true;

    /// <summary>
    /// Whether to post a summary comment on the PR.
    /// </summary>
    public bool PostSummaryComment { get; set; } = true;

    /// <summary>
    /// Gets the model name based on the provider.
    /// </summary>
    public string GetModelName()
    {
        if (!string.IsNullOrEmpty(Model))
            return Model;

        return LlmProvider.ToLowerInvariant() switch
        {
            "openai" => "gpt-4o",
            "anthropic" => "claude-sonnet-4-20250514",
            "google" => "gemini-2.5-pro-exp-03-25",
            "grok" => "grok-3-beta",
            "deepseek" => "deepseek-chat",
            _ => "gpt-4o"
        };
    }

    /// <summary>
    /// Gets the custom endpoint URL for OpenAI-compatible providers.
    /// </summary>
    public string? GetCustomEndpoint()
    {
        if (!string.IsNullOrEmpty(CustomEndpoint))
            return CustomEndpoint;

        return LlmProvider.ToLowerInvariant() switch
        {
            "grok" => "https://api.x.ai/v1",
            "deepseek" => "https://api.deepseek.com/v1",
            _ => null
        };
    }
}
