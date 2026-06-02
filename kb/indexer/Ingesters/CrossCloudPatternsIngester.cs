namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Cross-cloud architecture patterns + reference architectures, category="mapping".</summary>
public sealed class CrossCloudPatternsIngester : IIngester
{
    public string Name => "crosscloud-patterns";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
