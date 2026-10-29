using System.ComponentModel.DataAnnotations;

namespace Rag.Pipeline.Chunking;

public sealed class ChunkingOptions
{
    /// <summary>Soft limit: a single paragraph larger than
    /// this becomes its own chunk, it is never cut.</summary>
    [Range(50, 8000)]
    public int MaxChars { get; set; } = 300;
}
