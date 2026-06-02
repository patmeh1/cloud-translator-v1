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
builder.Services.AddSingleton<IRunStore, InMemoryRunStore>();
builder.Services.AddSingleton<IRunOrchestrator, StubRunOrchestrator>();

// ---- Observability: Azure Monitor OpenTelemetry (no-op when conn string missing) ----
var appInsightsConn = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
if (!string.IsNullOrWhiteSpace(appInsightsConn))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor(o => o.ConnectionString = appInsightsConn);
}

// ---- HTTP pipeline ----
builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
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
