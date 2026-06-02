namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Azure Retail Prices API snapshots, category="pricing".</summary>
public sealed class AzurePricingIngester : IIngester
{
    public string Name => "azure-pricing";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
