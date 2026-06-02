using Azure.Monitor.OpenTelemetry.AspNetCore;
using CloudTranslator.Knowledge;

var builder = WebApplication.CreateBuilder(args);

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

// ---- API surface (Phase 0 stub — real endpoints arrive with Agents wiring) ----
app.MapGet("/api/version", () => new
{
    name = "Cloud Translator API",
    version = "0.1.0-alpha",
    framework = ".NET 10"
}).WithName("Version");

app.Run();
