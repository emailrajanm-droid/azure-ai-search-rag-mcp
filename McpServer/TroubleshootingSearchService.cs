using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using OpenAI.Embeddings;

public sealed record SearchEntry(int Id, string Title, string Content);

public sealed class TroubleshootingSearchService(EmbeddingClient embedder, SearchClient search)
{
    public async Task<IReadOnlyList<SearchEntry>> SearchAsync(
        string question, int resultCount, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(resultCount);

        OpenAIEmbedding embedding = await embedder.GenerateEmbeddingAsync(
            question, cancellationToken: ct);

        var options = new SearchOptions
        {
            Size = resultCount,
            Select = { "title", "content" },
            VectorSearch = new()
            {
                Queries =
                {
                    new VectorizedQuery(embedding.ToFloats())
                    {
                        KNearestNeighborsCount = resultCount,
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
            entries.Add(new SearchEntry(
                entries.Count + 1,
                hit.Document.GetString("title") ?? "Untitled error entry",
                hit.Document.GetString("content") ?? string.Empty));
        }

        return entries;
    }
}
