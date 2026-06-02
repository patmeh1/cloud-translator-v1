namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Will emit AWS networking primitives (VPC, subnets, etc), category="networking".</summary>
public sealed class AwsNetworkingIngester : IIngester
{
    public string Name => "aws-networking";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
