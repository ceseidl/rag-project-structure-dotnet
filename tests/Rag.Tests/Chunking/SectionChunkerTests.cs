using Microsoft.Extensions.Options;
using Rag.Pipeline.Chunking;
using Rag.Pipeline.Ingestion;

namespace Rag.Tests.Chunking;

public class SectionChunkerTests
{
    private static SectionChunker Chunker(int maxChars) =>
        new(Options.Create(
            new ChunkingOptions { MaxChars = maxChars }));

    [Fact]
    public async Task Every_paragraph_ends_up_in_a_chunk()
    {
        var chunker = Chunker(300);
        foreach (var doc in await TestPipeline.DocumentsAsync())
        {
            var chunks = chunker.Split(doc).ToList();
            var paragraphs = doc.Text.Split("\n\n")
                .Select(p => p.Replace('\n', ' ').Trim())
                .Where(p => p.Length > 0 && !p.StartsWith("##"));
            foreach (var p in paragraphs)
                Assert.Contains(chunks,
                    c => c.Text.Contains(p));
        }
    }

    [Fact]
    public void Each_chunk_starts_with_title_and_section()
    {
        var doc = new Document("faq", "FAQ",
            "## Pickup\n\nPickup is free.");

        var chunk = Assert.Single(Chunker(300).Split(doc));

        Assert.Equal("faq#0", chunk.Id);
        Assert.Equal("Pickup", chunk.Section);
        Assert.Equal("FAQ > Pickup\nPickup is free.",
            chunk.Text);
    }

    [Theory]
    [InlineData(50, 3)]   // one paragraph per chunk
    [InlineData(300, 1)]  // the whole section fits
    public void Packs_whole_paragraphs_up_to_MaxChars(
        int maxChars, int expected)
    {
        var body = string.Join("\n\n",
            Enumerable.Repeat(new string('x', 60), 3));
        var doc = new Document("d", "D", "## S\n\n" + body);

        var chunks = Chunker(maxChars).Split(doc).ToList();

        Assert.Equal(expected, chunks.Count);
        // Never cut: every body line is a whole paragraph.
        var lines = chunks.SelectMany(
            c => c.Text.Split('\n').Skip(1));
        Assert.All(lines, l => Assert.Equal(60, l.Length));
    }
}
