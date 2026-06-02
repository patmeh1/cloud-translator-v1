namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. GCP IAM (service accounts, roles), category="identity".</summary>
public sealed class GcpIamIngester : IIngester
{
    public string Name => "gcp-iam";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
