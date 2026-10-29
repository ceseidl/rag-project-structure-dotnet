using System.Text;
using Microsoft.Extensions.Options;
using Rag.Pipeline.Ingestion;

namespace Rag.Pipeline.Chunking;

/// <summary>Splits on "## " headings, then packs whole
/// paragraphs up to MaxChars. Every chunk starts with
/// "Title > Section" so it still makes sense alone.</summary>
public sealed class SectionChunker(
    IOptions<ChunkingOptions> options) : IChunker
{
    public IEnumerable<Chunk> Split(Document document)
    {
        var max = options.Value.MaxChars;
        var n = 0;
        foreach (var (section, body) in Sections(document.Text))
        {
            var header = $"{document.Title} > {section}\n";
            var buffer = new StringBuilder();
            foreach (var paragraph in Paragraphs(body))
            {
                if (buffer.Length > 0 &&
                    buffer.Length + paragraph.Length > max)
                {
                    yield return Make(header + buffer);
                    buffer.Clear();
                }
                if (buffer.Length > 0) buffer.Append('\n');
                buffer.Append(paragraph);
            }
            // The final flush. Forget it and text silently
            // disappears: no exception, just worse answers.
            if (buffer.Length > 0)
                yield return Make(header + buffer);

            Chunk Make(string text) => new(
                $"{document.Id}#{n++}", document.Id,
                section, text);
        }
    }

    private static IEnumerable<(string, string)> Sections(
        string text)
    {
        var name = "Intro";
        var body = new StringBuilder();
        foreach (var line in text.Split('\n'))
        {
            if (!line.StartsWith("## "))
            {
                body.Append(line).Append('\n');
                continue;
            }
            if (body.ToString().Trim().Length > 0)
                yield return (name, body.ToString());
            name = line[3..].Trim();
            body.Clear();
        }
        if (body.ToString().Trim().Length > 0)
            yield return (name, body.ToString());
    }

    private static IEnumerable<string> Paragraphs(
        string body) =>
        body.Split("\n\n")
            .Select(p => p.Replace('\n', ' ').Trim())
            .Where(p => p.Length > 0);
}
