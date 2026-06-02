namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Well-Architected Framework pillar guidance, category="waf".</summary>
public sealed class AzureWafIngester : IIngester
{
    public string Name => "azure-waf";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
