[English](README.md) | Português

# rag-project-structure-dotnet

Repositório do artigo "Estrutura de um projeto RAG em .NET: onde fica
cada etapa do pipeline". É uma solução .NET 10 pequena cujo foco não é
o RAG em si, e sim **onde cada parte mora**: ingestão, chunking,
embeddings, vector store, recuperação, prompt, chamada ao LLM e API,
além de configuração, segredos, logs e testes por etapa.

O artigo anterior, "RAG em .NET: Respostas Baseadas nos Seus Dados,
Passo a Passo" (repositório `rag-dotnet`), mostra o RAG passo a passo.
Este mostra as fronteiras: quando a recuperação falha você sabe em qual
classe, qual teste e qual log olhar, e trocar de modelo ou de vector
store é mudança de configuração.

**Roda offline e de forma determinística, sem chave de API**: um
gerador de embeddings por hashing e um chat client extrativo (os dois
são fakes) ocupam o lugar dos modelos atrás das interfaces do
`Microsoft.Extensions.AI`.

## Requisitos

- [SDK do .NET 10](https://dotnet.microsoft.com/download) (feito com
  o 10.0.403)
- Nada mais. Ollama e Azure OpenAI são opcionais (veja abaixo).

## Como rodar

```bash
dotnet build
dotnet test
dotnet run --project src/Rag.Host -- ask "What is the minimum order for delivery?"
dotnet run --project src/Rag.Host -- eval
dotnet run --project src/Rag.Host            # API HTTP, POST /ask
```

O corpus é o manual fictício de uma rede de pizzarias em `data/docs`
(estornos, áreas de entrega, forno, alergênicos, horários), em inglês
como todo o código, e as perguntas de referência estão em
`data/eval/questions.json`.

## Saída esperada (real, capturada no Windows 11)

Os logs vão para o stderr e a resposta para o stdout:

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

A recuperação medida sozinha, sem LLM:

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

Trocar o vector store é configuração. A ingestão é um comando à parte;
o `ask` reaproveita o índice persistido:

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

Testes: `22 aprovados` (`dotnet test`).

## Estrutura

```text
src/
  Rag.Pipeline/            etapas como pastas, só abstrações
    Ingestion/             IDocumentSource, MarkdownFolderSource
    Chunking/              IChunker, SectionChunker
    Embeddings/            Embedder (sobre IEmbeddingGenerator)
    VectorStore/           porta IChunkIndex, InMemoryChunkIndex
    Retrieval/             Retriever (top-k + MinScore)
    Prompting/             PromptBuilder (prompt é código)
    Generation/            AnswerGenerator (sobre IChatClient)
    Evaluation/            RetrievalEvaluator (hit rate, MRR)
    IndexingPipeline.cs    ler, quebrar, vetorizar, gravar
    QueryPipeline.cs       recuperar, montar prompt, gerar
  Rag.Adapters.Offline/    fakes: embeddings por hashing, chat extrativo
  Rag.Adapters.Sqlite/     SqliteChunkIndex (Microsoft.Data.Sqlite)
  Rag.Adapters.OpenAI/     Ollama / Azure OpenAI (compatível com OpenAI)
  Rag.Host/                composition root: config, DI, CLI, API
tests/Rag.Tests/           uma pasta por etapa
data/docs, data/eval/      corpus e perguntas de referência
```

A regra: **etapa é pasta; dependência é projeto**. Etapas que só
precisam de abstrações são pastas em `Rag.Pipeline`. O que traz pacote
(SDK de provedor, driver de banco) vira projeto separado, e aí o
compilador, e o teste em `tests/Rag.Tests/Architecture`, mantêm isso
fora do pipeline.

| Layout Python (comum) | Este repositório |
| --- | --- |
| `src/ingestion`, `src/chunking`... | pastas em `Rag.Pipeline` |
| `src/vectordb` | `IChunkIndex` + um projeto por store real |
| `config.yaml` | `appsettings.json` + Options validadas no start |
| `.env` | `dotnet user-secrets` / variáveis de ambiente |
| `logs/` | `ILogger<T>`, filtrado pelo namespace da etapa |
| `tests/` | `tests/Rag.Tests/<Etapa>/` |
| `main.py` | `Rag.Host` (CLI e Minimal API) |

## Notas

- **Os fakes não são modelos.** O `HashingEmbeddingGenerator` não tem
  semântica (saco de palavras com hashing) e o `ExtractiveChatClient`
  copia a frase da fonte que mais compartilha palavras com a pergunta.
  Eles testam o encanamento, de forma determinística.
- **Ollama** (não é preciso para rodar nada aqui): suba o Ollama, baixe
  `nomic-embed-text` e `qwen2.5:3b` e acrescente `--environment Ollama`
  (carrega o `appsettings.Ollama.json`). Rode o `ingest` de novo:
  vetores de dois modelos não são comparáveis e o retriever recusa um
  índice misturado.
- **Azure OpenAI**: preencha o `appsettings.AzureOpenAI.json` e passe a
  chave pela variável de ambiente `Ai__ApiKey`. O `dotnet user-secrets`
  só é carregado no ambiente `Development`. Sem a chave, a aplicação
  para no start com `Ai:ApiKey is required`.
- **Logs por etapa**: `--Logging:LogLevel:Rag.Pipeline.Retrieval=Debug`
  mostra cada chunk candidato e seu score, sem mudar mais nada. A
  pergunta nunca vai para o log: pode conter dado pessoal.
- **Configuração inválida falha cedo**, também no modo CLI (que nunca
  inicia o host; por isso o `ValidateOnStart` é disparado de forma
  explícita via `IStartupValidator`).
- O store SQLite faz busca por cosseno em força bruta sobre BLOBs: serve
  para milhares de chunks. Para mais, use um banco vetorial de verdade
  atrás do mesmo `IChunkIndex` (o artigo anterior usa
  `Microsoft.Extensions.VectorData` para isso).

## Licença

MIT.
