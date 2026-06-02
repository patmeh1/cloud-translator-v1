using Azure.Identity;
using Azure.Search.Documents.Indexes;
using CloudTranslator.KbIndexer;
using CloudTranslator.KbIndexer.Ingesters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// ---- Configuration ----
var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables(prefix: "KB_")
    .Build();

var searchEndpoint = config["Search:Endpoint"]
    ?? throw new InvalidOperationException("KB_SEARCH__ENDPOINT is required.");
var indexName = config["Search:IndexName"] ?? "cloud-translator-kb";
var schemaPath = config["Search:SchemaPath"] ?? "schema/cloud-translator-kb.json";

// ---- DI ----
var services = new ServiceCollection();
services.AddLogging(b => b.AddSimpleConsole(o => o.SingleLine = true));

var credential = new DefaultAzureCredential();
services.AddSingleton(new SearchIndexClient(new Uri(searchEndpoint), credential));
services.AddSingleton(new IndexerOptions(indexName, schemaPath));

// Register all 22 ingesters in a single sweep so adding new ones is a one-liner.
foreach (var ingesterType in IngesterRegistry.AllIngesters)
{
    services.AddTransient(typeof(IIngester), ingesterType);
}

var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILogger<Program>>();

// ---- Run ----
var orchestrator = ActivatorUtilities.CreateInstance<IndexerOrchestrator>(provider);

var mode = args.Length > 0 ? args[0] : "full";
switch (mode)
{
    case "schema":
        await orchestrator.EnsureSchemaAsync();
        break;
    case "full":
        await orchestrator.EnsureSchemaAsync();
        await orchestrator.RunAllAsync();
        break;
    case "list":
        logger.LogInformation("Registered ingesters: {Count}", IngesterRegistry.AllIngesters.Count);
        foreach (var t in IngesterRegistry.AllIngesters)
        {
            logger.LogInformation("  - {Name}", t.Name);
        }
        break;
    default:
        logger.LogError("Unknown mode '{Mode}'. Valid: schema | full | list", mode);
        return 1;
}

return 0;

/// <summary>Marker so Microsoft.Extensions.Logging can use <c>ILogger&lt;Program&gt;</c>.</summary>
public partial class Program;
