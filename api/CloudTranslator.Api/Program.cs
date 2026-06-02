using Azure.Monitor.OpenTelemetry.AspNetCore;
using CloudTranslator.Agents;
using CloudTranslator.Api;
using CloudTranslator.Domain;
using CloudTranslator.Knowledge;
using CloudTranslator.Memory;

var builder = WebApplication.CreateBuilder(args);

// ---- JSON: camelCase + enums as strings so the wire shape matches the TS frontend ----
builder.Services.ConfigureHttpJsonOptions(options =>
{
    var defaults = RunJsonOptions.CreateDefault();
    options.SerializerOptions.PropertyNamingPolicy = defaults.PropertyNamingPolicy;
    options.SerializerOptions.DictionaryKeyPolicy = defaults.DictionaryKeyPolicy;
    options.SerializerOptions.DefaultIgnoreCondition = defaults.DefaultIgnoreCondition;
    foreach (var converter in defaults.Converters)
    {
        options.SerializerOptions.Converters.Add(converter);
    }
});

// ---- Configuration: bind Foundry options (env: FOUNDRY__*) ----
builder.Services.Configure<FoundryOptions>(builder.Configuration.GetSection("Foundry"));
builder.Services.AddSingleton(sp =>
{
    var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<FoundryOptions>>().Value;
    // In Development, prefer DefaultAzureCredential so azd-logged-in users can run locally.
    if (builder.Environment.IsDevelopment())
    {
        opts.UseManagedIdentity = false;
    }
    return new FoundryClientFactory(opts);
});

// ---- Phase 1.0 services: in-memory run store + stub orchestrator ----
// Phase 1.1 swaps these for CosmosRunStore + FoundryRunOrchestrator.
// Use an explicit factory so DI doesn't pick the greediest constructor
// (InMemoryRunStore(IEnumerable<Run>)) and inject an empty seed — that would
// produce a store with zero runs even though RunSeedData.Build() returns four.
//
// Phase E backfill: seeded runs in RunSeedData.cs ship without a baked
// `DiagramMermaid` (they were authored before the live orchestrator existed).
// Generate one on the fly for any completed seed that has a Mapping but no
// diagram, so the dashboard's pre-rendered run pages show a real architecture
// diagram instead of an empty section.
builder.Services.AddSingleton<IRunStore>(_ =>
{
    var seed = RunSeedData.Build().Select(run =>
    {
        if (!string.IsNullOrWhiteSpace(run.DiagramMermaid) || run.Mapping.Count == 0)
        {
            return run;
        }
        var mermaid = StubRunOrchestrator.BuildMermaid(
            run.SourceCloud,
            run.IntermediateCloud,
            run.Mapping);
        return run with { DiagramMermaid = mermaid };
    });
    return new InMemoryRunStore(seed);
});
builder.Services.AddSingleton<IRunOrchestrator, StubRunOrchestrator>();

// ---- Observability: Azure Monitor OpenTelemetry (no-op when conn string missing) ----
var appInsightsConn = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
if (!string.IsNullOrWhiteSpace(appInsightsConn))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor(o => o.ConnectionString = appInsightsConn);
}

// ---- HTTP pipeline ----
builder.Services.AddOpenApi();

// CORS: explicit allow-list from config, with a localhost fallback so the
// Next.js dev server on :3000 can hit a bare `dotnet run` API on :5240
// without operators having to set anything. Production deployments must
// supply Cors__AllowedOrigins__0 / __1 / ... explicitly.
var configuredCorsOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>();
var allowedCorsOrigins = configuredCorsOrigins is { Length: > 0 }
    ? configuredCorsOrigins
    : new[]
    {
        "http://localhost:3000",
        "http://localhost:3001",
        "http://127.0.0.1:3000",
        "http://127.0.0.1:3001",
        "http://localhost:5173",
    };
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithOrigins(allowedCorsOrigins)));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Only redirect to HTTPS when an HTTPS URL is actually bound — otherwise the
// middleware logs "Failed to determine the https port for redirect" and the
// browser sees a 307 to a port nothing is listening on. This keeps a simple
// `ASPNETCORE_URLS=http://localhost:5240 dotnet run` workflow functional.
var boundUrls = builder.Configuration["ASPNETCORE_URLS"] ?? string.Empty;
if (boundUrls.Contains("https://", StringComparison.OrdinalIgnoreCase))
{
    app.UseHttpsRedirection();
}
app.UseCors();

// ---- Health endpoints ----
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "cloud-translator-api" }))
    .WithName("Health");

app.MapGet("/health/ready", (FoundryClientFactory _) => Results.Ok(new { status = "ready" }))
    .WithName("Ready");

// ---- API surface (Phase 1.0 — in-memory store + stub orchestrator) ----
app.MapGet("/api/version", () => new
{
    name = "Cloud Translator API",
    version = "0.2.0-alpha",
    framework = ".NET 10",
    phase = "1.0"
}).WithName("Version");

app.MapRunEndpoints();

app.Run();
