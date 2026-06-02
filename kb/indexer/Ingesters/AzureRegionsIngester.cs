using System.Runtime.CompilerServices;

namespace CloudTranslator.KbIndexer.Ingesters;

/// <summary>
/// Emits one <see cref="KbDocument"/> per Azure region plus one per geography
/// summary. The catalog is hand-curated from the public Azure regions list so
/// the KB has zero external dependencies at indexing time. When the Azure
/// regions changes, this table changes; CI re-runs the indexer; semantic
/// ranker picks up the new tokens automatically.
/// </summary>
public sealed class AzureRegionsIngester : IIngester
{
    public string Name => "azure-regions";

    public async IAsyncEnumerable<KbDocument> IngestAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var region in Catalog)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return BuildRegionDoc(region);
            await Task.Yield();
        }

        foreach (var geo in Geographies)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return BuildGeographyDoc(geo);
            await Task.Yield();
        }
    }

    // ---- Document builders ----

    private KbDocument BuildRegionDoc(RegionEntry r)
    {
        var pairing = string.IsNullOrEmpty(r.PairedRegion)
            ? "no Microsoft-managed pair (use multi-region strategy with metric-based failover)"
            : $"paired with `{r.PairedRegion}` for cross-region replication";

        var az = r.AvailabilityZones
            ? "Has availability zones (3 physically separate zones — enable `zoneRedundant=true` on capable SKUs)."
            : "Does not have availability zones — for zone redundancy choose a different region.";

        var content = $$"""
            # Azure region: {{r.DisplayName}}

            - Region code: `{{r.Name}}`
            - Geography: {{r.Geography}}
            - Location: {{r.LocationCity}}
            - Pairing: {{pairing}}
            - {{az}}
            - Common pairing decisions: {{string.Join(", ", r.Tags)}}.

            Use this region when the workload requires {{r.Geography}} data residency
            or when the user's existing footprint is concentrated nearby. Validate
            quotas for the specific SKUs (vCPU families, Cosmos, AI Search) with
            `az quota list` before committing.
            """;

        return new KbDocument
        {
            Id = $"azure-region-{r.Name}",
            Title = $"Azure region: {r.DisplayName}",
            Content = content,
            Cloud = "azure",
            Category = "region",
            Region = r.Name,
            SourceUri = "https://learn.microsoft.com/azure/reliability/availability-zones-overview",
            SourceName = Name,
            Tags = new[] { "region", r.Geography.ToLowerInvariant(), r.AvailabilityZones ? "az-supported" : "no-az" }
        };
    }

    private KbDocument BuildGeographyDoc(GeographyEntry g)
    {
        var content = $$"""
            # Azure geography: {{g.Name}}

            Primary regions in this geography: {{string.Join(", ", g.Regions)}}.

            Recommended cross-region pairings (Microsoft-managed): {{g.PairingSummary}}.
            Data residency note: {{g.DataResidencyNote}}.
            """;

        return new KbDocument
        {
            Id = $"azure-geography-{g.Slug}",
            Title = $"Azure geography: {g.Name}",
            Content = content,
            Cloud = "azure",
            Category = "region",
            SourceUri = "https://learn.microsoft.com/azure/reliability/cross-region-replication-azure",
            SourceName = Name,
            Tags = new[] { "region", "geography", g.Slug }
        };
    }

    // ---- Curated catalog ----

    private sealed record RegionEntry(
        string Name,
        string DisplayName,
        string Geography,
        string LocationCity,
        string PairedRegion,
        bool AvailabilityZones,
        IReadOnlyList<string> Tags);

    private sealed record GeographyEntry(
        string Slug,
        string Name,
        IReadOnlyList<string> Regions,
        string PairingSummary,
        string DataResidencyNote);

    private static readonly RegionEntry[] Catalog =
    {
        // Americas
        new("eastus",          "East US",            "Americas", "Virginia",        "westus",         true,  new[] { "primary-americas", "low-latency-na-east" }),
        new("eastus2",         "East US 2",          "Americas", "Virginia",        "centralus",      true,  new[] { "primary-americas", "high-capacity" }),
        new("westus",          "West US",            "Americas", "California",      "eastus",         false, new[] { "legacy", "no-az" }),
        new("westus2",         "West US 2",          "Americas", "Washington",      "westcentralus",  true,  new[] { "primary-americas", "low-latency-na-west" }),
        new("westus3",         "West US 3",          "Americas", "Arizona",         "eastus",         true,  new[] { "expansion", "low-latency-na-west" }),
        new("centralus",       "Central US",         "Americas", "Iowa",            "eastus2",        true,  new[] { "alt-primary-americas" }),
        new("canadacentral",   "Canada Central",     "Americas", "Toronto",         "canadaeast",     true,  new[] { "alt-primary-americas", "data-residency-canada" }),
        new("canadaeast",      "Canada East",        "Americas", "Quebec City",     "canadacentral",  false, new[] { "data-residency-canada", "no-az" }),
        new("brazilsouth",     "Brazil South",       "Americas", "São Paulo",       "southcentralus", true,  new[] { "data-residency-brazil" }),

        // Europe
        new("westeurope",      "West Europe",        "Europe",   "Netherlands",     "northeurope",    true,  new[] { "primary-europe", "swa-frontend-pair" }),
        new("northeurope",     "North Europe",       "Europe",   "Ireland",         "westeurope",     true,  new[] { "primary-europe" }),
        new("uksouth",         "UK South",           "Europe",   "London",          "ukwest",         true,  new[] { "data-residency-uk" }),
        new("ukwest",          "UK West",            "Europe",   "Cardiff",         "uksouth",        false, new[] { "data-residency-uk", "no-az" }),
        new("francecentral",   "France Central",     "Europe",   "Paris",           "francesouth",    true,  new[] { "data-residency-france" }),
        new("germanywestcentral","Germany West Central","Europe","Frankfurt",       "germanynorth",   true,  new[] { "data-residency-germany" }),
        new("swedencentral",   "Sweden Central",     "Europe",   "Gävle",           "swedensouth",    true,  new[] { "primary-europe", "low-carbon", "default-primary" }),
        new("norwayeast",      "Norway East",        "Europe",   "Oslo",            "norwaywest",     true,  new[] { "data-residency-norway", "low-carbon" }),
        new("switzerlandnorth","Switzerland North",  "Europe",   "Zurich",          "switzerlandwest", true, new[] { "data-residency-switzerland" }),
        new("italynorth",      "Italy North",        "Europe",   "Milan",           "",                true, new[] { "data-residency-italy" }),
        new("polandcentral",   "Poland Central",     "Europe",   "Warsaw",          "",                true, new[] { "data-residency-poland" }),
        new("spaincentral",    "Spain Central",      "Europe",   "Madrid",          "",                true, new[] { "data-residency-spain", "expansion" }),

        // Asia Pacific
        new("eastasia",        "East Asia",          "Asia Pacific","Hong Kong",    "southeastasia",  true,  new[] { "primary-apac" }),
        new("southeastasia",   "Southeast Asia",     "Asia Pacific","Singapore",    "eastasia",       true,  new[] { "primary-apac", "data-residency-singapore" }),
        new("japaneast",       "Japan East",         "Asia Pacific","Tokyo",        "japanwest",      true,  new[] { "data-residency-japan", "primary-apac" }),
        new("japanwest",       "Japan West",         "Asia Pacific","Osaka",        "japaneast",      false, new[] { "data-residency-japan", "no-az" }),
        new("koreacentral",    "Korea Central",      "Asia Pacific","Seoul",        "koreasouth",     true,  new[] { "data-residency-korea" }),
        new("australiaeast",   "Australia East",     "Asia Pacific","New South Wales","australiasoutheast", true, new[] { "data-residency-australia" }),
        new("centralindia",    "Central India",      "Asia Pacific","Pune",         "southindia",     true,  new[] { "data-residency-india" }),
        new("uaenorth",        "UAE North",          "Middle East","Dubai",         "uaecentral",     true,  new[] { "data-residency-uae" }),
        new("southafricanorth","South Africa North", "Africa",   "Johannesburg",    "southafricawest", true, new[] { "data-residency-south-africa" })
    };

    private static readonly GeographyEntry[] Geographies =
    {
        new("americas", "Americas",
            new[] { "eastus", "eastus2", "westus2", "westus3", "centralus", "canadacentral", "brazilsouth" },
            "eastus ↔ westus, eastus2 ↔ centralus, canadacentral ↔ canadaeast",
            "US and Canadian residency tightly bounded — pick `canadacentral`/`canadaeast` for Canadian-only data."),

        new("europe", "Europe",
            new[] { "westeurope", "northeurope", "uksouth", "francecentral", "germanywestcentral", "swedencentral" },
            "westeurope ↔ northeurope (default primary pair), uksouth ↔ ukwest, swedencentral ↔ swedensouth",
            "EU data residency keys: France/Germany/Sweden each enforce their own boundary."),

        new("apac", "Asia Pacific",
            new[] { "eastasia", "southeastasia", "japaneast", "australiaeast", "centralindia", "koreacentral" },
            "southeastasia ↔ eastasia, japaneast ↔ japanwest, australiaeast ↔ australiasoutheast",
            "Singapore (`southeastasia`) is the default APAC primary when no country-specific residency is required."),

        new("middle-east-africa", "Middle East & Africa",
            new[] { "uaenorth", "southafricanorth" },
            "uaenorth ↔ uaecentral, southafricanorth ↔ southafricawest",
            "Smaller pool of available SKUs — validate quotas for VM SKUs, AI Search, and Foundry deployments before committing.")
    };
}
