using Microsoft.AspNetCore.Http.HttpResults;
using Rag.Pipeline;

namespace Rag.Host.Endpoints;

public sealed record AskRequest(string Question);

public sealed record SourceDto(int N, string Chunk, double Score);

public sealed record AskResponse(
    string Answer, IReadOnlyList<SourceDto> Sources);

public static class AskEndpoints
{
    public static void MapAskEndpoints(
        this IEndpointRouteBuilder app) =>
        app.MapPost("/ask", AskAsync);

    private static async Task<
        Results<Ok<AskResponse>, ValidationProblem>> AskAsync(
        AskRequest request, QueryPipeline pipeline,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                { ["question"] = ["Required."] });

        var answer = await pipeline.AskAsync(
            request.Question, ct);
        var sources = answer.Sources
            .Select((s, i) => new SourceDto(
                i + 1, s.Chunk.Id, Math.Round(s.Score, 2)))
            .ToList();
        return TypedResults.Ok(
            new AskResponse(answer.Text, sources));
    }
}
