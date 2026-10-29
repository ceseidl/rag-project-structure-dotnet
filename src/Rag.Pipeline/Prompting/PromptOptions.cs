using System.ComponentModel.DataAnnotations;

namespace Rag.Pipeline.Prompting;

public sealed class PromptOptions
{
    /// <summary>Context budget. Lower-ranked sources that do
    /// not fit are dropped, never truncated.</summary>
    [Range(200, 200_000)]
    public int MaxContextChars { get; set; } = 1200;
}
