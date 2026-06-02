namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. GCP regions, category="region".</summary>
public sealed class GcpRegionsIngester : IIngester
{
    public string Name => "gcp-regions";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
