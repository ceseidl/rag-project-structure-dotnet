using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Rag.Adapters.OpenAI;

/// <summary>Builds the two M.E.AI abstractions on top of an
/// OpenAI-compatible endpoint. Nothing else depends on it.
/// </summary>
public static class OpenAiCompatible
{
    public static OpenAIClient Client(
        Uri endpoint, string? apiKey) =>
        new(new ApiKeyCredential(apiKey ?? "not-needed"),
            new OpenAIClientOptions { Endpoint = endpoint });

    public static IChatClient Chat(
        OpenAIClient client, string model) =>
        client.GetChatClient(model).AsIChatClient();

    public static IEmbeddingGenerator<string, Embedding<float>>
        Embeddings(OpenAIClient client, string model) =>
        client.GetEmbeddingClient(model).AsIEmbeddingGenerator();
}
