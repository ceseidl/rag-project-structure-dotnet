namespace Rag.Pipeline.Chunking;

/// <summary>The unit that is embedded, stored and retrieved.
/// </summary>
public sealed record Chunk(
    string Id, string DocumentId, string Section, string Text);
