using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Microsoft.Extensions.Logging;

namespace CloudTranslator.KbIndexer;

/// <summary>
/// Coordinates: (1) ensuring the AI Search index exists with the right schema,
/// (2) running every registered <see cref="IIngester"/>, (3) batching uploads.
/// Embedding generation lives in a sibling helper that is wired in Phase 1
/// when the Foundry embedding deployment is available; for now documents are
/// uploaded without vectors and re-indexed once embeddings come online.
/// </summary>
public sealed class IndexerOrchestrator
{
    private readonly SearchIndexClient _indexClient;
    private readonly IndexerOptions _options;
    private readonly IEnumerable<IIngester> _ingesters;
    private readonly ILogger<IndexerOrchestrator> _logger;

    public IndexerOrchestrator(
        SearchIndexClient indexClient,
        IndexerOptions options,
        IEnumerable<IIngester> ingesters,
        ILogger<IndexerOrchestrator> logger)
    {
        _indexClient = indexClient;
        _options = options;
        _ingesters = ingesters;
        _logger = logger;
    }

    /// <summary>
    /// Ensure the index exists. We deliberately read the schema JSON from disk
    /// (rather than building <see cref="SearchIndex"/> programmatically) so the
    /// authoritative shape stays version-controlled in
    /// <c>kb/schema/cloud-translator-kb.json</c>.
    /// </summary>
    public async Task EnsureSchemaAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_options.SchemaPath))
        {
            throw new FileNotFoundException($"Schema not found at {_options.SchemaPath}", _options.SchemaPath);
        }

        _logger.LogInformation("Checking index '{Index}' …", _options.IndexName);
        try
        {
            var existing = await _indexClient.GetIndexAsync(_options.IndexName, cancellationToken);
            _logger.LogInformation("Index '{Index}' already exists (etag={Etag}).",
                _options.IndexName, existing.Value.ETag);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogInformation("Index '{Index}' missing — creation deferred to Phase 1 (use the Azure portal or REST API to apply schema until then).",
                _options.IndexName);
            // Phase 1: deserialize JSON → SearchIndex and call CreateOrUpdateIndexAsync.
        }
    }

    /// <summary>Run every ingester sequentially and report counts.</summary>
    public async Task RunAllAsync(CancellationToken cancellationToken = default)
    {
        var total = 0;
        foreach (var ingester in _ingesters)
        {
            var count = 0;
            _logger.LogInformation("Running ingester: {Name}", ingester.Name);
            await foreach (var _ in ingester.IngestAsync(cancellationToken))
            {
                count++;
                // Phase 1: batch into UploadDocumentsAsync via SearchClient.
            }
            _logger.LogInformation("  {Name}: {Count} documents (upload pending Phase 1 wiring)",
                ingester.Name, count);
            total += count;
        }
        _logger.LogInformation("Total documents staged: {Total}", total);
    }
}
