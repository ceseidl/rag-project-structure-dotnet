using Rag.Pipeline.Chunking;

namespace Rag.Pipeline.VectorStore;

public sealed record IndexedChunk(
    Chunk Chunk, ReadOnlyMemory<float> Vector);

public sealed record ScoredChunk(Chunk Chunk, double Score);

/// <summary>The port every vector store implements. Small
/// on purpose: in memory, SQLite, pgvector, Qdrant...
/// </summary>
public interface IChunkIndex
{
    /// <summary>The embedding model that built the index.
    /// </summary>
    Task<string?> GetModelAsync(CancellationToken ct = default);

    Task ResetAsync(string model, CancellationToken ct = default);

    Task UpsertAsync(IReadOnlyList<IndexedChunk> chunks,
        CancellationToken ct = default);

    Task<IReadOnlyList<ScoredChunk>> SearchAsync(
        ReadOnlyMemory<float> query, int top,
        CancellationToken ct = default);
}
