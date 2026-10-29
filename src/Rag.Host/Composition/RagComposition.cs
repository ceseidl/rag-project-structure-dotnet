using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Rag.Pipeline;
using Rag.Pipeline.Chunking;
using Rag.Pipeline.Embeddings;
using Rag.Pipeline.Evaluation;
using Rag.Pipeline.Generation;
using Rag.Pipeline.Ingestion;
using Rag.Pipeline.Prompting;
using Rag.Pipeline.Retrieval;
using Rag.Pipeline.VectorStore;

namespace Rag.Host.Composition;

public static class RagComposition
{
    public static IServiceCollection AddRag(
        this IServiceCollection services)
    {
        // One validated options class per stage.
        services.AddStage<IngestionOptions>("Rag:Ingestion");
        services.AddStage<ChunkingOptions>("Rag:Chunking");
        services.AddStage<EmbeddingOptions>("Rag:Embedding");
        services.AddStage<RetrievalOptions>("Rag:Retrieval");
        services.AddStage<PromptOptions>("Rag:Prompt");
        services.AddStage<GenerationOptions>("Rag:Generation");
        services.AddStage<AiOptions>("Ai");
        services.AddStage<VectorStoreOptions>("VectorStore");

        // Swappable by configuration only.
        services.AddSingleton(sp =>
            Providers.Index(sp.Get<VectorStoreOptions>()));
        services.AddEmbeddingGenerator(sp =>
                Providers.Embeddings(sp.Get<AiOptions>()))
            .UseLogging();
        services.AddChatClient(sp =>
                Providers.Chat(sp.Get<AiOptions>()))
            .UseLogging();

        // The pipeline itself never changes.
        services.AddSingleton<IDocumentSource>(sp =>
            new MarkdownFolderSource(Path.Combine(
                AppContext.BaseDirectory,
                sp.Get<IngestionOptions>().Path)));
        services.AddSingleton<IChunker, SectionChunker>();
        services.AddSingleton<Embedder>();
        services.AddSingleton<Retriever>();
        services.AddSingleton<PromptBuilder>();
        services.AddSingleton<AnswerGenerator>();
        services.AddSingleton<IndexingPipeline>();
        services.AddSingleton<QueryPipeline>();
        services.AddSingleton<RetrievalEvaluator>();
        return services;
    }

    private static void AddStage<T>(
        this IServiceCollection services, string section)
        where T : class =>
        services.AddOptions<T>()
            .BindConfiguration(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

    private static T Get<T>(this IServiceProvider sp)
        where T : class =>
        sp.GetRequiredService<IOptions<T>>().Value;
}
