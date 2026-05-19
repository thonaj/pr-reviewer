namespace PrReviewer.Models;

/// <summary>
/// Represents a single changed file in a pull request.
/// </summary>
public class CodeChange
{
    public string FilePath { get; set; } = string.Empty;
    public string Diff { get; set; } = string.Empty;
    public string OriginalContent { get; set; } = string.Empty;
    public string NewContent { get; set; } = string.Empty;
    public ChangeStatus Status { get; set; }
}

public enum ChangeStatus
{
    Added,
    Modified,
    Deleted,
    Renamed
}
