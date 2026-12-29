using System.ClientModel;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using OpenAI;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>();
builder.WebHost.UseUrls("http://localhost:5200");

var chat = new ChatClient(
    "llama3.2",
    new ApiKeyCredential("ollama"),
    new OpenAIClientOptions { Endpoint = new Uri("http://localhost:11434/v1") });
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/ask", async (Ask ask, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(ask.Question)) return Results.BadRequest("Enter a question.");

    // 1. Call the MCP tool, which embeds the question and searches
    await using var mcp = await McpClient.CreateAsync(
        new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri("http://localhost:5100/mcp")
        }), cancellationToken: ct);

    var result = await mcp.CallToolAsync("search_troubleshooting",
        new Dictionary<string, object?> { ["question"] = ask.Question }, cancellationToken: ct);

    if (result.IsError == true) return Results.Problem("Search failed. Check the McpServer log.");
    var searchJson = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(b => b.Text));
    var sources = JsonSerializer.Deserialize<List<SearchEntry>>(searchJson)
        ?? throw new InvalidOperationException("The search server returned an invalid response.");
    var context = string.Join("\n\n", sources.Select(source =>
        $"[{source.Id}] {source.Title}\n{source.Content}"));

    // 2. Send the question and search results to the LLM
    ChatCompletion reply = await chat.CompleteChatAsync(
        [
            new SystemChatMessage(
                "Answer only from the context. Cite every factual claim with the matching source label, " +
                "for example [1]. Use only labels present in the context. If the answer is not there, say you don't know."),
            new UserChatMessage($"Context:\n{context}\n\nQuestion: {ask.Question}")
        ], cancellationToken: ct);

    return Results.Ok(new
    {
        answer = reply.Content[0].Text,
        sources = sources.Select(source => new { source.Id, source.Title })
    });
});

app.Run();

record Ask(string Question);
record SearchEntry(int Id, string Title, string Content);
