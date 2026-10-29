using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rag.Pipeline;
using Rag.Pipeline.Chunking;
using Rag.Pipeline.Evaluation;

namespace Rag.Tests.Retrieval;

/// <summary>Retrieval measured on its own: no LLM involved,
/// so a failure here is never the model's fault.</summary>
public class RetrievalQualityTests(ITestOutputHelper output)
{
    private const double MinHitRate = 0.9;
    private const double MinMrr = 0.8;

    [Fact]
    public async Task Golden_set_passes_the_quality_gate()
    {
        var report = await EvaluateAsync(TestPipeline.Build());

        Assert.True(report.HitRate >= MinHitRate,
            $"hit rate {report.HitRate:P0}");
        Assert.True(report.Mrr >= MinMrr, $"MRR {report.Mrr}");
    }

    [Fact]
    public async Task Gate_catches_a_chunker_that_drops_text()
    {
        using var sp = TestPipeline.Build(
            replace: s => s.AddSingleton<IChunker>(p =>
                new TailDroppingChunker(new SectionChunker(p
                    .GetRequiredService<
                        IOptions<ChunkingOptions>>()))));

        var report = await EvaluateAsync(sp);

        Assert.True(report.HitRate < MinHitRate);
        foreach (var miss in report.Results.Where(
            r => r.Rank == 0))
            output.WriteLine($"missed: {miss.Item.Question}");
    }

    private async Task<EvalReport> EvaluateAsync(
        IServiceProvider sp)
    {
        await sp.GetRequiredService<IndexingPipeline>()
            .RunAsync(TestContext.Current.CancellationToken);
        var report = await sp
            .GetRequiredService<RetrievalEvaluator>()
            .RunAsync(TestPipeline.Golden());
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"hit rate {report.HitRate:P0}, " +
            $"MRR {report.Mrr:F2}"));
        return report;
    }
}
