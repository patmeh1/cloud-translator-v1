using CloudTranslator.Domain;

namespace CloudTranslator.Memory;

/// <summary>
/// Hand-curated seed runs that mirror the frontend mock data in
/// <c>web/app/_data/runs.ts</c> exactly. Keeping the two lists in lockstep
/// means the dashboard renders identically whether it's reading from this API
/// or falling back to the mock module.
/// </summary>
public static class RunSeedData
{
    public static IReadOnlyList<Run> Build() => new[]
    {
        BuildAws3Tier(),
        BuildGcpDataPipeline(),
        BuildAwsServerlessRunning(),
        BuildGcpGkeFailed()
    };

    private static Run BuildAws3Tier() => new()
    {
        Id = "run_01HXYZ7K3M2QA8",
        Title = "AWS 3-tier web app → Azure",
        SourceCloud = SourceCloud.Aws,
        IntermediateCloud = SourceCloud.Gcp,
        Status = RunStatus.Completed,
        CreatedAt = DateTimeOffset.Parse("2026-05-30T14:22:18Z"),
        DurationSeconds = 84,
        SourceArtifact = new SourceArtifact
        {
            Kind = SourceArtifactKind.Terraform,
            Name = "3-tier-webapp.tf",
            SourcePath = "samples/aws/3-tier-webapp.tf",
            Prose = "A Node.js API on EC2 behind an ALB, RDS PostgreSQL multi-AZ, three S3 buckets, Lambda thumbnailer triggered off S3 uploads, Cognito user pool, Route 53.",
            Excerpt = "resource \"aws_lb\" \"app\" { load_balancer_type = \"application\" }\nresource \"aws_db_instance\" \"app\" { engine = \"postgres\" instance_class = \"db.r6g.large\" multi_az = true }\nresource \"aws_lambda_function\" \"thumbnail\" { runtime = \"nodejs20.x\" memory_size = 1024 }"
        },
        Mapping = new MappingRow[]
        {
            new() { Layer = MappingLayer.Compute, Source = "EC2 (m6i.large × 4)", Intermediate = "GCE n2-standard-2 × 4", Azure = "App Service Plan P1v3 × 4", Notes = "Shifted from IaaS to PaaS to reduce ops burden." },
            new() { Layer = MappingLayer.Compute, Source = "Lambda (Node 20)", Intermediate = "Cloud Functions Gen 2", Azure = "Azure Functions (Flex Consumption, Node 20)" },
            new() { Layer = MappingLayer.Data, Source = "RDS PostgreSQL 15 (db.r6g.large)", Intermediate = "Cloud SQL for PostgreSQL 15", Azure = "Azure Database for PostgreSQL Flexible Server (GP_Standard_D2ds_v5)" },
            new() { Layer = MappingLayer.Data, Source = "S3 (3 buckets)", Intermediate = "Cloud Storage (3 buckets)", Azure = "Storage Account + 3 blob containers (StorageV2, RA-GRS)" },
            new() { Layer = MappingLayer.Networking, Source = "ALB + Route 53", Intermediate = "GCLB + Cloud DNS", Azure = "Front Door Premium + Azure DNS" },
            new() { Layer = MappingLayer.Identity, Source = "IAM roles for EC2", Intermediate = "GCP service accounts", Azure = "System-assigned Managed Identities + RBAC", Notes = "All data-plane auth via AAD." },
            new() { Layer = MappingLayer.Observability, Source = "CloudWatch Logs + Metrics", Intermediate = "Cloud Logging + Monitoring", Azure = "Log Analytics + Application Insights" }
        },
        Cost = new CostSummary
        {
            InputTokens = 18_420,
            OutputTokens = 9_180,
            EmbeddingTokens = 24_310,
            SearchQueries = 38,
            ModelCostUsd = 0.41m,
            SearchCostUsd = 0.02m,
            TotalUsd = 0.43m,
            ByModel = new CostBreakdownEntry[]
            {
                new() { Label = "gpt-4.1", Kind = CostBreakdownKind.Model, InputTokens = 8_220, OutputTokens = 4_180, Usd = 0.27m },
                new() { Label = "gpt-4.1-mini", Kind = CostBreakdownKind.Model, InputTokens = 10_200, OutputTokens = 5_000, Usd = 0.08m },
                new() { Label = "text-embedding-3-large", Kind = CostBreakdownKind.Model, EmbeddingTokens = 24_310, Usd = 0.06m },
                new() { Label = "AI Search queries", Kind = CostBreakdownKind.Search, SearchQueries = 38, Usd = 0.02m }
            },
            ByAgent = new CostBreakdownEntry[]
            {
                new() { Label = "Orchestrator", Kind = CostBreakdownKind.Agent, Usd = 0.06m },
                new() { Label = "Intake", Kind = CostBreakdownKind.Agent, Usd = 0.03m },
                new() { Label = "SourceCloudSpecialist", Kind = CostBreakdownKind.Agent, Usd = 0.08m },
                new() { Label = "AzureSpecialist", Kind = CostBreakdownKind.Agent, Usd = 0.09m },
                new() { Label = "Mapping", Kind = CostBreakdownKind.Agent, Usd = 0.05m },
                new() { Label = "Architecture", Kind = CostBreakdownKind.Agent, Usd = 0.04m },
                new() { Label = "IaC", Kind = CostBreakdownKind.Agent, Usd = 0.04m },
                new() { Label = "Security", Kind = CostBreakdownKind.Agent, Usd = 0.02m },
                new() { Label = "Cost", Kind = CostBreakdownKind.Agent, Usd = 0.01m },
                new() { Label = "Validation", Kind = CostBreakdownKind.Agent, Usd = 0.01m }
            }
        },
        Waf = new WafFindings
        {
            Reliability = new[]
            {
                "App Service plan recommended with `zoneRedundant=true` once SKU is P1v3 in a zonal region.",
                "PostgreSQL Flexible Server should enable ZRS storage + same-zone HA."
            },
            Security = new[]
            {
                "All data-plane connections use Managed Identity + `disableLocalAuth=true`.",
                "Private Endpoints recommended for Storage and PostgreSQL."
            },
            Cost = new[]
            {
                "Consider Azure Reservations for App Service Plan if usage > 18 months.",
                "Hot tier blobs > 30 days unaccessed → lifecycle to Cool."
            },
            Operations = new[]
            {
                "Diagnostic settings ship all logs to Log Analytics.",
                "App Insights live metrics enabled."
            },
            PerformanceEfficiency = new[]
            {
                "Front Door Premium caches static assets at edge."
            }
        },
        Bicep = "// Bicep skeleton (truncated for demo)\n// targetScope = 'resourceGroup'\n\nmodule app './modules/appservice.bicep' = {\n  name: 'app'\n  params: { location: location, sku: 'P1v3', zoneRedundant: true }\n}\n\nmodule db './modules/postgres.bicep' = {\n  name: 'db'\n  params: { skuName: 'Standard_D2ds_v5', haMode: 'SameZone' }\n}\n",
        Terraform = "# Terraform skeleton (truncated for demo)\nresource \"azurerm_service_plan\" \"app\" {\n  name                = \"asp-translator-demo\"\n  resource_group_name = azurerm_resource_group.this.name\n  location            = var.location\n  os_type             = \"Linux\"\n  sku_name            = \"P1v3\"\n  zone_balancing_enabled = true\n}\n",
        DiagramSummary = "Front Door → App Service (3 instances, zone-redundant) → PostgreSQL Flexible Server (HA). Functions handle async work via Service Bus. Blob storage for media. AAD-only auth."
    };

