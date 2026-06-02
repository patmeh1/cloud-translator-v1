namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>
/// Static registry of every ingester known to the indexer. Listed explicitly
/// (not via reflection) so additions are deliberate and review-visible.
/// </summary>
public static class IngesterRegistry
{
    public static readonly IReadOnlyList<Type> AllIngesters = new[]
    {
        // ---- AWS ----
        typeof(AwsServiceCatalogIngester),
        typeof(AwsRegionsIngester),
        typeof(AwsPricingIngester),
        typeof(AwsIamIngester),
        typeof(AwsNetworkingIngester),
        typeof(AwsToAzureMappingIngester),

        // ---- GCP ----
        typeof(GcpServiceCatalogIngester),
        typeof(GcpRegionsIngester),
        typeof(GcpPricingIngester),
        typeof(GcpIamIngester),
        typeof(GcpNetworkingIngester),
        typeof(GcpToAzureMappingIngester),

        // ---- Azure ----
        typeof(AzureServiceCatalogIngester),
        typeof(AzureRegionsIngester),
        typeof(AzurePricingIngester),
        typeof(AzureRbacIngester),
        typeof(AzureNetworkingIngester),
        typeof(AzureWafIngester),
        typeof(AzureLearnDocsIngester),
        typeof(AzureQuotasIngester),

        // ---- Cross-cloud ----
        typeof(CrossCloudPatternsIngester),
        typeof(CrossCloudComplianceIngester),
    };
}
