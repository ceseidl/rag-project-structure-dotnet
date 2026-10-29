English | [Português](README.pt-BR.md)

# rag-project-structure-dotnet

Companion repository for the article "Structure of a RAG project in
.NET: where each stage of the pipeline lives". It is a small .NET 10
solution whose point is not the RAG itself, but **where each part
goes**: ingestion, chunking, embeddings, vector store, retrieval,
prompt, LLM call and API, plus configuration, secrets, logs and
tests by stage.

The previous article, "RAG in .NET: Answers Based on Your Own Data,
Step by Step" (repository `rag-dotnet`), covers the RAG step by step.
This one covers the boundaries: when retrieval fails you know which
class, which test and which log to look at, and swapping the model
or the vector store is a configuration change.

**It runs offline and deterministically, with no API key**: a hashing
embedding generator and an extractive chat client (both fakes) stand
in for the models behind the `Microsoft.Extensions.AI` interfaces.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (built with
  10.0.403)
- Nothing else. Ollama or Azure OpenAI are optional (see below).

## How to run

```bash
dotnet build
dotnet test
dotnet run --project src/Rag.Host -- ask "What is the minimum order for delivery?"
dotnet run --project src/Rag.Host -- eval
dotnet run --project src/Rag.Host            # HTTP API, POST /ask
```

The corpus is a fictional pizza chain handbook in `data/docs` (refunds,
delivery zones, oven, allergens, opening hours) and the golden
questions are in `data/eval/questions.json`.

## Expected output (real, captured on Windows 11)

Logs go to stderr, the answer to stdout:

```text
$ dotnet run --project src/Rag.Host -- ask "What is the minimum order for delivery?"
info: Rag.Pipeline.IndexingPipeline[0] Indexed 15 chunks from 5 docs with hashing-512
info: Rag.Pipeline.Retrieval.Retriever[0] Retrieved 3/3 chunks, top 0.92
The minimum order for delivery is 30 reais. [1]
  [1] delivery-zones#2   0.92
  [2] opening-hours#2    0.41
  [3] refunds#0          0.28

$ dotnet run --project src/Rag.Host -- ask "What is the wifi password?"
info: Rag.Pipeline.IndexingPipeline[0] Indexed 15 chunks from 5 docs with hashing-512
info: Rag.Pipeline.Retrieval.Retriever[0] Retrieved 0/3 chunks, top 0.00
I don't know.
```

Retrieval measured on its own, no LLM involved:

```text
$ dotnet run --project src/Rag.Host -- eval 2>/dev/null
rank  question
   1  When is the delivery fee refunded?
   1  When is a missing item refunded?
   2  Who handles chargebacks?
   1  What is the delivery radius of a store?
   1  What happens to the radius during rain?
   1  What is the minimum order for delivery?
   1  What temperature must the oven stone reach?
   1  Who pays the technician visit?
   1  Does the pesto contain nuts?
   1  What happens when an allergen label is missing?
   1  When is the last order on Christmas Eve?
   1  Can staff accept late orders by phone?
hit rate 100 %, MRR 0.96
```

Swapping the vector store is configuration. Ingestion is a separate
command; `ask` reuses the persisted index:

```text
$ dotnet run --project src/Rag.Host -- ingest --VectorStore:Provider=Sqlite
info: Rag.Pipeline.IndexingPipeline[0] Indexed 15 chunks from 5 docs with hashing-512

$ dotnet run --project src/Rag.Host -- ask "Who pays the technician visit?" --VectorStore:Provider=Sqlite
info: Rag.Pipeline.Retrieval.Retriever[0] Retrieved 1/3 chunks, top 0.32
The technician visit is paid by the franchise, not by the store. [1]
  [1] oven#2             0.32

$ dotnet run --project src/Rag.Host -- ask "Who pays the technician visit?" --VectorStore:Provider=Sqlite --Ai:Dimensions=256
error: Index built with 'hashing-512', query uses 'hashing-256'. Re-run ingestion.
```

Tests: `22 passed` (`dotnet test`).

## Structure

```text
src/
  Rag.Pipeline/            stages as folders, abstractions only
    Ingestion/             IDocumentSource, MarkdownFolderSource
    Chunking/              IChunker, SectionChunker
    Embeddings/            Embedder (over IEmbeddingGenerator)
    VectorStore/           IChunkIndex port, InMemoryChunkIndex
    Retrieval/             Retriever (top-k + MinScore)
    Prompting/             PromptBuilder (prompt is code)
    Generation/            AnswerGenerator (over IChatClient)
    Evaluation/            RetrievalEvaluator (hit rate, MRR)
    IndexingPipeline.cs    read, chunk, embed, store
    QueryPipeline.cs       retrieve, prompt, generate
  Rag.Adapters.Offline/    fakes: hashing embeddings, extractive chat
  Rag.Adapters.Sqlite/     SqliteChunkIndex (Microsoft.Data.Sqlite)
  Rag.Adapters.OpenAI/     Ollama / Azure OpenAI (OpenAI-compatible)
  Rag.Host/                composition root: config, DI, CLI, API
tests/Rag.Tests/           one folder per stage
data/docs, data/eval/      corpus and golden questions
```

The rule: **a stage is a folder; a dependency is a project**. Stages
that only need abstractions live as folders in `Rag.Pipeline`. Anything
that brings a package (a provider SDK, a database driver) is a separate
project, so the compiler, and the test in `tests/Rag.Tests/Architecture`,
keep it out of the pipeline.

| Python layout (common) | This repository |
| --- | --- |
| `src/ingestion`, `src/chunking`... | folders in `Rag.Pipeline` |
| `src/vectordb` | `IChunkIndex` + one project per real store |
| `config.yaml` | `appsettings.json` + Options validated on start |
| `.env` | `dotnet user-secrets` / environment variables |
| `logs/` | `ILogger<T>`, filtered by stage namespace |
| `tests/` | `tests/Rag.Tests/<Stage>/` |
| `main.py` | `Rag.Host` (CLI and Minimal API) |

## Notes

- **The fakes are not models.** `HashingEmbeddingGenerator` has no
  semantics (bag of words hashed into a vector) and
  `ExtractiveChatClient` copies the source sentence that shares most
  words with the question. They test the plumbing, deterministically.
- **Ollama** (not needed to run anything here): start Ollama, pull
  `nomic-embed-text` and `qwen2.5:3b`, then add `--environment Ollama`
  (loads `appsettings.Ollama.json`). Re-run `ingest`: vectors from two
  models are not comparable, and the retriever refuses a mixed index.
- **Azure OpenAI**: fill `appsettings.AzureOpenAI.json` and pass the
  key as the environment variable `Ai__ApiKey`. `dotnet user-secrets`
  is loaded only in the `Development` environment. Without the key the
  app stops at startup with `Ai:ApiKey is required`.
- **Logs per stage**: `--Logging:LogLevel:Rag.Pipeline.Retrieval=Debug`
  prints every candidate chunk and score, and nothing else changes.
  Questions are never logged: they may contain personal data.
- **Invalid configuration fails fast**, also in CLI mode (which never
  starts the host, so `ValidateOnStart` is triggered explicitly via
  `IStartupValidator`).
- The SQLite store does brute-force cosine search over BLOBs: fine for
  thousands of chunks. For more, use a real vector database behind the
  same `IChunkIndex` (the previous article uses
  `Microsoft.Extensions.VectorData` for that).

## License

MIT.
