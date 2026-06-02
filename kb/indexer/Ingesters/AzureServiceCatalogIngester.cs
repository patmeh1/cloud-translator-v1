namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Azure service catalog from Microsoft Learn, category="service".</summary>
public sealed class AzureServiceCatalogIngester : IIngester
{
    public string Name => "azure-service-catalog";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
