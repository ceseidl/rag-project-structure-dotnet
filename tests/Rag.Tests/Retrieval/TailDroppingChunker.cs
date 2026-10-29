using Rag.Pipeline.Chunking;
using Rag.Pipeline.Ingestion;

namespace Rag.Tests.Retrieval;

/// <summary>A planted bug: the final flush is missing, so
/// the last chunk of every document is lost. No exception,
/// no warning, the pipeline keeps "working".</summary>
public sealed class TailDroppingChunker(IChunker inner)
    : IChunker
{
    public IEnumerable<Chunk> Split(Document document) =>
        inner.Split(document).SkipLast(1);
}
