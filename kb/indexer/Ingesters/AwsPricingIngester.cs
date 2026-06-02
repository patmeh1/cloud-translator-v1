namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Will pull vendored AWS price snapshots, category="pricing".</summary>
public sealed class AwsPricingIngester : IIngester
{
    public string Name => "aws-pricing";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
