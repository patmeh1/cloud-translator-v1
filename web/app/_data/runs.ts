// Mock data + types for Phase 0.5. Phase 1 swaps these for a real API client
// that hits CloudTranslator.Api endpoints (POST /api/runs, GET /api/runs, etc).

export type RunStatus = "pending" | "running" | "completed" | "failed";

export type SourceCloud = "aws" | "gcp";

export interface CostBreakdownEntry {
  /** Either a model deployment name or an agent name. */
  label: string;
  /** "model" rows show input/output tokens; "agent" rows aggregate by agent. */
  kind: "model" | "agent" | "search";
  inputTokens?: number;
  outputTokens?: number;
  embeddingTokens?: number;
  searchQueries?: number;
  usd: number;
}

export interface CostSummary {
  inputTokens: number;
  outputTokens: number;
  embeddingTokens: number;
  searchQueries: number;
  modelCostUsd: number;
  searchCostUsd: number;
  totalUsd: number;
  byModel: CostBreakdownEntry[];
  byAgent: CostBreakdownEntry[];
}

export interface MappingRow {
  layer: "compute" | "data" | "networking" | "identity" | "observability" | "integration";
  source: string;
  intermediate: string;
  azure: string;
  notes?: string;
}

export interface WafFindings {
  reliability: string[];
  security: string[];
  cost: string[];
  operations: string[];
  performanceEfficiency: string[];
}

export type SalesCategory =
  | "value"
  | "performance"
  | "security"
  | "ai"
  | "hybrid"
  | "ecosystem";

export interface SalesPoint {
  title: string;
  detail: string;
  /** Headline metric chip shown next to the title (e.g. "Up to 85% off"). */
  metric?: string;
  category: SalesCategory;
}

export interface AzureSalesPitch {
  headline: string;
  summary: string;
  keyPoints: SalesPoint[];
  /** Short "only on Azure" differentiator bullets. */
  differentiators: string[];
}

export type ConfidenceBand = "low" | "medium" | "high" | "veryHigh";
export type ConfidenceFactorImpact = "positive" | "neutral" | "risk";

export interface ConfidenceFactor {
  label: string;
  /** 0..30 contribution weight. */
  weight: number;
  impact: ConfidenceFactorImpact;
  notes?: string;
}

export interface MigrationConfidence {
  /** 0..100. Higher = more evidence this lands cleanly on Azure. */
  score: number;
  band: ConfidenceBand;
  rationale: string;
  factors: ConfidenceFactor[];
}

export type LearnResourceKind =
  | "doc"
  | "learningPath"
  | "reference"
  | "architectureCenter"
  | "tool"
  | "sample";

export interface LearnResource {
  title: string;
  url: string;
  kind: LearnResourceKind;
  description?: string;
  tags: string[];
}

export type AgentActivityStatus =
  | "pending"
  | "running"
  | "completed"
  | "skipped"
  | "failed";

export type AgentMessageKind =
  | "request"
  | "response"
  | "handoff"
  | "broadcast"
  | "question"
  | "answer"
  | "critique";

export type ProposedAgentStatus = "proposed" | "planned" | "inProgress";

export interface AgentActivity {
  agent: string;
  role: string;
  status: AgentActivityStatus;
  currentStep: string;
  startedAt?: string;
  completedAt?: string;
  durationMs?: number;
  inputTokens?: number;
  outputTokens?: number;
  costUsd?: number;
  output?: string;
  inputs: string[];
  outputs: string[];
}

export interface AgentMessage {
  sequence: number;
  at: string;
  from: string;
  to: string;
  kind: AgentMessageKind;
  topic: string;
  summary: string;
  refId?: string;
}

export interface AgentTopology {
  startedAt: string;
  completedAt: string;
  totalDurationMs: number;
  activities: AgentActivity[];
  messages: AgentMessage[];
}

export interface ProposedAgent {
  name: string;
  role: string;
  why: string;
  status: ProposedAgentStatus;
  priority: number;
  inputs: string[];
  outputs: string[];
  dependsOn: string[];
}

export interface SourceArtifact {
  /** "terraform" / "kubernetes" / "prose" / "diagram". */
  kind: "terraform" | "kubernetes" | "prose" | "diagram";
  /** Display name shown to the user ("3-tier-webapp.tf"). */
  name: string;
  /** Optional prose summary that was submitted alongside / instead of a file. */
  prose?: string;
  /** Code excerpt to render in a <pre>. */
  excerpt?: string;
  /** Repo-relative path to the full sample, if this came from /samples. */
  sourcePath?: string;
}

