using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using OpenAI.Embeddings;

public sealed record SearchEntry(int Id, string Title, string Content);

public sealed class TroubleshootingSearchService(EmbeddingClient embedder, SearchClient search)
{
    private const int SemanticCandidateCount = 50;
    private const string SemanticConfigurationName = "troubleshooting-semantic";

    public async Task<IReadOnlyList<SearchEntry>> SearchAsync(
        string question, int resultCount, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(resultCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            resultCount, SemanticCandidateCount);

        OpenAIEmbedding embedding = await embedder.GenerateEmbeddingAsync(
            question, cancellationToken: ct);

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

        return entries;
    }
}
