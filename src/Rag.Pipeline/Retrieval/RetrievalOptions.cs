using System.ComponentModel.DataAnnotations;

namespace Rag.Pipeline.Retrieval;

public sealed class RetrievalOptions
{
    [Range(1, 50)]
    public int TopK { get; set; } = 3;

    /// <summary>Below this score a chunk is noise. It depends
    /// on the embedding model: re-tune it when you swap.
    /// </summary>
    [Range(0.0, 1.0)]
    public double MinScore { get; set; } = 0.15;
}
