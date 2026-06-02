namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>Phase 0 stub. Will emit AWS IAM constructs (roles, policies), category="identity".</summary>
public sealed class AwsIamIngester : IIngester
{
    public string Name => "aws-iam";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}
