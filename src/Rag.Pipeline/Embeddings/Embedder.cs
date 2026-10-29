using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Rag.Pipeline.Embeddings;

/// <summary>The embedding stage. Which model runs behind
/// IEmbeddingGenerator is a registration detail.</summary>
public sealed class Embedder(
    IEmbeddingGenerator<string, Embedding<float>> generator,
    IOptions<EmbeddingOptions> options)
{
    /// <summary>Stored with the index: vectors from two
    /// different models are not comparable.</summary>
    public string ModelId => generator
        .GetService<EmbeddingGeneratorMetadata>()
        ?.DefaultModelId ?? "unknown";

    public async Task<IReadOnlyList<ReadOnlyMemory<float>>>
        EmbedAsync(IReadOnlyList<string> texts,
            CancellationToken ct = default)
    {
        var vectors = new List<ReadOnlyMemory<float>>();
        var size = options.Value.BatchSize;
        foreach (var batch in texts.Chunk(size))
        {
            var result = await generator.GenerateAsync(
                batch, cancellationToken: ct);
            vectors.AddRange(result.Select(e => e.Vector));
        }
        return vectors;
    }
}