    private static Run BuildGcpDataPipeline() => new()
    {
        Id = "run_01HXY9P3R7K2BC",
        Title = "GCP data pipeline → Azure",
        SourceCloud = SourceCloud.Gcp,
        IntermediateCloud = SourceCloud.Aws,
        Status = RunStatus.Completed,
        CreatedAt = DateTimeOffset.Parse("2026-05-29T09:11:42Z"),
        DurationSeconds = 121,
        SourceArtifact = new SourceArtifact
        {
            Kind = SourceArtifactKind.Terraform,
            Name = "data-pipeline.tf",
            SourcePath = "samples/gcp/data-pipeline.tf",
            Prose = "Pub/Sub → Dataflow streaming → BigQuery analytics table partitioned by day; Cloud Run producer + analytics consumer; GCS archive bucket with Nearline lifecycle; WIF for GitHub Actions.",
            Excerpt = "resource \"google_pubsub_topic\" \"events\" { name = \"events\" }\nresource \"google_dataflow_flex_template_job\" \"stream\" { }\nresource \"google_bigquery_table\" \"events\" { time_partitioning { type = \"DAY\" field = \"event_time\" } }\nresource \"google_cloud_run_v2_service\" \"producer\" { }"
        },
        Mapping = new MappingRow[]
        {
            new() { Layer = MappingLayer.Compute, Source = "Cloud Run (2 services)", Intermediate = "ECS Fargate (2 services)", Azure = "Container Apps (2 apps, consumption-only)" },
            new() { Layer = MappingLayer.Compute, Source = "Dataflow (streaming)", Intermediate = "Kinesis Data Analytics", Azure = "Stream Analytics + Event Hubs" },
            new() { Layer = MappingLayer.Data, Source = "BigQuery", Intermediate = "Redshift Serverless", Azure = "Synapse Serverless SQL pool (data lake over ADLS Gen2)", Notes = "True equivalent — both pay-per-query analytic stores." },
            new() { Layer = MappingLayer.Data, Source = "Pub/Sub", Intermediate = "Kinesis Data Streams", Azure = "Event Hubs (Premium, 1 throughput unit)" },
            new() { Layer = MappingLayer.Identity, Source = "Workload Identity Federation", Intermediate = "IAM OIDC trust", Azure = "Federated Managed Identities + Entra Workload ID" }
        },
        Cost = new CostSummary
        {
            InputTokens = 22_310,
            OutputTokens = 11_840,
            EmbeddingTokens = 28_120,
            SearchQueries = 44,
            ModelCostUsd = 0.52m,
            SearchCostUsd = 0.03m,
            TotalUsd = 0.55m,
            ByModel = new CostBreakdownEntry[]
            {
                new() { Label = "gpt-4.1", Kind = CostBreakdownKind.Model, InputTokens = 10_810, OutputTokens = 5_900, Usd = 0.36m },
                new() { Label = "gpt-4.1-mini", Kind = CostBreakdownKind.Model, InputTokens = 11_500, OutputTokens = 5_940, Usd = 0.09m },
                new() { Label = "text-embedding-3-large", Kind = CostBreakdownKind.Model, EmbeddingTokens = 28_120, Usd = 0.07m },
                new() { Label = "AI Search queries", Kind = CostBreakdownKind.Search, SearchQueries = 44, Usd = 0.03m }
            },
            ByAgent = new CostBreakdownEntry[]
            {
                new() { Label = "Orchestrator", Kind = CostBreakdownKind.Agent, Usd = 0.08m },
                new() { Label = "Intake", Kind = CostBreakdownKind.Agent, Usd = 0.03m },
                new() { Label = "SourceCloudSpecialist", Kind = CostBreakdownKind.Agent, Usd = 0.11m },
                new() { Label = "AzureSpecialist", Kind = CostBreakdownKind.Agent, Usd = 0.12m },
                new() { Label = "Mapping", Kind = CostBreakdownKind.Agent, Usd = 0.06m },
                new() { Label = "Architecture", Kind = CostBreakdownKind.Agent, Usd = 0.05m },
                new() { Label = "IaC", Kind = CostBreakdownKind.Agent, Usd = 0.05m },
                new() { Label = "Security", Kind = CostBreakdownKind.Agent, Usd = 0.03m },
                new() { Label = "Cost", Kind = CostBreakdownKind.Agent, Usd = 0.01m },
                new() { Label = "Validation", Kind = CostBreakdownKind.Agent, Usd = 0.01m }
            }
        },
        Waf = new WafFindings
        {
            Reliability = new[]
            {
                "Event Hubs Premium recommended over Standard for zone redundancy and capture.",
                "Stream Analytics jobs should run in two regions with metric-based failover."
            },
            Security = new[]
            {
                "Container Apps revisions pull images from ACR via AcrPull on managed identity.",
                "ADLS Gen2 uses Customer-Managed Keys + Private Endpoint."
            },
            Cost = new[]
            {
                "Consider Premium SSD v2 for the Synapse-attached storage to right-size IOPS independently."
            },
            Operations = new[]
            {
                "Stream Analytics diagnostic settings → Log Analytics with 30-day retention."
            },
            PerformanceEfficiency = new[]
            {
                "Container Apps consumption-only is cheapest for spiky throughput; switch to Dedicated only if sustained."
            }
        },
        Bicep = "// Bicep skeleton (truncated for demo)\nmodule eventhubs './modules/eventhubs.bicep' = {\n  name: 'eh'\n  params: { sku: 'Premium', capacity: 1 }\n}\n",
        Terraform = "# Terraform skeleton (truncated for demo)\nresource \"azurerm_eventhub_namespace\" \"this\" {\n  name                = \"ehns-translator-demo\"\n  resource_group_name = azurerm_resource_group.this.name\n  location            = var.location\n  sku                 = \"Premium\"\n  capacity            = 1\n}\n",
        DiagramSummary = "Event Hubs Premium → Stream Analytics → ADLS Gen2 ←→ Synapse Serverless. Container Apps host the producer and consumer services."
    };

