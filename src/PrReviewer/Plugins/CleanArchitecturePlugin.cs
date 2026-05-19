using System.ComponentModel;
using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using PrReviewer.Models;

namespace PrReviewer.Plugins;

/// <summary>
/// Semantic Kernel plugin that analyzes C# code for Clean Architecture violations.
/// </summary>
public class CleanArchitecturePlugin
{
    private readonly string _systemPrompt;

    public CleanArchitecturePlugin()
    {
        var promptsPath = Path.Combine(
            AppContext.BaseDirectory, "Prompts", "clean-architecture-review.txt");
        
        if (File.Exists(promptsPath))
        {
            _systemPrompt = File.ReadAllText(promptsPath);
        }
        else
        {
            // Fallback: try to find it relative to the project root
            var altPath = Path.Combine(
                Directory.GetCurrentDirectory(), "Prompts", "clean-architecture-review.txt");
            _systemPrompt = File.Exists(altPath) 
                ? File.ReadAllText(altPath) 
                : GetDefaultPrompt();
        }
    }

    [KernelFunction("analyze_architecture")]
    [Description("Analyzes C# code changes for Clean Architecture principle violations")]
    [return: Description("JSON object containing findings and summary")]
    public async Task<string> AnalyzeArchitectureAsync(
        [Description("The file path being analyzed")] string filePath,
        [Description("The git diff of the changed file")] string diff,
        [Description("The full content of the changed file")] string fileContent,
        Kernel kernel)
    {
        var chatCompletion = kernel.GetRequiredService<IChatCompletionService>();
        
        var chatHistory = new ChatHistory(_systemPrompt);
        
        chatHistory.AddUserMessage($"""
            Analyze the following C# file for Clean Architecture violations.

            File: {filePath}

            Diff (changes):
            ```diff
            {diff}
            ```

            Full file content:
            ```csharp
            {fileContent}
            ```

            Return your analysis as a JSON object with 'findings' array, 'summary' string, and 'score' integer.
            """);

        var result = await chatCompletion.GetChatMessageContentAsync(chatHistory);
        
        // Extract JSON from the response (it might be wrapped in markdown code blocks)
        var json = ExtractJson(result.Content);
        
        return json;
    }

    /// <summary>
    /// Parses the AI response into a list of findings and a score.
    /// </summary>
    public (List<Finding> Findings, int Score, string Summary) ParseResponse(string jsonResponse, string filePath)
    {
        try
        {
            var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            var findings = new List<Finding>();
            var score = 100;
            var summary = string.Empty;

            if (root.TryGetProperty("score", out var scoreElement))
            {
                score = scoreElement.GetInt32();
            }

            if (root.TryGetProperty("summary", out var summaryElement))
            {
                summary = summaryElement.GetString() ?? string.Empty;
            }

            if (root.TryGetProperty("findings", out var findingsElement))
            {
                foreach (var findingElement in findingsElement.EnumerateArray())
                {
                    var finding = new Finding
                    {
                        FilePath = filePath,
                        Category = "architecture",
                        LineStart = findingElement.TryGetProperty("lineStart", out var ls) ? ls.GetInt32() : 0,
                        LineEnd = findingElement.TryGetProperty("lineEnd", out var le) ? le.GetInt32() : 0,
                        Rule = findingElement.TryGetProperty("rule", out var r) ? r.GetString() ?? "" : "",
                        Title = findingElement.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "",
                        Description = findingElement.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "",
                        Suggestion = findingElement.TryGetProperty("suggestion", out var s) ? s.GetString() ?? "" : "",
                        CodeSnippet = findingElement.TryGetProperty("codeSnippet", out var cs) ? cs.GetString() : null,
                        Severity = findingElement.TryGetProperty("severity", out var sev) 
                            ? sev.GetString()?.ToLowerInvariant() switch
                            {
                                "error" => Severity.Error,
                                "warning" => Severity.Warning,
                                "info" => Severity.Info,
                                _ => Severity.Warning
                            }
                            : Severity.Warning
                    };
                    findings.Add(finding);
                }
            }

            return (findings, score, summary);
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"Failed to parse architecture review response: {ex.Message}");
            Console.Error.WriteLine($"Raw response: {jsonResponse}");
            return ([], 50, $"Failed to parse analysis results: {ex.Message}");
        }
    }

    private static string ExtractJson(string? content)
    {
        if (string.IsNullOrEmpty(content)) return "{}";

        // Try to find JSON between ```json and ``` markers
        var startMarker = "```json";
        var start = content.IndexOf(startMarker, StringComparison.OrdinalIgnoreCase);
        if (start >= 0)
        {
            start += startMarker.Length;
            var end = content.IndexOf("```", start, StringComparison.OrdinalIgnoreCase);
            if (end > start)
            {
                return content[start..end].Trim();
            }
        }

        // Try to find JSON between ``` and ``` markers
        start = content.IndexOf("```", StringComparison.OrdinalIgnoreCase);
        if (start >= 0)
        {
            start += 3;
            var end = content.IndexOf("```", start, StringComparison.OrdinalIgnoreCase);
            if (end > start)
            {
                return content[start..end].Trim();
            }
        }

        // Try to find JSON object directly
        start = content.IndexOf('{');
        if (start >= 0)
        {
            var end = content.LastIndexOf('}');
            if (end > start)
            {
                return content[start..(end + 1)];
            }
        }

        return content;
    }

    private static string GetDefaultPrompt()
    {
        return """
You are an expert Clean Architecture reviewer for C# code. Analyze the provided code diff and identify violations of Clean Architecture principles including: layer dependency violations, entity encapsulation issues, interface segregation problems, DI compliance, infrastructure leakage, naming conventions, method complexity, async patterns, namespace alignment, and record usage for DTOs.

Return a JSON object with 'findings' array, 'summary' string, and 'score' integer (0-100).
""";
    }
}
