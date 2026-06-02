namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. GCP price snapshots, category="pricing".</summary>
public sealed class GcpPricingIngester : IIngester
{
    public string Name => "gcp-pricing";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
