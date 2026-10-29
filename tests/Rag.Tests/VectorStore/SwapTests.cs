using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Rag.Pipeline;
using Rag.Pipeline.Evaluation;
using Rag.Pipeline.Retrieval;

namespace Rag.Tests.VectorStore;

public sealed class SwapTests : IDisposable
{
    private readonly string _file = Path.Combine(
        Path.GetTempPath(), $"rag-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task Swapping_the_store_keeps_the_same_ranks()
    {
        var memory = await RanksAsync(new()
        {
            ["VectorStore:Provider"] = "InMemory"
        });
        var sqlite = await RanksAsync(new()
        {
            ["VectorStore:Provider"] = "Sqlite",
            ["VectorStore:Path"] = _file
        });

        Assert.Equal(memory, sqlite);
    }

    [Fact]
    public async Task Index_from_another_model_fails_fast()
    {
        var ct = TestContext.Current.CancellationToken;
        using (var a = Sqlite(dimensions: 512))
            await a.GetRequiredService<IndexingPipeline>()
                .RunAsync(ct);

        using var b = Sqlite(dimensions: 256);
        var error = await Assert
            .ThrowsAsync<InvalidOperationException>(() => b
                .GetRequiredService<Retriever>()
                .RetrieveAsync("minimum order", ct));

        Assert.Contains("hashing-512", error.Message);
        Assert.Contains("hashing-256", error.Message);
    }

    private ServiceProvider Sqlite(int dimensions) =>
        TestPipeline.Build(new()
        {
            ["VectorStore:Provider"] = "Sqlite",
            ["VectorStore:Path"] = _file,
            ["Ai:Dimensions"] = $"{dimensions}"
        });

    private static async Task<int[]> RanksAsync(
        Dictionary<string, string?> settings)
    {
        using var sp = TestPipeline.Build(settings);
        await sp.GetRequiredService<IndexingPipeline>()
            .RunAsync(TestContext.Current.CancellationToken);
        var report = await sp
            .GetRequiredService<RetrievalEvaluator>()
            .RunAsync(TestPipeline.Golden());
        return [.. report.Results.Select(r => r.Rank)];
    }

    public void Dispose()
    {
        // Pooled connections keep the file open on Windows.
        SqliteConnection.ClearAllPools();
        File.Delete(_file);
    }
}