    private static Run BuildAwsServerlessRunning() => new()
    {
        Id = "run_01HXX8N4Q9L7DM",
        Title = "AWS serverless API → Azure",
        SourceCloud = SourceCloud.Aws,
        IntermediateCloud = SourceCloud.Gcp,
        Status = RunStatus.Running,
        CreatedAt = DateTimeOffset.Parse("2026-06-02T11:02:09Z"),
        SourceArtifact = new SourceArtifact
        {
            Kind = SourceArtifactKind.Terraform,
            Name = "serverless-api.tf",
            SourcePath = "samples/aws/serverless-api.tf",
            Prose = "API Gateway HTTP API → Lambda (Node 20) → DynamoDB single-table; SQS queue + worker Lambda; Cognito for auth; pay-per-request everywhere.",
            Excerpt = "resource \"aws_apigatewayv2_api\" \"main\" { protocol_type = \"HTTP\" }\nresource \"aws_lambda_function\" \"api\" { runtime = \"nodejs20.x\" memory_size = 512 }\nresource \"aws_dynamodb_table\" \"main\" { billing_mode = \"PAY_PER_REQUEST\" }\nresource \"aws_sqs_queue\" \"fulfillment\" { }"
        },
        Cost = new CostSummary
        {
            InputTokens = 5_120,
            OutputTokens = 1_220,
            EmbeddingTokens = 6_400,
            SearchQueries = 9,
            ModelCostUsd = 0.07m,
            SearchCostUsd = 0.01m,
            TotalUsd = 0.08m
        },
        Waf = new WafFindings()
    };