export interface Run {
  id: string;
  title: string;
  sourceCloud: SourceCloud;
  /** AWS source flows through GCP; GCP source flows through AWS. */
  intermediateCloud: SourceCloud;
  status: RunStatus;
  createdAt: string; // ISO
  durationSeconds?: number;
  sourceArtifact: SourceArtifact;
  mapping: MappingRow[];
  cost: CostSummary;
  waf: WafFindings;
  bicep: string;
  terraform: string;
  diagramSummary: string;
  /** Optional Mermaid source for the target architecture diagram. */
  diagramMermaid?: string;
  /** Azure sales pitch customized to the source cloud. Phase 1.0+ runs only. */
  sales?: AzureSalesPitch;
  /** Quantified migration confidence (0..100) with factor breakdown. */
  confidence?: MigrationConfidence;
  /** Curated Microsoft Learn pointers customized to the source + mapping. */
  learnResources?: LearnResource[];
  /** Per-agent activity + agent-to-agent message log for this run. */
  agentTopology?: AgentTopology;
  /** Roadmap of focused specialist agents we could add next. */
  proposedAgents?: ProposedAgent[];
  /** Optional business use case the workload supports. */
  businessUseCase?: string;
  /** Optional business goal driving the migration. */
  businessGoal?: string;
  /** SHA-256 fingerprint of the inputs (server-computed). */
  inputHash?: string;
  /** Visio MCP-ready spec emitted by the VisioMcpAgent. */
  visioSpec?: VisioSpec;
}

// ---- Visio MCP spec ----

/** Single shape in the Visio MCP spec — one Azure-service token from a mapping row. */
export interface VisioSpecNode {
  id: string;
  layer: string;
  label: string;
  azureService?: string;
  displayName?: string;
  iconCategory?: string;
  /** Path under iconPack.localRoot. May be null when the manifest had no match. */
  iconRelativePath?: string;
  iconResolved: boolean;
}

/** Directed edge in the Visio MCP spec — mirrors a Mermaid arrow. */
export interface VisioSpecEdge {
  from: string;
  to: string;
  label?: string;
}

/** Pointer to the icon pack referenced by node icon paths. */
export interface VisioSpecIconPack {
  source: string;
  version: string;
  downloadUrl: string;
  /** Repo-relative root under which iconRelativePath entries resolve. */
  localRoot: string;
}

/** Hand-off contract for the Visio MCP server VS Code extension. */
export interface VisioSpec {
  runId: string;
  title: string;
  generatedAt: string;
  mermaidSource: string;
  iconPack: VisioSpecIconPack;
  nodes: VisioSpecNode[];
  edges: VisioSpecEdge[];
  instructions: string;
  mcpServerMarketplaceUrl: string;
}

// ---- Seed data ----

