using System.ClientModel;
using Azure;
using Azure.Search.Documents;
using OpenAI;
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

builder.Services.AddMcpServer().WithHttpTransport().WithTools<SearchTools>();

var app = builder.Build();
app.MapMcp("/mcp");
app.Run();
