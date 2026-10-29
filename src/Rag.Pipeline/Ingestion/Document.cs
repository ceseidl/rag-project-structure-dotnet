namespace Rag.Pipeline.Ingestion;

/// <summary>A source document, before chunking.</summary>
public sealed record Document(
    string Id, string Title, string Text);