    private static Run BuildGcpGkeFailed() => new()
    {
        Id = "run_01HXV2C7B6F3GH",
        Title = "GCP GKE → Azure (failed)",
        SourceCloud = SourceCloud.Gcp,
        IntermediateCloud = SourceCloud.Aws,
        Status = RunStatus.Failed,
        CreatedAt = DateTimeOffset.Parse("2026-05-28T16:48:51Z"),
        DurationSeconds = 19,
        SourceArtifact = new SourceArtifact
        {
            Kind = SourceArtifactKind.Kubernetes,
            Name = "gke-cluster.yaml",
            SourcePath = "samples/gcp/gke-cluster.yaml",
            Prose = "GKE Autopilot Deployment (app + cloud-sql-proxy sidecar) with HPA 3-20 on 60% CPU, fronted by a LoadBalancer Service, using Workload Identity for GCS access.",
            Excerpt = "apiVersion: apps/v1\nkind: Deployment\nmetadata: { name: checkout, namespace: checkout }\nspec:\n  replicas: 3\n  template:\n    spec:\n      containers:\n        - name: app\n        - name: cloud-sql-proxy"
        },
        Cost = new CostSummary
        {
            InputTokens = 1_240,
            OutputTokens = 180,
            EmbeddingTokens = 0,
            SearchQueries = 2,
            ModelCostUsd = 0.02m,
            SearchCostUsd = 0.0m,
            TotalUsd = 0.02m
        },
        Waf = new WafFindings(),
        DiagramSummary = "Intake agent could not parse the uploaded GKE YAML — see /help for troubleshooting."
    };
}
