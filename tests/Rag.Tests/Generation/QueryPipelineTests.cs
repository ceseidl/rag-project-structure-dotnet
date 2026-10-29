using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Rag.Pipeline;
using Rag.Pipeline.Prompting;

namespace Rag.Tests.Generation;

public class QueryPipelineTests
{
    [Fact]
    public async Task Answers_with_a_citation_end_to_end()
    {
        var ct = TestContext.Current.CancellationToken;
        using var sp = TestPipeline.Build();
        await sp.GetRequiredService<IndexingPipeline>()
            .RunAsync(ct);

        var answer = await sp.GetRequiredService<QueryPipeline>()
            .AskAsync("Who pays the technician visit?", ct);

        Assert.Equal("The technician visit is paid by the " +
            "franchise, not by the store. [1]", answer.Text);
        Assert.Equal("oven#2", answer.Sources[0].Chunk.Id);
    }

    [Fact]
    public async Task Skips_the_model_when_nothing_is_retrieved()
    {
        var ct = TestContext.Current.CancellationToken;
        var model = new CountingChatClient();
        using var sp = TestPipeline.Build(
            replace: s => s.AddSingleton<IChatClient>(model));
        await sp.GetRequiredService<IndexingPipeline>()
            .RunAsync(ct);

        var answer = await sp.GetRequiredService<QueryPipeline>()
            .AskAsync("What is the wifi password?", ct);

        Assert.Equal(PromptBuilder.NoAnswer, answer.Text);
        Assert.Equal(0, model.Calls);
    }

    private sealed class CountingChatClient : IChatClient
    {
        public int Calls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(new ChatResponse(
                new ChatMessage(ChatRole.Assistant, "x")));
        }

        public IAsyncEnumerable<ChatResponseUpdate>
            GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages,
                ChatOptions? options = null,
                CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type t, object? key = null) =>
            null;

        public void Dispose() { }
    }
}
