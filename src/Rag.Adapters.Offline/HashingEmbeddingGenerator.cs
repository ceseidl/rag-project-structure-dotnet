using Microsoft.Extensions.AI;

namespace Rag.Adapters.Offline;

/// <summary>FAKE, deterministic: bag of words hashed into
/// a vector. Tests the plumbing, not semantic quality.
/// </summary>
public sealed class HashingEmbeddingGenerator(int dimensions)
    : IEmbeddingGenerator<string, Embedding<float>>
{
    public EmbeddingGeneratorMetadata Metadata { get; } = new(
        "offline", defaultModelId: $"hashing-{dimensions}",
        defaultModelDimensions: dimensions);

    public Task<GeneratedEmbeddings<Embedding<float>>>
        GenerateAsync(IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null,
            CancellationToken cancellationToken = default) =>
        Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(
            values.Select(v => new Embedding<float>(Embed(v)))));

    private float[] Embed(string text)
    {
        var vector = new float[dimensions];
        foreach (var token in Tokens.Of(text))
            vector[Fnv(token) % (uint)dimensions] += 1f;
        return vector;
    }

    // Stable across runs, unlike string.GetHashCode().
    private static uint Fnv(string s)
    {
        var h = 2166136261u;
        foreach (var c in s) h = (h ^ c) * 16777619u;
        return h;
    }

    public object? GetService(Type type, object? key = null) =>
        key is not null ? null
        : type == typeof(EmbeddingGeneratorMetadata) ? Metadata
        : type.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}
