using Rag.Pipeline.Ingestion;

namespace Rag.Pipeline.Chunking;

public interface IChunker
{
    IEnumerable<Chunk> Split(Document document);
}
