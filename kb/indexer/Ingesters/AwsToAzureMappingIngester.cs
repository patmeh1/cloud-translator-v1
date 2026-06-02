namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. AWS-to-Azure mapping rows (with GCP intermediate), category="mapping".</summary>
public sealed class AwsToAzureMappingIngester : IIngester
{
    public string Name => "aws-to-azure-mapping";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
