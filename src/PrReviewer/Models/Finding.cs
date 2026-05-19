namespace PrReviewer.Models;

/// <summary>
/// Represents a single issue found during code review.
/// </summary>
public class Finding
{
    public string FilePath { get; set; } = string.Empty;
    public int LineStart { get; set; }
    public int LineEnd { get; set; }
    public string Rule { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // "architecture" or "security"
    public Severity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Suggestion { get; set; } = string.Empty;
    public string? CodeSnippet { get; set; }
}

public enum Severity
{
    Info,
    Warning,
    Error
}
