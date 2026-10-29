namespace Rag.Pipeline.VectorStore;

/// <summary>Brute-force cosine ranking, shared by the local
/// stores so they rank exactly the same way.</summary>
public static class VectorMath
{
    public static double Cosine(
        ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        if (a.Length != b.Length)
            throw new InvalidOperationException(
                $"Vector size {a.Length} != {b.Length}.");
        double dot = 0, na = 0, nb = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            na += a[i] * a[i];
            nb += b[i] * b[i];
        }
        return na == 0 || nb == 0
            ? 0 : dot / Math.Sqrt(na * nb);
    }

    public static IReadOnlyList<ScoredChunk> Top(
        IEnumerable<IndexedChunk> items,
        ReadOnlyMemory<float> query, int top) =>
        items
            .Select(i => new ScoredChunk(i.Chunk,
                Cosine(i.Vector.Span, query.Span)))
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Chunk.Id, StringComparer.Ordinal)
            .Take(top)
            .ToList();
}
