using System.Runtime.InteropServices;
using Microsoft.Data.Sqlite;
using Rag.Pipeline.Chunking;
using Rag.Pipeline.VectorStore;

namespace Rag.Adapters.Sqlite;

/// <summary>Persistent store in a single file. Vectors are
/// BLOBs and the search is brute force: fine for thousands
/// of chunks, not for millions.</summary>
public sealed class SqliteChunkIndex(string connectionString)
    : IChunkIndex
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS meta(
          key TEXT PRIMARY KEY, value TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS chunks(
          id TEXT PRIMARY KEY, doc TEXT NOT NULL,
          section TEXT NOT NULL, text TEXT NOT NULL,
          vector BLOB NOT NULL);
        """;

    public async Task<string?> GetModelAsync(
        CancellationToken ct = default)
    {
        await using var db = await OpenAsync(ct);
        var cmd = db.CreateCommand();
        cmd.CommandText =
            "SELECT value FROM meta WHERE key = 'model'";
        return (string?)await cmd.ExecuteScalarAsync(ct);
    }

    public async Task ResetAsync(
        string model, CancellationToken ct = default)
    {
        await using var db = await OpenAsync(ct);
        var cmd = db.CreateCommand();
        cmd.CommandText = """
            DELETE FROM chunks;
            INSERT OR REPLACE INTO meta VALUES ('model', $m);
            """;
        cmd.Parameters.AddWithValue("$m", model);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpsertAsync(
        IReadOnlyList<IndexedChunk> chunks,
        CancellationToken ct = default)
    {
        await using var db = await OpenAsync(ct);
        await using var tx = db.BeginTransaction();
        var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT OR REPLACE INTO chunks
            VALUES ($id, $doc, $section, $text, $vector)
            """;
        var p = cmd.Parameters;
        foreach (var (chunk, vector) in chunks)
        {
            p.Clear();
            p.AddWithValue("$id", chunk.Id);
            p.AddWithValue("$doc", chunk.DocumentId);
            p.AddWithValue("$section", chunk.Section);
            p.AddWithValue("$text", chunk.Text);
            p.AddWithValue("$vector",
                MemoryMarshal.AsBytes(vector.Span).ToArray());
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<ScoredChunk>> SearchAsync(
        ReadOnlyMemory<float> query, int top,
        CancellationToken ct = default)
    {
        await using var db = await OpenAsync(ct);
        var cmd = db.CreateCommand();
        cmd.CommandText =
            "SELECT id, doc, section, text, vector FROM chunks";
        var items = new List<IndexedChunk>();
        await using var row = await cmd.ExecuteReaderAsync(ct);
        while (await row.ReadAsync(ct))
        {
            var blob = (byte[])row["vector"];
            items.Add(new(
                new Chunk(row.GetString(0), row.GetString(1),
                    row.GetString(2), row.GetString(3)),
                MemoryMarshal.Cast<byte, float>(blob).ToArray()));
        }
        return VectorMath.Top(items, query, top);
    }

    private async Task<SqliteConnection> OpenAsync(
        CancellationToken ct)
    {
        var db = new SqliteConnection(connectionString);
        await db.OpenAsync(ct);
        var cmd = db.CreateCommand();
        cmd.CommandText = Schema;
        await cmd.ExecuteNonQueryAsync(ct);
        return db;
    }
}