const seedRuns: Run[] = [
  {
    id: "run_01HXYZ7K3M2QA8",
    title: "AWS 3-tier web app → Azure",
    sourceCloud: "aws",
    intermediateCloud: "gcp",
    status: "completed",
    createdAt: "2026-05-30T14:22:18Z",
    durationSeconds: 84,
    sourceArtifact: {
      kind: "terraform",
      name: "3-tier-webapp.tf",
      sourcePath: "samples/aws/3-tier-webapp.tf",
      prose:
        "A Node.js API on EC2 behind an ALB, RDS PostgreSQL multi-AZ, three S3 buckets, Lambda thumbnailer triggered off S3 uploads, Cognito user pool, Route 53.",
      excerpt:
        "resource \"aws_lb\" \"app\" { load_balancer_type = \"application\" }\nresource \"aws_db_instance\" \"app\" { engine = \"postgres\" instance_class = \"db.r6g.large\" multi_az = true }\nresource \"aws_lambda_function\" \"thumbnail\" { runtime = \"nodejs20.x\" memory_size = 1024 }",
    },
    mapping: [
      {
        layer: "compute",
        source: "EC2 (m6i.large × 4)",
        intermediate: "GCE n2-standard-2 × 4",
        azure: "App Service Plan P1v3 × 4",
        notes: "Shifted from IaaS to PaaS to reduce ops burden.",
      },
      {
        layer: "compute",
        source: "Lambda (Node 20)",
        intermediate: "Cloud Functions Gen 2",
        azure: "Azure Functions (Flex Consumption, Node 20)",
      },
      {
        layer: "data",
        source: "RDS PostgreSQL 15 (db.r6g.large)",
        intermediate: "Cloud SQL for PostgreSQL 15",
        azure: "Azure Database for PostgreSQL Flexible Server (GP_Standard_D2ds_v5)",
      },
      {
        layer: "data",
        source: "S3 (3 buckets)",
        intermediate: "Cloud Storage (3 buckets)",
        azure: "Storage Account + 3 blob containers (StorageV2, RA-GRS)",
      },
      {
        layer: "networking",
        source: "ALB + Route 53",
        intermediate: "GCLB + Cloud DNS",
        azure: "Front Door Premium + Azure DNS",
      },
      {
        layer: "identity",
        source: "IAM roles for EC2",
        intermediate: "GCP service accounts",
        azure: "System-assigned Managed Identities + RBAC",
        notes: "All data-plane auth via AAD.",
      },
      {
        layer: "observability",
        source: "CloudWatch Logs + Metrics",
        intermediate: "Cloud Logging + Monitoring",
        azure: "Log Analytics + Application Insights",
      },
    ],
    cost: {
      inputTokens: 18_420,
      outputTokens: 9_180,
      embeddingTokens: 24_310,
      searchQueries: 38,
      modelCostUsd: 0.41,
      searchCostUsd: 0.02,
      totalUsd: 0.43,
      byModel: [
        {
          label: "gpt-4.1",
          kind: "model",
          inputTokens: 8_220,
          outputTokens: 4_180,
          usd: 0.27,
        },
        {
          label: "gpt-4.1-mini",
          kind: "model",
          inputTokens: 10_200,
          outputTokens: 5_000,
          usd: 0.08,
        },
        {
          label: "text-embedding-3-large",
          kind: "model",
          embeddingTokens: 24_310,
          usd: 0.06,
        },
        {
          label: "AI Search queries",
          kind: "search",
          searchQueries: 38,
          usd: 0.02,
        },
      ],
      byAgent: [
        { label: "Orchestrator", kind: "agent", usd: 0.06 },
        { label: "Intake", kind: "agent", usd: 0.03 },
        { label: "SourceCloudSpecialist", kind: "agent", usd: 0.08 },
        { label: "AzureSpecialist", kind: "agent", usd: 0.09 },
        { label: "Mapping", kind: "agent", usd: 0.05 },
        { label: "Architecture", kind: "agent", usd: 0.04 },
        { label: "IaC", kind: "agent", usd: 0.04 },
        { label: "Security", kind: "agent", usd: 0.02 },
        { label: "Cost", kind: "agent", usd: 0.01 },
        { label: "Validation", kind: "agent", usd: 0.01 },
      ],
    },
    waf: {
      reliability: [
        "App Service plan recommended with `zoneRedundant=true` once SKU is P1v3 in a zonal region.",
        "PostgreSQL Flexible Server should enable ZRS storage + same-zone HA.",
      ],
      security: [
        "All data-plane connections use Managed Identity + `disableLocalAuth=true`.",
        "Private Endpoints recommended for Storage and PostgreSQL.",
      ],
      cost: [
        "Consider Azure Reservations for App Service Plan if usage > 18 months.",
        "Hot tier blobs > 30 days unaccessed → lifecycle to Cool.",
      ],
      operations: [
        "Diagnostic settings ship all logs to Log Analytics.",
        "App Insights live metrics enabled.",
      ],
      performanceEfficiency: [
        "Front Door Premium caches static assets at edge.",
      ],
    },
    bicep:
      "// Bicep skeleton (truncated for demo)\n// targetScope = 'resourceGroup'\n\nmodule app './modules/appservice.bicep' = {\n  name: 'app'\n  params: { location: location, sku: 'P1v3', zoneRedundant: true }\n}\n\nmodule db './modules/postgres.bicep' = {\n  name: 'db'\n  params: { skuName: 'Standard_D2ds_v5', haMode: 'SameZone' }\n}\n",
    terraform:
      "# Terraform skeleton (truncated for demo)\nresource \"azurerm_service_plan\" \"app\" {\n  name                = \"asp-translator-demo\"\n  resource_group_name = azurerm_resource_group.this.name\n  location            = var.location\n  os_type             = \"Linux\"\n  sku_name            = \"P1v3\"\n  zone_balancing_enabled = true\n}\n",
    diagramSummary:
      "Front Door → App Service (3 instances, zone-redundant) → PostgreSQL Flexible Server (HA). Functions handle async work via Service Bus. Blob storage for media. AAD-only auth.",
  },
  {
    id: "run_01HXY9P3R7K2BC",
    title: "GCP data pipeline → Azure",
    sourceCloud: "gcp",
    intermediateCloud: "aws",
    status: "completed",
    createdAt: "2026-05-29T09:11:42Z",
    durationSeconds: 121,
    sourceArtifact: {
      kind: "terraform",
      name: "data-pipeline.tf",
      sourcePath: "samples/gcp/data-pipeline.tf",
      prose:
        "Pub/Sub → Dataflow streaming → BigQuery analytics table partitioned by day; Cloud Run producer + analytics consumer; GCS archive bucket with Nearline lifecycle; WIF for GitHub Actions.",
      excerpt:
        "resource \"google_pubsub_topic\" \"events\" { name = \"events\" }\nresource \"google_dataflow_flex_template_job\" \"stream\" { }\nresource \"google_bigquery_table\" \"events\" { time_partitioning { type = \"DAY\" field = \"event_time\" } }\nresource \"google_cloud_run_v2_service\" \"producer\" { }",
    },
    mapping: [
      {
        layer: "compute",
        source: "Cloud Run (2 services)",
        intermediate: "ECS Fargate (2 services)",
        azure: "Container Apps (2 apps, consumption-only)",
      },
      {
        layer: "compute",
        source: "Dataflow (streaming)",
        intermediate: "Kinesis Data Analytics",
        azure: "Stream Analytics + Event Hubs",
      },
      {
        layer: "data",
        source: "BigQuery",
        intermediate: "Redshift Serverless",
        azure: "Synapse Serverless SQL pool (data lake over ADLS Gen2)",
        notes: "True equivalent — both pay-per-query analytic stores.",
      },
      {
        layer: "data",
        source: "Pub/Sub",
        intermediate: "Kinesis Data Streams",
        azure: "Event Hubs (Premium, 1 throughput unit)",
      },
      {
        layer: "identity",
        source: "Workload Identity Federation",
        intermediate: "IAM OIDC trust",
        azure: "Federated Managed Identities + Entra Workload ID",
      },
    ],
    cost: {
      inputTokens: 22_310,
      outputTokens: 11_840,
      embeddingTokens: 28_120,
      searchQueries: 44,
      modelCostUsd: 0.52,
      searchCostUsd: 0.03,
      totalUsd: 0.55,
      byModel: [
        {
          label: "gpt-4.1",
          kind: "model",
          inputTokens: 10_810,
          outputTokens: 5_900,
          usd: 0.36,
        },
        {
          label: "gpt-4.1-mini",
          kind: "model",
          inputTokens: 11_500,
          outputTokens: 5_940,
          usd: 0.09,
        },
        {
          label: "text-embedding-3-large",
          kind: "model",
          embeddingTokens: 28_120,
          usd: 0.07,
        },
        {
          label: "AI Search queries",
          kind: "search",
          searchQueries: 44,
          usd: 0.03,
        },
      ],
      byAgent: [
        { label: "Orchestrator", kind: "agent", usd: 0.08 },
        { label: "Intake", kind: "agent", usd: 0.03 },
        { label: "SourceCloudSpecialist", kind: "agent", usd: 0.11 },
        { label: "AzureSpecialist", kind: "agent", usd: 0.12 },
        { label: "Mapping", kind: "agent", usd: 0.06 },
        { label: "Architecture", kind: "agent", usd: 0.05 },
        { label: "IaC", kind: "agent", usd: 0.05 },
        { label: "Security", kind: "agent", usd: 0.03 },
        { label: "Cost", kind: "agent", usd: 0.01 },
        { label: "Validation", kind: "agent", usd: 0.01 },
      ],
    },
    waf: {
      reliability: [
        "Event Hubs Premium recommended over Standard for zone redundancy and capture.",
        "Stream Analytics jobs should run in two regions with metric-based failover.",
      ],
      security: [
        "Container Apps revisions pull images from ACR via AcrPull on managed identity.",
        "ADLS Gen2 uses Customer-Managed Keys + Private Endpoint.",
      ],
      cost: [
        "Consider Premium SSD v2 for the Synapse-attached storage to right-size IOPS independently.",
      ],
      operations: [
        "Stream Analytics diagnostic settings → Log Analytics with 30-day retention.",
      ],
      performanceEfficiency: [
        "Container Apps consumption-only is cheapest for spiky throughput; switch to Dedicated only if sustained.",
      ],
    },
    bicep:
      "// Bicep skeleton (truncated for demo)\nmodule eventhubs './modules/eventhubs.bicep' = {\n  name: 'eh'\n  params: { sku: 'Premium', capacity: 1 }\n}\n",
    terraform:
      "# Terraform skeleton (truncated for demo)\nresource \"azurerm_eventhub_namespace\" \"this\" {\n  name                = \"ehns-translator-demo\"\n  resource_group_name = azurerm_resource_group.this.name\n  location            = var.location\n  sku                 = \"Premium\"\n  capacity            = 1\n}\n",
    diagramSummary:
      "Event Hubs Premium → Stream Analytics → ADLS Gen2 ←→ Synapse Serverless. Container Apps host the producer and consumer services.",
  },
  {
    id: "run_01HXX8N4Q9L7DM",
    title: "AWS serverless API → Azure",
    sourceCloud: "aws",
    intermediateCloud: "gcp",
    status: "running",
    createdAt: "2026-06-02T11:02:09Z",
    sourceArtifact: {
      kind: "terraform",
      name: "serverless-api.tf",
      sourcePath: "samples/aws/serverless-api.tf",
      prose:
        "API Gateway HTTP API → Lambda (Node 20) → DynamoDB single-table; SQS queue + worker Lambda; Cognito for auth; pay-per-request everywhere.",
      excerpt:
        "resource \"aws_apigatewayv2_api\" \"main\" { protocol_type = \"HTTP\" }\nresource \"aws_lambda_function\" \"api\" { runtime = \"nodejs20.x\" memory_size = 512 }\nresource \"aws_dynamodb_table\" \"main\" { billing_mode = \"PAY_PER_REQUEST\" }\nresource \"aws_sqs_queue\" \"fulfillment\" { }",
    },
    mapping: [],
    cost: {
      inputTokens: 5_120,
      outputTokens: 1_220,
      embeddingTokens: 6_400,
      searchQueries: 9,
      modelCostUsd: 0.07,
      searchCostUsd: 0.01,
      totalUsd: 0.08,
      byModel: [],
      byAgent: [],
    },
    waf: {
      reliability: [],
      security: [],
      cost: [],
      operations: [],
      performanceEfficiency: [],
    },
    bicep: "",
    terraform: "",
    diagramSummary: "",
  },
  {
    id: "run_01HXV2C7B6F3GH",
    title: "GCP GKE → Azure (failed)",
    sourceCloud: "gcp",
    intermediateCloud: "aws",
    status: "failed",
    createdAt: "2026-05-28T16:48:51Z",
    durationSeconds: 19,
    sourceArtifact: {
      kind: "kubernetes",
      name: "gke-cluster.yaml",
      sourcePath: "samples/gcp/gke-cluster.yaml",
      prose:
        "GKE Autopilot Deployment (app + cloud-sql-proxy sidecar) with HPA 3-20 on 60% CPU, fronted by a LoadBalancer Service, using Workload Identity for GCS access.",
      excerpt:
        "apiVersion: apps/v1\nkind: Deployment\nmetadata: { name: checkout, namespace: checkout }\nspec:\n  replicas: 3\n  template:\n    spec:\n      containers:\n        - name: app\n        - name: cloud-sql-proxy",
    },
    mapping: [],
    cost: {
      inputTokens: 1_240,
      outputTokens: 180,
      embeddingTokens: 0,
      searchQueries: 2,
      modelCostUsd: 0.02,
      searchCostUsd: 0.0,
      totalUsd: 0.02,
      byModel: [],
      byAgent: [],
    },
    waf: {
      reliability: [],
      security: [],
      cost: [],
      operations: [],
      performanceEfficiency: [],
    },
    bicep: "",
    terraform: "",
    diagramSummary:
      "Intake agent could not parse the uploaded GKE YAML — see /help for troubleshooting.",
  },
];

export function listRuns(): Run[] {
  return [...seedRuns].sort((a, b) =>
    a.createdAt < b.createdAt ? 1 : a.createdAt > b.createdAt ? -1 : 0,
  );
}

export function getRun(id: string): Run | undefined {
  return seedRuns.find((r) => r.id === id);
}

export function formatUsd(n: number): string {
  return new Intl.NumberFormat("en-US", {
    style: "currency",
    currency: "USD",
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(n);
}

export function formatNumber(n: number): string {
  return new Intl.NumberFormat("en-US").format(n);
}

export function statusBadgeClasses(status: RunStatus): string {
  switch (status) {
    case "completed":
      return "bg-emerald-100 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300";
    case "running":
      return "bg-blue-100 text-blue-700 dark:bg-blue-950 dark:text-blue-300";
    case "pending":
      return "bg-amber-100 text-amber-700 dark:bg-amber-950 dark:text-amber-300";
    case "failed":
      return "bg-rose-100 text-rose-700 dark:bg-rose-950 dark:text-rose-300";
  }
}
