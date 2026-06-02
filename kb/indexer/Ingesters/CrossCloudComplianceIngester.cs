namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Cross-cloud compliance + data-residency matrix, category="waf".</summary>
public sealed class CrossCloudComplianceIngester : IIngester
{
    public string Name => "crosscloud-compliance";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
