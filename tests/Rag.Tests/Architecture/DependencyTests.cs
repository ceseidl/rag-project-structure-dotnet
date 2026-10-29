using Rag.Pipeline.Retrieval;

namespace Rag.Tests.Architecture;

public class DependencyTests
{
    [Theory]
    [InlineData("OpenAI")]
    [InlineData("Microsoft.Data.Sqlite")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Rag.Adapters")]
    public void Pipeline_does_not_depend_on(string prefix)
    {
        var references = typeof(Retriever).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? "");

        Assert.DoesNotContain(references,
            name => name.StartsWith(prefix));
    }
}
