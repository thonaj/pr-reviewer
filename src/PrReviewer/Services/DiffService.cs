using System.Text.RegularExpressions;
using PrReviewer.Models;

namespace PrReviewer.Services;

/// <summary>
/// Service for parsing git diff output and extracting changed C# files.
/// </summary>
public class DiffService
{
    /// <summary>
    /// Parses the output of `git diff` and extracts changed C# files.
    /// </summary>
    public List<CodeChange> ParseGitDiff(string diffOutput, string repoPath)
    {
        var changes = new List<CodeChange>();
        
        // Split diff into per-file sections
        var fileSections = SplitDiffByFile(diffOutput);
        
        foreach (var section in fileSections)
        {
            var change = ParseFileSection(section, repoPath);
            if (change != null)
            {
                changes.Add(change);
            }
        }
        
        return changes;
    }

    /// <summary>
    /// Gets the diff between the current branch and the base branch using git CLI.
    /// </summary>
    public (string DiffOutput, List<CodeChange> Changes) GetDiffFromGit(string repoPath, string baseBranch = "origin/main")
    {
        // Get the diff
        var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "git",
                Arguments = $"diff {baseBranch}...HEAD -- '*.cs'",
                WorkingDirectory = repoPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        
        process.Start();
        var diffOutput = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        // Also get the list of changed files
        var nameProcess = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "git",
                Arguments = $"diff {baseBranch}...HEAD --name-only -- '*.cs'",
                WorkingDirectory = repoPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        
        nameProcess.Start();
        var nameOutput = nameProcess.StandardOutput.ReadToEnd();
        nameProcess.WaitForExit();

        var changes = ParseGitDiff(diffOutput, repoPath);
        
        return (diffOutput, changes);
    }

    /// <summary>
    /// Gets the diff for a specific pull request using GitHub CLI.
    /// </summary>
    public (string DiffOutput, List<CodeChange> Changes) GetDiffForPullRequest(string repoPath, int prNumber)
    {
        // Use gh CLI to get the PR diff
        var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "gh",
                Arguments = $"pr diff {prNumber} -- '*.cs'",
                WorkingDirectory = repoPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        
        process.Start();
        var diffOutput = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        var changes = ParseGitDiff(diffOutput, repoPath);
        
        return (diffOutput, changes);
    }

    private List<string> SplitDiffByFile(string diffOutput)
    {
        var sections = new List<string>();
        var pattern = @"(?=^diff --git)";
        var parts = Regex.Split(diffOutput, pattern, RegexOptions.Multiline);
        
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (!string.IsNullOrEmpty(trimmed) && trimmed.Contains(".cs"))
            {
                sections.Add(trimmed);
            }
        }
        
        return sections;
    }

    private CodeChange? ParseFileSection(string section, string repoPath)
    {
        var change = new CodeChange();
        
        // Extract file path from diff --git a/... b/...
        var fileMatch = Regex.Match(section, @"^diff --git a/(.+?) b/(.+?)$", RegexOptions.Multiline);
        if (!fileMatch.Success)
            return null;

        var newFilePath = fileMatch.Groups[2].Value;
        change.FilePath = newFilePath;
        
        // Determine change status
        if (section.Contains("new file mode"))
            change.Status = ChangeStatus.Added;
        else if (section.Contains("deleted file mode"))
            change.Status = ChangeStatus.Deleted;
        else
            change.Status = ChangeStatus.Modified;

        // Extract the diff content (everything after @@ ... @@)
        var diffContent = Regex.Match(section, @"^@@.*$$$(.*)", RegexOptions.Singleline);
        if (diffContent.Success)
        {
            change.Diff = diffContent.Groups[1].Value.Trim();
        }
        else
        {
            change.Diff = section;
        }

        // Try to read the actual file content for full context
        var fullPath = Path.Combine(repoPath, newFilePath);
        if (File.Exists(fullPath))
        {
            try
            {
                change.NewContent = File.ReadAllText(fullPath);
            }
            catch
            {
                // File might not exist (deleted or permission issue)
            }
        }

        return change;
    }
}
