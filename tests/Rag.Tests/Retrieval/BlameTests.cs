using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rag.Pipeline;
using Rag.Pipeline.Chunking;
using Rag.Pipeline.Prompting;
using Rag.Pipeline.Retrieval;
using Rag.Pipeline.VectorStore;

namespace Rag.Tests.Retrieval;

/// <summary>A wrong answer, and three questions that tell
/// where it came from, one stage at a time.</summary>
public class BlameTests(ITestOutputHelper output)
{
    private const string Question =
        "What is the minimum order for delivery?";
    private const string Fact = "30 reais";

    [Fact]
    public async Task Blames_chunking_not_the_model()
    {
        var ct = TestContext.Current.CancellationToken;
        using var sp = TestPipeline.Build(
            replace: s => s.AddSingleton<IChunker>(p =>
                new TailDroppingChunker(new SectionChunker(p
                    .GetRequiredService<
                        IOptions<ChunkingOptions>>()))));
        await sp.GetRequiredService<IndexingPipeline>()
            .RunAsync(ct);

        // 1. The symptom: a cited, confident, wrong answer.
        var answer = await sp.GetRequiredService<QueryPipeline>()
            .AskAsync(Question, ct);
        Assert.DoesNotContain(Fact, answer.Text);
        output.WriteLine($"answer: {answer.Text}");

        // 2. Retrieval never brought the fact to the prompt.
        var ranked = await sp.GetRequiredService<Retriever>()
            .RetrieveAsync(Question, ct);
        Assert.DoesNotContain(ranked,
            r => r.Chunk.Text.Contains(Fact));
        foreach (var r in ranked)
            output.WriteLine($"retrieved: {r.Chunk.Id}");

        // 3. Given the right chunk, the same model answers.
        var right = new Chunk("delivery-zones#2",
            "delivery-zones", "Minimum order",
            "Delivery zones > Minimum order\n" +
            "The minimum order for delivery is 30 reais.");
        var prompt = sp.GetRequiredService<PromptBuilder>()
            .Build(Question, [new ScoredChunk(right, 1)]);
        var reply = await sp.GetRequiredService<IChatClient>()
            .GetResponseAsync(prompt.Messages,
                cancellationToken: ct);
        Assert.Contains(Fact, reply.Text);
        output.WriteLine($"with the right chunk: {reply.Text}");
    }
}
