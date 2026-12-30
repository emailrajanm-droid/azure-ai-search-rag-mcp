using System.ClientModel;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Azure;
using Azure.Search.Documents;
using OpenAI;
using OpenAI.Chat;
using OpenAI.Embeddings;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>();
builder.WebHost.UseUrls("http://localhost:5100");
var appInsightsConnectionString =
    builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]
    ?? builder.Configuration["ApplicationInsights:ConnectionString"];
if (string.IsNullOrWhiteSpace(appInsightsConnectionString))
{
    throw new InvalidOperationException(
        "Set ApplicationInsights:ConnectionString in User Secrets or " +
        "APPLICATIONINSIGHTS_CONNECTION_STRING in the environment.");
}

builder.Services.AddOpenTelemetry().UseAzureMonitor(options =>
{
    options.ConnectionString = appInsightsConnectionString;
});
builder.Services.ConfigureOpenTelemetryTracerProvider(
    (_, tracing) => tracing.AddSource(TroubleshootingSearchService.InstrumentationName));
builder.Services.ConfigureOpenTelemetryMeterProvider(
    (_, metrics) => metrics.AddMeter(TroubleshootingSearchService.InstrumentationName));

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
