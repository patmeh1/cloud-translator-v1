using CloudTranslator.KbIndexer;
using CloudTranslator.KbIndexer.Ingesters;

namespace CloudTranslator.Tests;

public class AzureRegionsIngesterTests
{
    [Fact]
    public async Task Emits_at_least_thirty_documents()
    {
        var ingester = new AzureRegionsIngester();

        var docs = new List<KbDocument>();
        await foreach (var d in ingester.IngestAsync(CancellationToken.None))
        {
            docs.Add(d);
        }

        Assert.True(docs.Count >= 30, $"Expected ≥ 30 docs, got {docs.Count}.");
    }

    [Fact]
    public async Task All_docs_are_tagged_azure_and_region()
    {
        var ingester = new AzureRegionsIngester();

        await foreach (var d in ingester.IngestAsync(CancellationToken.None))
        {
            Assert.Equal("azure", d.Cloud);
            Assert.Equal("region", d.Category);
            Assert.False(string.IsNullOrWhiteSpace(d.Id));
            Assert.False(string.IsNullOrWhiteSpace(d.Title));
            Assert.False(string.IsNullOrWhiteSpace(d.Content));
        }
    }

    [Fact]
    public async Task Default_primary_regions_are_present()
    {
        var ingester = new AzureRegionsIngester();
        var docs = new List<KbDocument>();
        await foreach (var d in ingester.IngestAsync(CancellationToken.None))
        {
            docs.Add(d);
        }

        Assert.Contains(docs, d => d.Region == "swedencentral");
        Assert.Contains(docs, d => d.Region == "westeurope");
        Assert.Contains(docs, d => d.Region == "eastus");
        Assert.Contains(docs, d => d.Region == "southeastasia");
    }

    [Fact]
    public async Task Geography_summary_docs_are_emitted()
    {
        var ingester = new AzureRegionsIngester();
        var docs = new List<KbDocument>();
        await foreach (var d in ingester.IngestAsync(CancellationToken.None))
        {
            docs.Add(d);
        }

        Assert.Contains(docs, d => d.Id.StartsWith("azure-geography-"));
        Assert.True(docs.Count(d => d.Id.StartsWith("azure-geography-")) >= 3);
    }

    [Fact]
    public void Ingester_name_is_azure_regions()
    {
        Assert.Equal("azure-regions", new AzureRegionsIngester().Name);
    }
}
