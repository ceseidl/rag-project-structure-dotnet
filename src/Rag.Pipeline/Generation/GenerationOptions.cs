using System.ComponentModel.DataAnnotations;

namespace Rag.Pipeline.Generation;

public sealed class GenerationOptions
{
    [Range(0.0, 2.0)]
    public float Temperature { get; set; }

    [Range(16, 8000)]
    public int MaxOutputTokens { get; set; } = 300;
}
