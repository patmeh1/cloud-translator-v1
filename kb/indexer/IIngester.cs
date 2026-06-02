namespace CloudTranslator.KbIndexer;

/// <summary>Options bag for the indexer console app.</summary>
public sealed record IndexerOptions(string IndexName, string SchemaPath);

/// <summary>
/// One KB document. The shape mirrors <c>kb/schema/cloud-translator-kb.json</c>.
/// Vector embedding is populated by the orchestrator before upload.
/// </summary>
public sealed class KbDocument
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Content { get; init; }
    public required string Cloud { get; init; }          // aws | gcp | azure | crosscloud
    public required string Category { get; init; }       // service | mapping | region | pricing | waf | identity | networking
    public string? Service { get; init; }
    public string? Region { get; init; }
    public string? SourceUri { get; init; }
    public required string SourceName { get; init; }
    public DateTimeOffset LastUpdated { get; init; } = DateTimeOffset.UtcNow;
    public string IngesterVersion { get; init; } = "0.1.0";
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();

    // Populated by the orchestrator from the embedding model. Not set by ingesters.
    public IReadOnlyList<float>? ContentVector { get; set; }
}

/// <summary>
/// Contract every KB ingester implements. Implementations are stateless and
/// must be cheap to construct (DI creates a fresh instance per run).
/// </summary>
public interface IIngester
{
    /// <summary>Short stable name used in logs and the <c>sourceName</c> field.</summary>
    string Name { get; }

    /// <summary>
    /// Stream KB documents. Implementations should chunk large sources into
    /// roughly 1–3KB pieces so the embedding model and semantic ranker behave well.
    /// </summary>
    IAsyncEnumerable<KbDocument> IngestAsync(CancellationToken cancellationToken);
}
