using System.Runtime.CompilerServices;

namespace Rag.Pipeline.Ingestion;

/// <summary>Reads every *.md file of a folder. The first
/// "# " line is the title; the rest is the text.</summary>
public sealed class MarkdownFolderSource(string folder)
    : IDocumentSource
{
    public async IAsyncEnumerable<Document> ReadAllAsync(
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var files = Directory
            .EnumerateFiles(folder, "*.md")
            .Order(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var lines = await File.ReadAllLinesAsync(file, ct);
            var title = lines.FirstOrDefault(
                l => l.StartsWith("# ")) ?? "";
            var text = string.Join('\n',
                lines.Where(l => l != title));
            yield return new(
                Path.GetFileNameWithoutExtension(file),
                title.TrimStart('#', ' '),
                text);
        }
    }
}
