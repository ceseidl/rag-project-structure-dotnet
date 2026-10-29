using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rag.Pipeline.Embeddings;

namespace Rag.Tests.Configuration;

public class ConfigurationTests
{
    [Fact]
    public void Invalid_setting_fails_at_startup()
    {
        using var sp = TestPipeline.Build(new()
        {
            ["Rag:Retrieval:TopK"] = "0"
        });

        var error = Assert.Throws<OptionsValidationException>(
            sp.GetRequiredService<IStartupValidator>().Validate);
        Assert.Contains("TopK", error.Message);
    }

    [Fact]
    public void Azure_without_a_key_fails_at_startup()
    {
        using var sp = TestPipeline.Build(new()
        {
            ["Ai:Provider"] = "AzureOpenAI",
            ["Ai:Endpoint"] = "https://example.invalid/v1/",
            ["Ai:ChatModel"] = "chat",
            ["Ai:EmbeddingModel"] = "embed"
        });

        var error = Assert.Throws<OptionsValidationException>(
            sp.GetRequiredService<IStartupValidator>().Validate);
        Assert.Contains("Ai:ApiKey", error.Message);
    }

    [Fact]
    public void Ollama_is_a_configuration_change()
    {
        // Builds the real clients; nothing is called, so no
        // Ollama is needed to run this test.
        using var sp = TestPipeline.Build(new()
        {
            ["Ai:Provider"] = "Ollama",
            ["Ai:Endpoint"] = "http://localhost:11434/v1",
            ["Ai:ChatModel"] = "qwen2.5:3b",
            ["Ai:EmbeddingModel"] = "nomic-embed-text"
        });

        var chat = sp.GetRequiredService<IChatClient>()
            .GetService<ChatClientMetadata>();
        Assert.Equal("qwen2.5:3b", chat?.DefaultModelId);
        Assert.Equal("nomic-embed-text",
            sp.GetRequiredService<Embedder>().ModelId);
    }
}
