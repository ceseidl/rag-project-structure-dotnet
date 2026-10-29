using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Rag.Pipeline.Prompting;

namespace Rag.Adapters.Offline;

/// <summary>FAKE, deterministic: not an LLM. Returns the
/// source sentence that shares most words with the question
/// and cites it. Enough to test the pipeline end to end.
/// </summary>
public sealed partial class ExtractiveChatClient : IChatClient
{
    [GeneratedRegex(@"^\[(\d+)\] (.*)$", RegexOptions.Multiline)]
    private static partial Regex Source();

    [GeneratedRegex("<question>(.*)</question>")]
    private static partial Regex Question();

    [GeneratedRegex(@"(?<=[.!?:])\s+")]
    private static partial Regex Sentence();

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var prompt = messages.Last(m => m.Role == ChatRole.User)
            .Text;
        var question = Tokens.Of(
            Question().Match(prompt).Groups[1].Value).ToHashSet();

        // Each source is "[n] Title > Section" + body lines.
        var best = Source().Matches(prompt)
            .Select(m => (n: m.Groups[1].Value,
                body: Body(prompt, m)))
            .SelectMany(s => Sentence().Split(s.body)
                .Select(t => (s.n, text: t.Trim())))
            .Select(s => (s.n, s.text,
                hits: Tokens.Of(s.text).Count(question.Contains)))
            .OrderByDescending(s => s.hits)
            .FirstOrDefault();

        var answer = best.hits >= 2
            ? $"{best.text} [{best.n}]" : PromptBuilder.NoAnswer;
        return Task.FromResult(new ChatResponse(
            new ChatMessage(ChatRole.Assistant, answer))
        { ModelId = "extractive-fake" });
    }

    // The source body: from the line after the header up to
    // the blank line that closes it.
    private static string Body(string prompt, Match header)
    {
        var start = header.Index + header.Length + 1;
        var end = prompt.IndexOf("\n\n", start,
            StringComparison.Ordinal);
        if (end < 0) end = prompt.IndexOf("\n</sources>",
            start, StringComparison.Ordinal);
        return end < 0 ? "" : prompt[start..end];
    }

    public IAsyncEnumerable<ChatResponseUpdate>
        GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type type, object? key = null) =>
        key is null && type.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}
