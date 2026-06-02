namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. GCP-to-Azure mapping rows (with AWS intermediate), category="mapping".</summary>
public sealed class GcpToAzureMappingIngester : IIngester
{
    public string Name => "gcp-to-azure-mapping";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
