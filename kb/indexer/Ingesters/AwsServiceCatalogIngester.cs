namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>
/// Phase 0 stub. Real implementation will:
/// (1) Pull canonical AWS service definitions (likely from a vendored snapshot
///     of https://docs.aws.amazon.com/general/latest/gr/aws-service-information.html)
/// (2) Emit one <see cref="KbDocument"/> per service with category="service".
/// </summary>
public sealed class AwsServiceCatalogIngester : IIngester
{
    public string Name => "aws-service-catalog";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
