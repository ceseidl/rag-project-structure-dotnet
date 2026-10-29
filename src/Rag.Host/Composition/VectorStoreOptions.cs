using System.ComponentModel.DataAnnotations;

namespace Rag.Host.Composition;

public sealed class VectorStoreOptions
{
    [AllowedValues("InMemory", "Sqlite")]
    public string Provider { get; set; } = "InMemory";

    /// <summary>SQLite file, used by the Sqlite provider.
    /// </summary>
    public string Path { get; set; } = "rag-index.db";
}
