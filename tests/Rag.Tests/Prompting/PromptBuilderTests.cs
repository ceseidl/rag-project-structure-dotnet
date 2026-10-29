using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Rag.Pipeline.Chunking;
using Rag.Pipeline.Prompting;
using Rag.Pipeline.VectorStore;

namespace Rag.Tests.Prompting;

public class PromptBuilderTests
{
    private static PromptBuilder Builder(int budget = 1200) =>
        new(Options.Create(
            new PromptOptions { MaxContextChars = budget }));

    private static ScoredChunk Hit(string id, string text,
        double score) =>
        new(new Chunk(id, "doc", "S", text), score);

    [Fact]
    public void Numbers_sources_in_rank_order()
    {
        var prompt = Builder().Build("Who pays?",
            [Hit("a#0", "First.", 0.9),
             Hit("b#0", "Second.", 0.5)]);

        Assert.Equal(ChatRole.System, prompt.Messages[0].Role);
        Assert.Contains("I don't know",
            prompt.Messages[0].Text);
        var user = prompt.Messages[1].Text;
        Assert.Contains("[1] First.\n\n[2] Second.", user);
        Assert.EndsWith("<question>Who pays?</question>", user);
    }

    [Fact]
    public void Drops_low_ranked_sources_over_budget()
    {
        var big = new string('x', 150);
        var prompt = Builder(budget: 200).Build("q",
            [Hit("best", big, 0.9), Hit("worst", big, 0.2)]);

        var kept = Assert.Single(prompt.Sources);
        Assert.Equal("best", kept.Chunk.Id);
        Assert.DoesNotContain("[2]", prompt.Messages[1].Text);
    }
}
