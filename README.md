<<<<<<< HEAD
# RagChat

RagChat is a local retrieval-augmented chat demo. A document-ingestion job
extracts troubleshooting content from a DOCX file, chunks it, creates
embeddings, and uploads the chunks to Azure AI Search. A small web UI sends a
question to a local Ollama chat model. Before answering, the UI calls an MCP
server, which creates a query embedding and searches that index for relevant
content. The model is instructed to answer only from the retrieved context.

## Architecture

```text
DocIngestion (one-shot job)
  -> reads troubleshooting.docx
  -> Azure OpenAI embeddings
  -> creates/updates Azure AI Search index and uploads chunks

Browser
  -> WebUI (ASP.NET Core, http://localhost:5200)
      -> MCP server (ASP.NET Core, http://localhost:5100/mcp)
          -> Azure OpenAI embeddings
          -> Azure AI Search (troubleshooting-index)
      -> Ollama chat API (http://localhost:11434/v1, llama3.2)
```

The MCP server exposes the `search_troubleshooting` tool. The WebUI calls that
tool, passes its text results and the question to Ollama, then displays the
answer. Run the ingestion job before asking questions so the index contains
documents.

## Prerequisites

- .NET 10 SDK
- An Azure OpenAI resource with an embeddings deployment
- An Azure AI Search service
- [Ollama](https://ollama.com/) running locally with the `llama3.2` model

The included source document is `DocIngestion/troubleshooting.docx`. The
ingestion job creates or updates an index named `troubleshooting-index` with
these fields:

| Field | Purpose |
|---|---|
| `id` | Document key generated for each chunk |
| `title` | Section or error heading |
| `content` | Searchable chunk text returned as context |
| `source` | Source filename, filterable |
| `chunkNumber` | Chunk order, sortable |
| `ingestedAt` | Ingestion timestamp, filterable |
| `embedding` | Vector field sized from the embedding model output |

The index uses an HNSW vector profile. The embedding deployment used for
ingestion and query-time search must produce vectors with matching dimensions.
The document reader processes Word paragraphs, starts sections at Word
headings or lines beginning with an error number (for example, `Error 1:`),
and splits long sections into approximately 2,000-character chunks with 200
characters of overlap.

## Configuration

The ingestion job and MCP server each read Azure credentials from their own
.NET User Secrets stores. From the repository root, set the values for your
own resources in **both projects**:

```powershell
dotnet user-secrets --project DocIngestion set "OpenAI:Endpoint" "https://YOUR-RESOURCE.openai.azure.com/"
dotnet user-secrets --project DocIngestion set "OpenAI:Deployment" "YOUR-EMBEDDING-DEPLOYMENT"
dotnet user-secrets --project DocIngestion set "OpenAI:Key" "YOUR-AZURE-OPENAI-KEY"
dotnet user-secrets --project DocIngestion set "Search:Endpoint" "https://YOUR-SEARCH-SERVICE.search.windows.net"
dotnet user-secrets --project DocIngestion set "Search:Key" "YOUR-AZURE-SEARCH-KEY"

dotnet user-secrets --project McpServer set "OpenAI:Endpoint" "https://YOUR-RESOURCE.openai.azure.com/"
dotnet user-secrets --project McpServer set "OpenAI:Deployment" "YOUR-EMBEDDING-DEPLOYMENT"
dotnet user-secrets --project McpServer set "OpenAI:Key" "YOUR-AZURE-OPENAI-KEY"
dotnet user-secrets --project McpServer set "Search:Endpoint" "https://YOUR-SEARCH-SERVICE.search.windows.net"
dotnet user-secrets --project McpServer set "Search:Key" "YOUR-AZURE-SEARCH-KEY"
```

`OpenAI:Deployment` must identify the same embedding deployment for ingestion
and search. The index name is fixed in the ingestion job and MCP server as
`troubleshooting-index`. Do not commit credentials or replace the placeholders
with real keys in this README.

The chat service is configured in `WebUI/Program.cs` to use the OpenAI-compatible
Ollama endpoint `http://localhost:11434/v1` and model `llama3.2`. Start Ollama
locally and make that model available before using the UI.

## Run the local demo

1. Configure User Secrets as shown above. The Azure OpenAI and Azure AI Search
   credentials are needed by both `DocIngestion` and `McpServer`.

2. From the repository root, run the one-shot ingestion job:

   ```powershell
   dotnet run --project DocIngestion
   ```

   It reads the included DOCX, creates embeddings, creates or updates the
   search index, uploads the chunks, and exits. A failed ingestion is logged
   and returns a non-zero process exit code. The job currently reads the
   bundled `DocIngestion/troubleshooting.docx`; replacing that input requires
   rebuilding/running the project so the updated file is copied to its output.

   Re-running ingestion updates documents by their chunk-number-based IDs.
   If a replacement document produces fewer chunks, older trailing chunks
   aren't automatically deleted from the index.

3. Start Ollama and fetch the configured chat model:

   ```powershell
   ollama pull llama3.2
   ```

4. In a terminal at the repository root, start the MCP server:

   ```powershell
   dotnet run --project McpServer --no-launch-profile
   ```

5. In a second terminal at the repository root, start the web app:

   ```powershell
   dotnet run --project WebUI --no-launch-profile
   ```

6. Open [http://localhost:5200](http://localhost:5200), enter a question, and
   select **Ask**. For example:

   > Why do I get a CORS error?

   If the retrieved context does not contain the answer, the model is
   instructed to say it does not know.

## Build

Build either project from the repository root:

```powershell
dotnet build DocIngestion
dotnet build McpServer
dotnet build WebUI
```

The services and their external dependencies must be running/configured for an
end-to-end demo; building the projects alone does not test the Azure Search,
embedding, or Ollama integrations.
=======
# azure-ai-search-rag-mcp
RAG troubleshooting assistant built with .NET 10, Azure AI Search and MCP. It ingests a Word guide, creates embeddings, runs hybrid search and answers questions using an LLM.
>>>>>>> 69c6ee5e4d9ec332d121ea9dd1f4d3bf4dd9e5da
