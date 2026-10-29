using Microsoft.Data.Sqlite;
using Microsoft.Extensions.AI;
using Rag.Adapters.OpenAI;
using Rag.Adapters.Offline;
using Rag.Adapters.Sqlite;
using Rag.Pipeline.VectorStore;

namespace Rag.Host.Composition;

/// <summary>The only place that knows every adapter:
/// configuration in, adapter out.</summary>
public static class Providers
{
    public static IChatClient Chat(AiOptions o) =>
        o.Provider switch
        {
            "Offline" => new ExtractiveChatClient(),
            _ => OpenAiCompatible.Chat(Client(o), o.ChatModel)
        };

    public static IEmbeddingGenerator<string, Embedding<float>>
        Embeddings(AiOptions o) =>
        o.Provider switch
        {
            "Offline" => new HashingEmbeddingGenerator(
                o.Dimensions),
            _ => OpenAiCompatible.Embeddings(
                Client(o), o.EmbeddingModel)
        };

    public static IChunkIndex Index(VectorStoreOptions o) =>
        o.Provider switch
        {
            "Sqlite" => new SqliteChunkIndex(
                new SqliteConnectionStringBuilder
                { DataSource = o.Path }.ToString()),
            _ => new InMemoryChunkIndex()
        };

    private static global::OpenAI.OpenAIClient Client(
        AiOptions o) =>
        OpenAiCompatible.Client(o.Endpoint!, o.ApiKey);
}
