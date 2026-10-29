using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Rag.Host.Endpoints;

namespace Rag.Tests.EndToEnd;

public class AskApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Post_ask_returns_answer_and_sources()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/ask",
            new AskRequest(
                "What is the minimum order for delivery?"), ct);

        response.EnsureSuccessStatusCode();
        var body = await response.Content
            .ReadFromJsonAsync<AskResponse>(ct);
        Assert.Contains("30 reais", body!.Answer);
        Assert.Equal("delivery-zones#2", body.Sources[0].Chunk);
    }

    [Fact]
    public async Task Empty_question_is_a_bad_request()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/ask",
            new AskRequest(" "), ct);

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);
    }
}
