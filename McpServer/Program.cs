using System.ClientModel;
using Azure;
using Azure.Search.Documents;
using OpenAI;
using OpenAI.Chat;
using OpenAI.Embeddings;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>();
builder.WebHost.UseUrls("http://localhost:5100");
var c = builder.Configuration;
string Setting(string key) => c[key] ?? throw new InvalidOperationException($"Missing setting: {key}");

builder.Services.AddSingleton(new EmbeddingClient(
    Setting("OpenAI:Deployment"),
    new ApiKeyCredential(Setting("OpenAI:Key")),
    new OpenAIClientOptions { Endpoint = new Uri(new Uri(Setting("OpenAI:Endpoint")), "/openai/v1/") }));

builder.Services.AddSingleton(new SearchClient(
    new Uri(Setting("Search:Endpoint")), "troubleshooting-index",
    new AzureKeyCredential(Setting("Search:Key"))));
builder.Services.AddSingleton(new ChatClient(
    "llama3.2",
    new ApiKeyCredential("ollama"),
    new OpenAIClientOptions
    {
        Endpoint = new Uri("http://localhost:11434/v1")
    }));
builder.Services.AddSingleton<TroubleshootingSearchService>();
builder.Services.AddSingleton<SearchEvaluationService>();

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<SearchTools>()
    .WithTools<SearchEvaluationTools>();

var app = builder.Build();
app.MapMcp("/mcp");
app.Run();
