using System.Text.RegularExpressions;

namespace Rag.Adapters.Offline;

/// <summary>Naive tokenizer for the fakes: lower case,
/// no stop words, plural "s" removed.</summary>
public static partial class Tokens
{
    private static readonly HashSet<string> Stop =
    [
        "the", "and", "for", "are", "what", "when", "who",
        "how", "does", "must", "can", "with", "that", "this",
        "from", "after", "not", "get", "has", "have", "its",
        "which", "than", "then", "into", "per", "any"
    ];

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Separator();

    public static IEnumerable<string> Of(string text) =>
        Separator().Split(text.ToLowerInvariant())
            .Where(t => t.Length > 2 && !Stop.Contains(t))
            .Select(t => t.Length > 4 && t.EndsWith('s')
                ? t[..^1] : t);
}
