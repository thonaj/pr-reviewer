using Microsoft.SemanticKernel;
using PrReviewer.Configuration;

namespace PrReviewer.Services;

/// <summary>
/// Factory for creating Semantic Kernel chat completion services based on the LLM provider.
/// Supports: OpenAI, Anthropic, Google Gemini, Grok (xAI), DeepSeek.
/// </summary>
public static class LlmFactory
{
    /// <summary>
    /// Creates a Semantic Kernel instance configured with the specified LLM provider.
    /// </summary>
    public static Kernel CreateKernel(ReviewOptions options)
    {
        var builder = Kernel.CreateBuilder();

        var provider = options.LlmProvider.ToLowerInvariant();
        var model = options.GetModelName();
        var apiKey = options.ApiKey;
        var endpoint = options.GetCustomEndpoint();

        switch (provider)
        {
            case "openai":
                builder.AddOpenAIChatCompletion(model, apiKey);
                break;

            case "anthropic":
                // Anthropic uses OpenAI-compatible endpoint
                builder.AddOpenAIChatCompletion(
                    modelId: model,
                    apiKey: apiKey,
                    endpoint: new Uri("https://api.anthropic.com/v1"));
                break;

            case "google":
                // Google Gemini via OpenAI-compatible endpoint
                builder.AddOpenAIChatCompletion(
                    modelId: model,
                    apiKey: apiKey,
                    endpoint: new Uri("https://generativelanguage.googleapis.com/v1beta/openai/"));
                break;

            case "grok":
            case "deepseek":
                // OpenAI-compatible providers with custom endpoints
                if (endpoint != null)
                {
                    builder.AddOpenAIChatCompletion(
                        modelId: model,
                        apiKey: apiKey,
                        endpoint: new Uri(endpoint));
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Custom endpoint is required for provider '{provider}'. " +
                        $"Expected endpoint like: {options.GetCustomEndpoint()}");
                }
                break;

            default:
                throw new ArgumentException(
                    $"Unsupported LLM provider: '{provider}'. " +
                    "Supported providers: openai, anthropic, google, grok, deepseek");
        }

        return builder.Build();
    }
}
