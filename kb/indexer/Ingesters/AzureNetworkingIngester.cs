namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Azure networking (VNet, Private Endpoint, NSG), category="networking".</summary>
public sealed class AzureNetworkingIngester : IIngester
{
    public string Name => "azure-networking";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
