using System.ComponentModel.DataAnnotations;

namespace Rag.Pipeline.Embeddings;

public sealed class EmbeddingOptions
{
    /// <summary>Providers cap inputs per request.</summary>
    [Range(1, 2048)]
    public int BatchSize { get; set; } = 32;
}
