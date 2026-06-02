namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Azure built-in RBAC roles + GUIDs, category="identity".</summary>
public sealed class AzureRbacIngester : IIngester
{
    public string Name => "azure-rbac";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
