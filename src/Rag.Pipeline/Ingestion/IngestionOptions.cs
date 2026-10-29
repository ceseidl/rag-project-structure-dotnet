using System.ComponentModel.DataAnnotations;

namespace Rag.Pipeline.Ingestion;

public sealed class IngestionOptions
{
    [Required]
    public string Path { get; set; } = "";
}
