namespace PrReviewer.Models;

/// <summary>
/// Represents the complete result of a PR review.
/// </summary>
public class ReviewResult
{
    public double OverallScore { get; set; }
    public int TotalFilesAnalyzed { get; set; }
    public int TotalFindings { get; set; }
    public int ArchitectureIssues { get; set; }
    public int SecurityIssues { get; set; }
    public int Errors { get; set; }
    public int Warnings { get; set; }
    public int Infos { get; set; }
    public List<Finding> Findings { get; set; } = [];
    public string Summary { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}
