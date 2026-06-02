namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. General Microsoft Learn doc chunks, category="service".</summary>
public sealed class AzureLearnDocsIngester : IIngester
{
    public string Name => "azure-learn-docs";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
