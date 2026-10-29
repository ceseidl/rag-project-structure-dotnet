using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rag.Pipeline.Embeddings;
using Rag.Pipeline.VectorStore;

namespace Rag.Pipeline.Retrieval;

/// <summary>Question in, ranked chunks out. No LLM here,
/// so it can be tested and measured on its own.</summary>
public sealed class Retriever(
    Embedder embedder,
    IChunkIndex index,
    IOptions<RetrievalOptions> options,
    ILogger<Retriever> logger)
{
    public async Task<IReadOnlyList<ScoredChunk>>
        RetrieveAsync(string question,
            CancellationToken ct = default)
    {
        var built = await index.GetModelAsync(ct);
        if (built != embedder.ModelId)
            throw new InvalidOperationException(
                $"Index built with '{built}', query uses " +
                $"'{embedder.ModelId}'. Re-run ingestion.");

        var o = options.Value;
        var vector = (await embedder.EmbedAsync(
            [question], ct))[0];
        var found = await index.SearchAsync(vector, o.TopK, ct);
        foreach (var f in found)
            logger.LogDebug("Candidate {Chunk} {Score:F3}",
                f.Chunk.Id, f.Score);

        var kept = found
            .Where(f => f.Score >= o.MinScore).ToList();
        // Counts and scores only: the question may hold
        // personal data, keep it out of the logs.
        logger.LogInformation(
            "Retrieved {Kept}/{Found} chunks, top {Top:F2}",
            kept.Count, found.Count,
            found.Count > 0 ? found[0].Score : 0);
        return kept;
    }
}
