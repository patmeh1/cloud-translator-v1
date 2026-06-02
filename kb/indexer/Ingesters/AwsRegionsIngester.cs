namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Will emit one document per AWS region with category="region".</summary>
public sealed class AwsRegionsIngester : IIngester
{
    public string Name => "aws-regions";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
