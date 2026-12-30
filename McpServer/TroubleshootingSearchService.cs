using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using OpenAI.Embeddings;

public sealed record SearchEntry(int Id, string Title, string Content);

public sealed class TroubleshootingSearchService(
    EmbeddingClient embedder,
    SearchClient search,
    IConfiguration configuration,
    ILogger<TroubleshootingSearchService> logger)
{
    private const int SemanticCandidateCount = 50;
    private const string SemanticConfigurationName = "troubleshooting-semantic";
    public const string InstrumentationName = "RagChat.McpServer";
    private static readonly ActivitySource ActivitySource = new(InstrumentationName);
    private static readonly Meter Meter = new(InstrumentationName);
    private static readonly Histogram<double> EmbeddingDuration =
        Meter.CreateHistogram<double>("rag.embedding.duration", "ms");
    private static readonly Histogram<double> AzureSearchDuration =
        Meter.CreateHistogram<double>("rag.azure_search.duration", "ms");
    private static readonly Counter<long> EmbeddingTokens =
        Meter.CreateCounter<long>("rag.embedding.input_tokens", "tokens");
    private static readonly Counter<double> EstimatedEmbeddingCost =
        Meter.CreateCounter<double>("rag.embedding.estimated_cost", "USD");

    public async Task<IReadOnlyList<SearchEntry>> SearchAsync(
        string question, int resultCount, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(resultCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            resultCount, SemanticCandidateCount);

        using var searchActivity = ActivitySource.StartActivity("rag.search");

        var embeddingStarted = Stopwatch.GetTimestamp();
        using var embeddingActivity = ActivitySource.StartActivity(
            "rag.embedding", ActivityKind.Client);
        OpenAIEmbeddingCollection embeddingResponse = await embedder.GenerateEmbeddingsAsync(
            [question], cancellationToken: ct);
        var embeddingDurationMs = Stopwatch.GetElapsedTime(embeddingStarted).TotalMilliseconds;
        OpenAIEmbedding embedding = embeddingResponse[0];
        var embeddingTokenCount = embeddingResponse.Usage.InputTokenCount;
        EmbeddingDuration.Record(embeddingDurationMs);
        EmbeddingTokens.Add(embeddingTokenCount);
        embeddingActivity?.SetTag("gen_ai.operation.name", "embeddings");
        embeddingActivity?.SetTag("gen_ai.usage.input_tokens", embeddingTokenCount);
        embeddingActivity?.SetTag("rag.embedding.duration_ms", embeddingDurationMs);

        decimal? embeddingCostUsd = null;
        var embeddingUsdPerMillionTokens =
            configuration.GetValue<decimal?>("Telemetry:Cost:EmbeddingInputUsdPerMillionTokens");
        if (embeddingUsdPerMillionTokens is decimal rate)
        {
            embeddingCostUsd = embeddingTokenCount * rate / 1_000_000m;
            EstimatedEmbeddingCost.Add((double)embeddingCostUsd.Value);
            embeddingActivity?.SetTag("rag.embedding.cost_usd", (double)embeddingCostUsd.Value);
        }

        var options = new SearchOptions
        {
            Size = SemanticCandidateCount,
            QueryType = SearchQueryType.Semantic,
            Select = { "title", "content" },
            SemanticSearch = new SemanticSearchOptions
            {
                SemanticConfigurationName = SemanticConfigurationName
            },
            VectorSearch = new()
            {
                Queries =
                {
                    new VectorizedQuery(embedding.ToFloats())
                    {
                        KNearestNeighborsCount = SemanticCandidateCount,
                        Fields = { "embedding" }
                    }
                }
            }
        };

        var azureSearchStarted = Stopwatch.GetTimestamp();
        using var azureSearchActivity = ActivitySource.StartActivity(
            "azure.search.query", ActivityKind.Client);
        SearchResults<SearchDocument> results =
            await search.SearchAsync<SearchDocument>(question, options, ct);

        var entries = new List<SearchEntry>();
        await foreach (var hit in results.GetResultsAsync())
        {
            if (entries.Count == resultCount) break;

            entries.Add(new SearchEntry(
                entries.Count + 1,
                hit.Document.GetString("title") ?? "Untitled error entry",
                hit.Document.GetString("content") ?? string.Empty));
        }

        var azureSearchDurationMs = Stopwatch.GetElapsedTime(azureSearchStarted).TotalMilliseconds;
        AzureSearchDuration.Record(azureSearchDurationMs);
        azureSearchActivity?.SetTag("db.system.name", "azure_ai_search");
        azureSearchActivity?.SetTag("db.operation.name", "search");
        azureSearchActivity?.SetTag("rag.search.result_count", entries.Count);
        azureSearchActivity?.SetTag("rag.azure_search.duration_ms", azureSearchDurationMs);
        searchActivity?.SetTag("rag.embedding.duration_ms", embeddingDurationMs);
        searchActivity?.SetTag("rag.azure_search.duration_ms", azureSearchDurationMs);
        searchActivity?.SetTag("rag.search.result_count", entries.Count);
        searchActivity?.SetTag("gen_ai.usage.input_tokens", embeddingTokenCount);
        searchActivity?.SetTag("rag.embedding.cost_usd", embeddingCostUsd is decimal cost
            ? (double)cost
            : null);

        logger.LogInformation(
            "RAG search completed. TraceId={TraceId} EmbeddingDurationMs={EmbeddingDurationMs} " +
            "EmbeddingInputTokens={EmbeddingInputTokens} EmbeddingCostUsd={EmbeddingCostUsd} " +
            "AzureSearchDurationMs={AzureSearchDurationMs} SearchResultCount={SearchResultCount}",
            Activity.Current?.TraceId.ToString(),
            embeddingDurationMs,
            embeddingTokenCount,
            embeddingCostUsd,
            azureSearchDurationMs,
            entries.Count);

        return entries;
    }
}
