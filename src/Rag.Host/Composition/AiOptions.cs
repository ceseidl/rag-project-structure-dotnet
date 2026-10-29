using System.ComponentModel.DataAnnotations;

namespace Rag.Host.Composition;

public sealed class AiOptions : IValidatableObject
{
    [AllowedValues("Offline", "Ollama", "AzureOpenAI")]
    public string Provider { get; set; } = "Offline";

    public Uri? Endpoint { get; set; }

    /// <summary>Never in appsettings.json: user-secrets in
    /// development, environment variable Ai__ApiKey or a
    /// vault in production.</summary>
    public string? ApiKey { get; set; }

    public string ChatModel { get; set; } = "";

    public string EmbeddingModel { get; set; } = "";

    /// <summary>Vector size of the offline fake.</summary>
    [Range(16, 4096)]
    public int Dimensions { get; set; } = 512;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext context)
    {
        if (Provider == "Offline") yield break;
        if (Endpoint is null)
            yield return new("Ai:Endpoint is required.");
        if (ChatModel == "" || EmbeddingModel == "")
            yield return new("Ai:ChatModel and " +
                "Ai:EmbeddingModel are required.");
        if (Provider == "AzureOpenAI" &&
            string.IsNullOrWhiteSpace(ApiKey))
            yield return new("Ai:ApiKey is required: " +
                "dotnet user-secrets or Ai__ApiKey.");
    }
}
