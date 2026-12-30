using System.ClientModel;
using Azure;
using Azure.Identity;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using OpenAI;
using OpenAI.Embeddings;

// Runs the document-ingestion job once as a hosted background service.
public class Worker(IConfiguration config, ILogger<Worker> logger,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    private const string SemanticConfigurationName = "troubleshooting-semantic";

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await IngestAsync(ct);
        }
        catch (Exception ex)
        {
            // Failures are logged and surfaced through the process exit code.
            logger.LogError(ex, "Ingestion failed");
            Environment.ExitCode = 1;
        }
        finally
        {
            // This worker is a one-shot job, so stop the host after it finishes.
            lifetime.StopApplication();
        }
    }

    private async Task IngestAsync(CancellationToken ct)
    {
        // Centralizes configuration access so missing secrets or settings fail early
        // with a clear error naming the exact configuration key.
        string Setting(string key) =>
            config[key] ?? throw new InvalidOperationException($"Missing setting: {key}");

        // The DOCX is copied to the application output directory by the project file.
        var path = Path.Combine(AppContext.BaseDirectory, "troubleshooting.docx");
        var source = Path.GetFileName(path);

        // 1. Extract and chunk
        var chunks = DocumentReader.ReadChunks(path);
        if (chunks.Count == 0) throw new InvalidOperationException("No chunks found.");
        logger.LogInformation("Created {Count} chunks", chunks.Count);

        // 2. Generate embeddings for every chunk.
        // The Azure/OpenAI-compatible endpoint returns one vector in the same order as the input chunks.
        var embedder = new EmbeddingClient(
            Setting("OpenAI:Deployment"),
            new ApiKeyCredential(Setting("OpenAI:Key")),
            new OpenAIClientOptions
            {
                Endpoint = new Uri(new Uri(Setting("OpenAI:Endpoint")), "/openai/v1/")
            });

        OpenAIEmbeddingCollection embeddings = await embedder.GenerateEmbeddingsAsync(
            chunks.Select(c => c.Content), cancellationToken: ct);
        // 3. Create the index if needed, or update its definition if it already exists.
        // The vector field dimensions must match the embedding model's output dimensions.
        var endpoint = new Uri(Setting("Search:Endpoint"));
        var credential = new AzureKeyCredential(Setting("Search:Key"));
        const string indexName = "troubleshooting-index";

        var index = new SearchIndex(indexName)
        {
            Fields =
            {
                new SimpleField("id", SearchFieldDataType.String) { IsKey = true },
                new SearchableField("title"),
                new SearchableField("content"),
                new SimpleField("source", SearchFieldDataType.String) { IsFilterable = true },
                new SimpleField("chunkNumber", SearchFieldDataType.Int32) { IsSortable = true },
                new SimpleField("ingestedAt", SearchFieldDataType.DateTimeOffset) { IsFilterable = true },
                new VectorSearchField("embedding",
                    embeddings[0].ToFloats().Length, "vector-profile")
            },
            VectorSearch = new VectorSearch
            {
                Algorithms = { new HnswAlgorithmConfiguration("hnsw") },
                Profiles = { new VectorSearchProfile("vector-profile", "hnsw") }
            },
            SemanticSearch = new SemanticSearch
            {
                Configurations =
                {
                    new SemanticConfiguration(
                        SemanticConfigurationName,
                        new SemanticPrioritizedFields
                        {
                            TitleField = new SemanticField("title"),
                            ContentFields = { new SemanticField("content") }
                        })
                }
            }
        };

        await new SearchIndexClient(endpoint, credential)
            .CreateOrUpdateIndexAsync(index, cancellationToken: ct);

        // 4. Store each chunk in Azure AI Search.
        // Fixed document IDs make repeated runs update existing records instead of duplicating them.
        var documents = chunks.Select((c, i) => new Dictionary<string, object>
        {
            ["id"] = $"troubleshooting-{i}",
            ["title"] = c.Title,
            ["content"] = c.Content,
            ["source"] = source,
            ["chunkNumber"] = i,
            ["ingestedAt"] = DateTimeOffset.UtcNow,
            ["embedding"] = embeddings[i].ToFloats().ToArray()
        }).ToList();

        var search = new SearchClient(endpoint, indexName, credential);
        var result = await search.MergeOrUploadDocumentsAsync(
            documents,
            new IndexDocumentsOptions { ThrowOnAnyError = true },
            ct);

        logger.LogInformation("Stored {Count} chunks", result.Value.Results.Count);
    }
}