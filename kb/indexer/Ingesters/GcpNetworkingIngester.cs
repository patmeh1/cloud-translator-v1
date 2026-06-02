namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. GCP networking (VPC, subnets, peering), category="networking".</summary>
public sealed class GcpNetworkingIngester : IIngester
{
    public string Name => "gcp-networking";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
