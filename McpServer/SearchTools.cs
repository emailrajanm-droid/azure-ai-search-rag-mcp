using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

[McpServerToolType]
public class SearchTools
{
    [McpServerTool(Name = "search_troubleshooting")]
    [Description("Searches the troubleshooting guide")]
    public static async Task<string> Search(
        string question, TroubleshootingSearchService searchService, CancellationToken ct) =>
        JsonSerializer.Serialize(await searchService.SearchAsync(question, 1, ct));
}
