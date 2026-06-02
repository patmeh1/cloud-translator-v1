namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. GCP service catalog, category="service".</summary>
public sealed class GcpServiceCatalogIngester : IIngester
{
    public string Name => "gcp-service-catalog";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
