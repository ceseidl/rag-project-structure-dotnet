namespace Rag.Pipeline.VectorStore;

/// <summary>Default store: no dependency, lost on restart.
/// </summary>
public sealed class InMemoryChunkIndex : IChunkIndex
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, IndexedChunk> _items =
        [];
    private string? _model;

    public Task<string?> GetModelAsync(
        CancellationToken ct = default) =>
        Task.FromResult(_model);

    public Task ResetAsync(
        string model, CancellationToken ct = default)
    {
        lock (_gate) { _items.Clear(); _model = model; }
        return Task.CompletedTask;
    }

    public Task UpsertAsync(IReadOnlyList<IndexedChunk> chunks,
        CancellationToken ct = default)
    {
        lock (_gate)
            foreach (var c in chunks) _items[c.Chunk.Id] = c;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ScoredChunk>> SearchAsync(
        ReadOnlyMemory<float> query, int top,
        CancellationToken ct = default)
    {
        lock (_gate)
            return Task.FromResult(
                VectorMath.Top(_items.Values, query, top));
    }
}
