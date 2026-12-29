using System.ComponentModel;
using System.Text.Json;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using ModelContextProtocol.Server;
using OpenAI.Embeddings;

[McpServerToolType]
public class SearchTools
{
    [McpServerTool(Name = "search_troubleshooting")]
    [Description("Searches the troubleshooting guide")]
    public static async Task<string> Search(
        string question, EmbeddingClient embedder, SearchClient search, CancellationToken ct)
    {
        OpenAIEmbedding embedding = await embedder.GenerateEmbeddingAsync(question, cancellationToken: ct);

        // Hybrid search: keywords and vectors together
        var options = new SearchOptions
        {
            Size = 1,
            Select = { "title", "content" },
            VectorSearch = new()
            {
                Queries =
                {
                    new VectorizedQuery(embedding.ToFloats())
                    {
                        KNearestNeighborsCount = 1,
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

        return JsonSerializer.Serialize(entries);
    }

    private sealed record SearchEntry(int Id, string Title, string Content);
}
