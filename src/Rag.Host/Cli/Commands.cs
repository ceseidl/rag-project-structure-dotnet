using System.Globalization;
using Rag.Pipeline;
using Rag.Pipeline.Evaluation;
using Rag.Pipeline.VectorStore;

namespace Rag.Host.Cli;

public static class Commands
{
    private static readonly CultureInfo Inv =
        CultureInfo.InvariantCulture;

    public static async Task<int> RunAsync(
        IServiceProvider sp, string[] args)
    {
        if (args[0] == "ingest")
        {
            await sp.GetRequiredService<IndexingPipeline>()
                .RunAsync();
            return 0;
        }
        await EnsureIndexAsync(sp);
        return args switch
        {
            ["ask", var question, ..] =>
                await AskAsync(sp, question),
            ["eval", ..] => await EvalAsync(sp),
            _ => Usage()
        };
    }

    /// <summary>Ingestion is a separate job. Here it only
    /// runs when the index is empty (always, in memory).
    /// </summary>
    public static async Task EnsureIndexAsync(
        IServiceProvider sp)
    {
        var index = sp.GetRequiredService<IChunkIndex>();
        if (await index.GetModelAsync() is null)
            await sp.GetRequiredService<IndexingPipeline>()
                .RunAsync();
    }

    private static async Task<int> AskAsync(
        IServiceProvider sp, string question)
    {
        var answer = await sp
            .GetRequiredService<QueryPipeline>()
            .AskAsync(question);
        Console.WriteLine(answer.Text);
        var n = 0;
        foreach (var s in answer.Sources)
            Console.WriteLine(string.Create(Inv,
                $"  [{++n}] {s.Chunk.Id,-18} {s.Score:F2}"));
        return 0;
    }

    private static async Task<int> EvalAsync(
        IServiceProvider sp)
    {
        var path = Path.Combine(AppContext.BaseDirectory,
            sp.GetRequiredService<IConfiguration>()
                ["Rag:Evaluation:Path"]!);
        var report = await sp
            .GetRequiredService<RetrievalEvaluator>()
            .RunAsync(RetrievalEvaluator.Load(path));

        Console.WriteLine("rank  question");
        foreach (var r in report.Results)
        {
            var rank = r.Rank > 0 ? $"{r.Rank}" : "-";
            Console.WriteLine(
                $"{rank,4}  {Short(r.Item.Question)}");
        }
        Console.WriteLine(string.Create(Inv,
            $"hit rate {report.HitRate:P0}, " +
            $"MRR {report.Mrr:F2}"));
        return 0;
    }

    private static string Short(string s) =>
        s.Length <= 56 ? s : s[..53] + "...";

    private static int Usage()
    {
        Console.Error.WriteLine(
            "usage: ingest | ask \"question\" | eval");
        return 2;
    }
}
