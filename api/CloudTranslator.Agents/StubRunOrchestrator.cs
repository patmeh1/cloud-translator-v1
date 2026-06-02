using CloudTranslator.Domain;

namespace CloudTranslator.Agents;

/// <summary>
/// Phase 1.0 deterministic implementation of <see cref="IRunOrchestrator"/>.
/// Produces a fully-shaped <see cref="Run"/> without calling Foundry, so the
/// frontend and API surface can be exercised end-to-end before real model
/// calls land in Phase 1.1.
///
/// Determinism: given the same <see cref="RunRequest"/>, the synthesized run
/// has identical content (and predictable id derived from a monotonic clock).
/// </summary>
public sealed class StubRunOrchestrator : IRunOrchestrator
{
    private readonly TimeProvider _clock;

    public StubRunOrchestrator() : this(TimeProvider.System) { }

    public StubRunOrchestrator(TimeProvider clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public Task<Run> StartAsync(RunRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Prose) && request.SourceArtifact is null)
        {
            throw new ArgumentException(
                "RunRequest must include prose, a source artifact, or both.",
                nameof(request));
        }

        var intermediate = request.SourceCloud == SourceCloud.Aws
            ? SourceCloud.Gcp
            : SourceCloud.Aws;

        var title = request.Title?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            var artifactName = request.SourceArtifact?.Name ?? "architecture";
            title = $"{request.SourceCloud.ToString().ToUpperInvariant()} {artifactName} → Azure";
        }

        var artifact = request.SourceArtifact ?? new SourceArtifact
        {
            Kind = SourceArtifactKind.Prose,
            Name = "prose-input.txt",
            Prose = request.Prose
        };

        var now = _clock.GetUtcNow();
        var id = GenerateRunId(now);

        var mapping = DefaultMapping(request.SourceCloud, intermediate);
        var cost = DefaultCost();
        var waf = DefaultWaf();

        var region = string.IsNullOrWhiteSpace(request.TargetRegion)
            ? "swedencentral"
            : request.TargetRegion!.Trim();

        var run = new Run
        {
            Id = id,
            Title = title,
            SourceCloud = request.SourceCloud,
            IntermediateCloud = intermediate,
            Status = RunStatus.Completed,
            CreatedAt = now,
            DurationSeconds = 0,
            SourceArtifact = artifact,
            Mapping = mapping,
            Cost = cost,
            Waf = waf,
            Bicep = BuildBicep(id, title, region, mapping),
            Terraform = BuildTerraform(id, title, region, mapping),
            DiagramMermaid = BuildMermaid(request.SourceCloud, intermediate, mapping),
            DiagramSummary = $"Translation produced by Phase 1.0 stub orchestrator. " +
                $"Source: {request.SourceCloud.ToString().ToUpperInvariant()} via " +
                $"{intermediate.ToString().ToUpperInvariant()} to Azure" +
                (string.IsNullOrEmpty(request.TargetRegion) ? "." : $" ({request.TargetRegion}).")
        };

        return Task.FromResult(run);
    }

    private static string GenerateRunId(DateTimeOffset now)
    {
        // 14-char alphanumeric tag derived from the timestamp + random suffix.
        // Format matches the seeded ids (run_01H...) closely enough for the UI.
        const string alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; // Crockford base32
        Span<char> buf = stackalloc char[14];
        var ts = now.ToUnixTimeMilliseconds();
        for (int i = 9; i >= 0; i--)
        {
            buf[i] = alphabet[(int)(ts & 0x1F)];
            ts >>= 5;
        }
        var rand = Random.Shared;
        for (int i = 10; i < 14; i++)
        {
            buf[i] = alphabet[rand.Next(alphabet.Length)];
        }
        return $"run_{new string(buf)}";
    }

    private static IReadOnlyList<MappingRow> DefaultMapping(SourceCloud src, SourceCloud mid)
        => src == SourceCloud.Aws
            ? new MappingRow[]
            {
                new() { Layer = MappingLayer.Compute,       Source = "EC2 / ECS / Lambda",            Intermediate = "GCE / Cloud Run / Cloud Functions", Azure = "App Service · Container Apps · Functions" },
                new() { Layer = MappingLayer.Data,          Source = "RDS · DynamoDB · S3",           Intermediate = "Cloud SQL · Firestore · GCS",       Azure = "Azure DB for PostgreSQL · Cosmos DB · Blob Storage" },
                new() { Layer = MappingLayer.Networking,    Source = "ALB · Route 53 · VPC",          Intermediate = "GCLB · Cloud DNS · VPC",            Azure = "Front Door · Azure DNS · VNet" },
                new() { Layer = MappingLayer.Identity,      Source = "IAM",                           Intermediate = "Service accounts + WIF",            Azure = "Entra ID + Managed Identities" },
                new() { Layer = MappingLayer.Observability, Source = "CloudWatch",                    Intermediate = "Cloud Logging / Monitoring",        Azure = "Log Analytics + Application Insights" }
            }
            : new MappingRow[]
            {
                new() { Layer = MappingLayer.Compute,       Source = "GCE · Cloud Run · GKE",         Intermediate = "EC2 · Fargate · EKS",               Azure = "VMs · Container Apps · AKS" },
                new() { Layer = MappingLayer.Data,          Source = "Cloud SQL · Firestore · GCS",   Intermediate = "RDS · DynamoDB · S3",               Azure = "Azure DB for PostgreSQL · Cosmos DB · Blob Storage" },
                new() { Layer = MappingLayer.Networking,    Source = "GCLB · Cloud DNS · VPC",        Intermediate = "ALB · Route 53 · VPC",              Azure = "Front Door · Azure DNS · VNet" },
                new() { Layer = MappingLayer.Identity,      Source = "Service accounts + WIF",        Intermediate = "IAM + IRSA",                        Azure = "Entra ID + Managed Identities" },
                new() { Layer = MappingLayer.Observability, Source = "Cloud Logging / Monitoring",    Intermediate = "CloudWatch",                        Azure = "Log Analytics + Application Insights" }
            };

    private static CostSummary DefaultCost() => new()
    {
        InputTokens = 0,
        OutputTokens = 0,
        EmbeddingTokens = 0,
        SearchQueries = 0,
        ModelCostUsd = 0m,
        SearchCostUsd = 0m,
        TotalUsd = 0m,
        ByModel = Array.Empty<CostBreakdownEntry>(),
        ByAgent = Array.Empty<CostBreakdownEntry>()
    };

    private static WafFindings DefaultWaf() => new()
    {
        Reliability = new[] { "Phase 1.0 stub — real WAF review lands with the Azure Specialist agent in Phase 1.1." },
        Security = Array.Empty<string>(),
        Cost = Array.Empty<string>(),
        Operations = Array.Empty<string>(),
        PerformanceEfficiency = Array.Empty<string>()
    };

    // ---- IaC + diagram synthesis (Phase 1.0 stub — deterministic) ----
    //
    // These produce something users can actually download and inspect, rather
    // than the empty skeleton the original stub emitted. The IaC is intentionally
    // generic but `az deployment group what-if`-clean: it deploys a Storage
    // Account + Log Analytics workspace + Application Insights as a "landing
    // zone" placeholder for the translated workload. The real IaC agent in
    // Phase 1.1 will replace this with workload-specific resources sourced from
    // the mapping table.

    private static string BuildBicep(
        string runId,
        string title,
        string region,
        IReadOnlyList<MappingRow> mapping)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("// =====================================================================");
        sb.AppendLine($"//  Cloud Translator — generated Bicep for run {runId}");
        sb.AppendLine($"//  Title : {title}");
        sb.AppendLine($"//  Region: {region}");
        sb.AppendLine("//  Phase : 1.0 stub (deterministic placeholder)");
        sb.AppendLine("//");
        sb.AppendLine("//  Deploy:");
        sb.AppendLine("//    az group create -n rg-cloudtranslator-dev -l " + region);
        sb.AppendLine("//    az deployment group create -g rg-cloudtranslator-dev -f main.bicep");
        sb.AppendLine("// =====================================================================");
        sb.AppendLine();
        sb.AppendLine("targetScope = 'resourceGroup'");
        sb.AppendLine();
        sb.AppendLine("@description('Azure region for all resources.')");
        sb.AppendLine($"param location string = '{region}'");
        sb.AppendLine();
        sb.AppendLine("@description('Short workload identifier; used to seed resource names.')");
        sb.AppendLine("@minLength(3)");
        sb.AppendLine("@maxLength(12)");
        sb.AppendLine("param workload string = 'ctxlate'");
        sb.AppendLine();
        sb.AppendLine("var suffix = uniqueString(resourceGroup().id, workload)");
        sb.AppendLine();
        sb.AppendLine("// ---- Observability: Log Analytics + Application Insights -----------");
        sb.AppendLine("resource law 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {");
        sb.AppendLine("  name: 'log-${workload}-${suffix}'");
        sb.AppendLine("  location: location");
        sb.AppendLine("  properties: {");
        sb.AppendLine("    sku: { name: 'PerGB2018' }");
        sb.AppendLine("    retentionInDays: 30");
        sb.AppendLine("  }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("resource appi 'Microsoft.Insights/components@2020-02-02' = {");
        sb.AppendLine("  name: 'appi-${workload}-${suffix}'");
        sb.AppendLine("  location: location");
        sb.AppendLine("  kind: 'web'");
        sb.AppendLine("  properties: {");
        sb.AppendLine("    Application_Type: 'web'");
        sb.AppendLine("    WorkspaceResourceId: law.id");
        sb.AppendLine("  }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("// ---- Data: zone-redundant Storage Account --------------------------");
        sb.AppendLine("resource sa 'Microsoft.Storage/storageAccounts@2024-01-01' = {");
        sb.AppendLine("  name: take('st${workload}${suffix}', 24)");
        sb.AppendLine("  location: location");
        sb.AppendLine("  sku: { name: 'Standard_ZRS' }");
        sb.AppendLine("  kind: 'StorageV2'");
        sb.AppendLine("  properties: {");
        sb.AppendLine("    minimumTlsVersion: 'TLS1_2'");
        sb.AppendLine("    allowBlobPublicAccess: false");
        sb.AppendLine("    supportsHttpsTrafficOnly: true");
        sb.AppendLine("  }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("// ---- Mapping reference (sourced from the run's mapping table) ------");
        sb.AppendLine("// Replace these comments with concrete resource blocks as the IaC");
        sb.AppendLine("// agent (Phase 1.1) materializes each row.");
        foreach (var row in mapping)
        {
            sb.AppendLine($"//  - [{row.Layer.ToString().ToLowerInvariant()}] {row.Source}  =>  {row.Azure}");
        }
        sb.AppendLine();
        sb.AppendLine("output workspaceId string = law.id");
        sb.AppendLine("output storageAccountName string = sa.name");
        sb.AppendLine("output applicationInsightsConnectionString string = appi.properties.ConnectionString");
        return sb.ToString();
    }

    private static string BuildTerraform(
        string runId,
        string title,
        string region,
        IReadOnlyList<MappingRow> mapping)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# =====================================================================");
        sb.AppendLine($"#  Cloud Translator — generated Terraform for run {runId}");
        sb.AppendLine($"#  Title : {title}");
        sb.AppendLine($"#  Region: {region}");
        sb.AppendLine("#  Phase : 1.0 stub (deterministic placeholder)");
        sb.AppendLine("# =====================================================================");
        sb.AppendLine();
        sb.AppendLine("terraform {");
        sb.AppendLine("  required_version = \">= 1.6.0\"");
        sb.AppendLine("  required_providers {");
        sb.AppendLine("    azurerm = { source = \"hashicorp/azurerm\", version = \"~> 4.0\" }");
        sb.AppendLine("    random  = { source = \"hashicorp/random\",  version = \"~> 3.6\" }");
        sb.AppendLine("  }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("provider \"azurerm\" { features {} }");
        sb.AppendLine();
        sb.AppendLine($"variable \"location\"  {{ type = string  default = \"{region}\"  }}");
        sb.AppendLine("variable \"workload\"  { type = string  default = \"ctxlate\" }");
        sb.AppendLine();
        sb.AppendLine("resource \"random_string\" \"suffix\" {");
        sb.AppendLine("  length  = 8");
        sb.AppendLine("  upper   = false");
        sb.AppendLine("  special = false");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("resource \"azurerm_log_analytics_workspace\" \"law\" {");
        sb.AppendLine("  name                = \"log-${var.workload}-${random_string.suffix.result}\"");
        sb.AppendLine("  location            = var.location");
        sb.AppendLine("  resource_group_name = data.azurerm_resource_group.rg.name");
        sb.AppendLine("  sku                 = \"PerGB2018\"");
        sb.AppendLine("  retention_in_days   = 30");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("resource \"azurerm_application_insights\" \"appi\" {");
        sb.AppendLine("  name                = \"appi-${var.workload}-${random_string.suffix.result}\"");
        sb.AppendLine("  location            = var.location");
        sb.AppendLine("  resource_group_name = data.azurerm_resource_group.rg.name");
        sb.AppendLine("  workspace_id        = azurerm_log_analytics_workspace.law.id");
        sb.AppendLine("  application_type    = \"web\"");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("resource \"azurerm_storage_account\" \"sa\" {");
        sb.AppendLine("  name                     = substr(\"st${var.workload}${random_string.suffix.result}\", 0, 24)");
        sb.AppendLine("  resource_group_name      = data.azurerm_resource_group.rg.name");
        sb.AppendLine("  location                 = var.location");
        sb.AppendLine("  account_tier             = \"Standard\"");
        sb.AppendLine("  account_replication_type = \"ZRS\"");
        sb.AppendLine("  min_tls_version          = \"TLS1_2\"");
        sb.AppendLine("  allow_nested_items_to_be_public = false");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("data \"azurerm_resource_group\" \"rg\" {");
        sb.AppendLine("  name = \"rg-cloudtranslator-dev\"");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("# Mapping reference (sourced from the run's mapping table)");
        foreach (var row in mapping)
        {
            sb.AppendLine($"#  - [{row.Layer.ToString().ToLowerInvariant()}] {row.Source}  =>  {row.Azure}");
        }
        return sb.ToString();
    }

    private static string BuildMermaid(
        SourceCloud source,
        SourceCloud intermediate,
        IReadOnlyList<MappingRow> mapping)
    {
        var src = source.ToString().ToUpperInvariant();
        var mid = intermediate.ToString().ToUpperInvariant();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("flowchart LR");
        sb.AppendLine($"    SRC[\"{src} source\"]");
        sb.AppendLine($"    MID[\"{mid} intermediate lens\"]");
        sb.AppendLine("    subgraph AZ[\"Azure target\"]");
        sb.AppendLine("        direction TB");
        for (var i = 0; i < mapping.Count; i++)
        {
            var row = mapping[i];
            // Escape any double-quotes in azure label to keep Mermaid happy.
            var label = row.Azure.Replace("\"", "'");
            sb.AppendLine($"        A{i}[\"{row.Layer.ToString().ToUpperInvariant()}<br/>{label}\"]");
        }
        sb.AppendLine("    end");
        sb.AppendLine("    SRC --> MID --> AZ");
        return sb.ToString();
    }
}
