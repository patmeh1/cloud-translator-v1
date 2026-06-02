namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Azure regions + paired regions, category="region".</summary>
public sealed class AzureRegionsIngester : IIngester
{
    public string Name => "azure-regions";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
