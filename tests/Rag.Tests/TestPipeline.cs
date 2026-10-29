using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rag.Host.Composition;
using Rag.Pipeline.Evaluation;
using Rag.Pipeline.Ingestion;

namespace Rag.Tests;

/// <summary>The same registration the host uses, the same
/// appsettings.json, plus per-test overrides.</summary>
public static class TestPipeline
{
    public static ServiceProvider Build(
        Dictionary<string, string?>? settings = null,
        Action<IServiceCollection>? replace = null)
    {
        var config = new ConfigurationBuilder()
            .AddJsonFile(Data("appsettings.json"))
            .AddInMemoryCollection(settings ?? [])
            .Build();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(config)
            .AddLogging()
            .AddRag();
        replace?.Invoke(services);
        return services.BuildServiceProvider();
    }

    public static IReadOnlyList<GoldenQuestion> Golden() =>
        RetrievalEvaluator.Load(
            Data("data/eval/questions.json"));

    public static async Task<List<Document>> DocumentsAsync()
    {
        var source = new MarkdownFolderSource(
            Data("data/docs"));
        var docs = new List<Document>();
        await foreach (var d in source.ReadAllAsync())
            docs.Add(d);
        return docs;
    }

    public static string Data(string path) =>
        Path.Combine(AppContext.BaseDirectory, path);
}
