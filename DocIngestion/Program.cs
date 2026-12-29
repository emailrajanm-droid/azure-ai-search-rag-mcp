// Create the standard .NET host and load local configuration, including user secrets.
var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddUserSecrets<Program>();

// Register the one-shot ingestion worker as the application's hosted service.
builder.Services.AddHostedService<Worker>();
builder.Build().Run();