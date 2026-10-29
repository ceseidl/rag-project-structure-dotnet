using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Rag.Host.Cli;
using Rag.Host.Composition;
using Rag.Host.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Logs go to stderr, so stdout carries only the answer.
builder.Logging.ClearProviders().AddSimpleConsole(o =>
    o.SingleLine = true);
builder.Services.Configure<ConsoleLoggerOptions>(o =>
    o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddRag();
await using var app = builder.Build();

try
{
    // ValidateOnStart runs when the host starts. The CLI
    // never starts it, so validate explicitly.
    app.Services.GetRequiredService<IStartupValidator>()
        .Validate();

    if (args is ["ingest" or "ask" or "eval", ..])
        return await Commands.RunAsync(app.Services, args);

    await Commands.EnsureIndexAsync(app.Services);
    app.MapAskEndpoints();
    await app.RunAsync();
    return 0;
}
catch (Exception e)
{
    // One readable line instead of a stack trace.
    Console.Error.WriteLine(
        $"error: {e.GetBaseException().Message}");
    return 1;
}
