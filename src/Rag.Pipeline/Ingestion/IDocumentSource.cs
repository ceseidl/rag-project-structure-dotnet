namespace Rag.Pipeline.Ingestion;

/// <summary>Where documents come from: a folder, a CMS,
/// SharePoint, a bucket. Only this stage knows.</summary>
public interface IDocumentSource
{
    IAsyncEnumerable<Document> ReadAllAsync(
        CancellationToken ct = default);
}
