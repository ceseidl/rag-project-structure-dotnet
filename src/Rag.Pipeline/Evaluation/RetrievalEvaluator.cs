using System.Text.Json;
using Rag.Pipeline.Retrieval;

namespace Rag.Pipeline.Evaluation;

/// <summary>A question and a phrase that must appear in one
/// of the retrieved chunks. Independent of chunk ids, so it
/// survives a change of chunker.</summary>
public sealed record GoldenQuestion(
    string Question, string Expected);

/// <summary>Rank of the first chunk with the expected
/// phrase; 0 means it was not retrieved.</summary>
public sealed record EvalResult(GoldenQuestion Item, int Rank);

public sealed record EvalReport(
    IReadOnlyList<EvalResult> Results)
{
    public double HitRate =>
        Results.Average(r => r.Rank > 0 ? 1.0 : 0.0);

    public double Mrr =>
        Results.Average(r => r.Rank > 0 ? 1.0 / r.Rank : 0.0);
}

/// <summary>Measures retrieval without calling the LLM.
/// </summary>
public sealed class RetrievalEvaluator(Retriever retriever)
{
    public async Task<EvalReport> RunAsync(
        IReadOnlyList<GoldenQuestion> golden,
        CancellationToken ct = default)
    {
        var results = new List<EvalResult>();
        foreach (var item in golden)
        {
            var hits = await retriever.RetrieveAsync(
                item.Question, ct);
            var index = hits.ToList().FindIndex(h =>
                h.Chunk.Text.Contains(item.Expected,
                    StringComparison.OrdinalIgnoreCase));
            results.Add(new(item, index + 1));
        }
        return new(results);
    }

    public static IReadOnlyList<GoldenQuestion> Load(
        string path) =>
        JsonSerializer.Deserialize<List<GoldenQuestion>>(
            File.ReadAllText(path), JsonSerializerOptions.Web)
        ?? [];
}
