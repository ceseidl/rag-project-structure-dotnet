using Microsoft.Extensions.Logging;
using Rag.Pipeline.Chunking;
using Rag.Pipeline.Embeddings;
using Rag.Pipeline.Ingestion;
using Rag.Pipeline.VectorStore;

namespace Rag.Pipeline;

/// <summary>Offline side: read, chunk, embed, store.
/// </summary>
public sealed class IndexingPipeline(
    IDocumentSource source,
    IChunker chunker,
    Embedder embedder,
    IChunkIndex index,
    ILogger<IndexingPipeline> logger)
{
    public async Task<int> RunAsync(
        CancellationToken ct = default)
    {
        var chunks = new List<Chunk>();
        var documents = 0;
        await foreach (var doc in source.ReadAllAsync(ct))
        {
            documents++;
            chunks.AddRange(chunker.Split(doc));
        }

        var vectors = await embedder.EmbedAsync(
            chunks.ConvertAll(c => c.Text), ct);
        await index.ResetAsync(embedder.ModelId, ct);
        await index.UpsertAsync(
            chunks.Zip(vectors, (c, v) => new IndexedChunk(c, v))
                .ToList(), ct);

        logger.LogInformation(
            "Indexed {Chunks} chunks from {Docs} docs " +
            "with {Model}",
            chunks.Count, documents, embedder.ModelId);
        return chunks.Count;
    }
}
