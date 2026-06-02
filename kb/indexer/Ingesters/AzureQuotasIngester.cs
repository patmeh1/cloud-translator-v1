namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Azure subscription quotas + service limits, category="region".</summary>
public sealed class AzureQuotasIngester : IIngester
{
    public string Name => "azure-quotas";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
