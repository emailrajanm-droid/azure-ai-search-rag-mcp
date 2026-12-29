using System.ComponentModel;
using System.Text;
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
            Size = 3,
            Select = { "title", "content" },
            VectorSearch = new()
            {
                Queries =
                {
                    new VectorizedQuery(embedding.ToFloats())
                    {
                        KNearestNeighborsCount = 3,
                        Fields = { "embedding" }
                    }
                }
            }
        };

        SearchResults<SearchDocument> results =
            await search.SearchAsync<SearchDocument>(question, options, ct);

        var text = new StringBuilder();
        await foreach (var hit in results.GetResultsAsync())
            text.AppendLine(hit.Document.GetString("content")).AppendLine("---");
        return text.ToString();
    }
}
