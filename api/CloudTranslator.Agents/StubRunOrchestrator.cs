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

        // Mapping strategy:
        //  1. If the source is AWS and we can spot specific AWS services in
        //     prose/artifact name/artifact prose, emit one row per service
        //     (1:1 / 1:many to Azure equivalents).
        //  2. Otherwise if the source is AWS and an image artifact is
        //     attached (real OCR lands in Phase 1.1), fall back to a curated
        //     "common AWS web architecture" set so the demo still shows a
        //     meaningful service-level table.
        //  3. Otherwise use the generic five-row layer mapping.
        IReadOnlyList<MappingRow> mapping;
        if (request.SourceCloud == SourceCloud.Aws)
        {
            var detected = DetectAwsServices(request);
            if (detected.Count == 0
                && request.SourceArtifact?.Kind == SourceArtifactKind.Diagram)
            {
                detected = DefaultAwsArchitectureSet();
            }
            mapping = detected.Count > 0
                ? BuildAwsServiceMapping(detected, intermediate)
                : DefaultMapping(request.SourceCloud, intermediate);
        }
        else if (request.SourceCloud == SourceCloud.Gcp)
        {
            // Mirror of the AWS path: detect service mentions, fall back to a
            // common-architecture set for image uploads, else use the generic
            // layer rollup. Without this branch GCP runs always landed in
            // DefaultMapping which only shows the five-row layer summary.
            var detected = DetectGcpServices(request);
            if (detected.Count == 0
                && request.SourceArtifact?.Kind == SourceArtifactKind.Diagram)
            {
                detected = DefaultGcpArchitectureSet();
            }
            mapping = detected.Count > 0
                ? BuildGcpServiceMapping(detected, intermediate)
                : DefaultMapping(request.SourceCloud, intermediate);
        }
        else
        {
            mapping = DefaultMapping(request.SourceCloud, intermediate);
        }

        var cost = DefaultCost();
        var waf = DefaultWaf();

        var region = string.IsNullOrWhiteSpace(request.TargetRegion)
            ? "swedencentral"
            : request.TargetRegion!.Trim();

        var diagram = BuildMermaid(request.SourceCloud, intermediate, mapping);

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
            DiagramMermaid = diagram,
            Sales = BuildSalesPitch(request.SourceCloud),
            Confidence = BuildConfidence(request.SourceCloud, artifact, request.Prose, region, mapping),
            LearnResources = BuildLearnResources(request.SourceCloud, mapping),
            AgentTopology = BuildAgentTopology(now, request.SourceCloud, intermediate, artifact, mapping),
            ProposedAgents = BuildProposedAgents(request.SourceCloud),
            BusinessUseCase = string.IsNullOrWhiteSpace(request.BusinessUseCase) ? null : request.BusinessUseCase!.Trim(),
            BusinessGoal = string.IsNullOrWhiteSpace(request.BusinessGoal) ? null : request.BusinessGoal!.Trim(),
            InputHash = ComputeInputHash(request),
            VisioSpec = BuildVisioSpec(id, title, now, diagram, mapping),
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

    // ---- AWS service catalog + detection (Phase 1.0 stub) ----
    //
    // The five-row layer mapping above is a useful default when we know
    // nothing about the source, but when a user pastes prose or uploads an
    // AWS architecture diagram we can do much better: one row per *specific*
    // AWS service mapped to its Azure equivalent. That is what
    // BuildAwsServiceMapping does. Future Phase 1.1 OCR work will populate
    // detected services from real image analysis; this stub matches against
    // prose + filename keywords.

    private sealed record AwsServiceEntry(
        string AwsName,
        string AzureService,
        MappingLayer Layer,
        string Notes,
        string[] Keywords);

    /// <summary>Curated 1:1 / 1:many AWS → Azure service catalog. Order matters
    /// for tie-breaking: more specific keywords first (e.g. "API Gateway"
    /// before "Gateway"). Keywords are matched case-insensitively against the
    /// concatenated prose + artifact name + artifact prose using word-boundary
    /// regex, so generic English words won't accidentally trigger a row.</summary>
    private static readonly IReadOnlyList<AwsServiceEntry> KnownAwsServices = new[]
    {
        new AwsServiceEntry("Amazon CloudFront",       "Front Door · CDN",                                  MappingLayer.Networking,    "Global edge with WAF in one resource.",                     new[] { "CloudFront" }),
        new AwsServiceEntry("Amazon Route 53",         "Azure DNS",                                         MappingLayer.Networking,    "Authoritative DNS with alias records.",                     new[] { "Route 53", "Route53" }),
        new AwsServiceEntry("Elastic Load Balancing",  "Application Gateway · Load Balancer",               MappingLayer.Networking,    "ALB→App Gateway (L7), NLB→Standard LB (L4).",               new[] { "ALB", "ELB", "NLB", "Elastic Load Balanc" }),
        new AwsServiceEntry("Amazon VPC",              "VNet · NSGs",                                       MappingLayer.Networking,    "Subnets + route tables map 1:1.",                           new[] { "VPC", "Virtual Private Cloud" }),
        new AwsServiceEntry("AWS WAF",                 "Azure Web Application Firewall",                    MappingLayer.Networking,    "Bundled into Front Door / App Gateway.",                    new[] { "AWS WAF", "WAFv2" }),
        new AwsServiceEntry("AWS Shield",              "Azure DDoS Protection",                             MappingLayer.Networking,    "Standard tier is on by default; Premium is paid.",          new[] { "AWS Shield", "Shield Advanced" }),

        new AwsServiceEntry("Amazon API Gateway",      "Azure API Management",                              MappingLayer.Integration,   "Same job — REST, OpenAPI, throttling, JWT validation.",     new[] { "API Gateway", "APIGateway" }),
        new AwsServiceEntry("AWS AppSync",             "API Management + SignalR",                          MappingLayer.Integration,   "GraphQL + WebSocket subscriptions via APIM and SignalR.",   new[] { "AppSync" }),
        new AwsServiceEntry("Amazon SQS",              "Service Bus · Storage Queues",                      MappingLayer.Integration,   "Standard SQS→Storage Queues; FIFO→Service Bus sessions.",   new[] { "SQS", "Simple Queue Service" }),
        new AwsServiceEntry("Amazon SNS",              "Event Grid · Notification Hubs",                    MappingLayer.Integration,   "Topic fan-out + push notifications.",                       new[] { "SNS", "Simple Notification Service" }),
        new AwsServiceEntry("Amazon EventBridge",      "Event Grid",                                        MappingLayer.Integration,   "Schema registry + event routing.",                          new[] { "EventBridge" }),
        new AwsServiceEntry("Amazon Kinesis",          "Event Hubs",                                        MappingLayer.Integration,   "Throughput units replace shards.",                          new[] { "Kinesis" }),
        new AwsServiceEntry("AWS Step Functions",      "Logic Apps · Durable Functions",                    MappingLayer.Integration,   "Visual orchestration → Logic Apps; code → Durable.",        new[] { "Step Functions" }),

        new AwsServiceEntry("AWS Lambda",              "Azure Functions",                                   MappingLayer.Compute,       "Flex Consumption matches Lambda economics.",                new[] { "Lambda" }),
        new AwsServiceEntry("Amazon EC2",              "Azure Virtual Machines",                            MappingLayer.Compute,       "Reserved Instances + Hybrid Benefit stack here.",           new[] { "EC2", "Elastic Compute" }),
        new AwsServiceEntry("AWS Fargate",             "Container Apps",                                    MappingLayer.Compute,       "Serverless containers, Dapr + KEDA built in.",              new[] { "Fargate" }),
        new AwsServiceEntry("Amazon ECS",              "Container Apps · AKS",                              MappingLayer.Compute,       "Container Apps for tasks; AKS for full Kubernetes.",        new[] { "ECS", "Elastic Container Service" }),
        new AwsServiceEntry("Amazon EKS",              "Azure Kubernetes Service",                          MappingLayer.Compute,       "AKS Automatic SKU matches EKS Auto-mode.",                  new[] { "EKS", "Elastic Kubernetes" }),
        new AwsServiceEntry("AWS Elastic Beanstalk",   "Azure App Service",                                 MappingLayer.Compute,       "Managed PaaS with deploy slots + autoscale.",               new[] { "Beanstalk", "Elastic Beanstalk" }),
        new AwsServiceEntry("AWS Amplify",             "Static Web Apps",                                   MappingLayer.Compute,       "Git-driven static frontends with managed APIs.",            new[] { "Amplify" }),
        new AwsServiceEntry("Amazon ECR",              "Azure Container Registry",                          MappingLayer.Compute,       "Geo-replicated, OCI-compatible.",                           new[] { "ECR", "Elastic Container Registry" }),

        new AwsServiceEntry("Amazon S3",               "Blob Storage",                                      MappingLayer.Data,          "Same primitives — buckets→containers, objects→blobs.",      new[] { "S3", "Simple Storage Service" }),
        new AwsServiceEntry("Amazon DynamoDB",         "Cosmos DB",                                         MappingLayer.Data,          "Use the NoSQL or Table API for parity.",                    new[] { "DynamoDB" }),
        new AwsServiceEntry("Amazon RDS",              "Azure DB for PostgreSQL · Azure SQL",               MappingLayer.Data,          "Flexible Server for Postgres/MySQL; Azure SQL for SQL.",    new[] { "RDS" }),
        new AwsServiceEntry("Amazon Aurora",           "Azure Cosmos DB for PostgreSQL · Azure SQL HA",     MappingLayer.Data,          "Cosmos for PostgreSQL gives Aurora-class horizontal scale.",new[] { "Aurora" }),
        new AwsServiceEntry("Amazon ElastiCache",      "Azure Managed Redis",                               MappingLayer.Data,          "Drop-in Redis with Enterprise tier features.",              new[] { "ElastiCache" }),
        new AwsServiceEntry("Amazon Neptune",          "Cosmos DB · Apache Gremlin API",                    MappingLayer.Data,          "Graph queries via Gremlin; convert openCypher offline.",    new[] { "Neptune" }),
        new AwsServiceEntry("Amazon OpenSearch",       "Azure AI Search",                                   MappingLayer.Data,          "Lucene-based with hybrid/vector retrievers built in.",      new[] { "OpenSearch", "Elasticsearch" }),
        new AwsServiceEntry("Amazon Redshift",         "Microsoft Fabric Warehouse · Synapse SQL",          MappingLayer.Data,          "Columnstore MPP analytics.",                                new[] { "Redshift" }),
        new AwsServiceEntry("Amazon Athena",           "Synapse Serverless SQL · Fabric SQL endpoint",      MappingLayer.Data,          "Ad-hoc SQL over storage with the same pay-per-scan model.", new[] { "Athena" }),
        new AwsServiceEntry("AWS Glue",                "Azure Data Factory · Synapse pipelines",            MappingLayer.Data,          "ETL with Spark; mapping data flows for low-code.",          new[] { "Glue" }),

        new AwsServiceEntry("Amazon Cognito",          "Microsoft Entra External ID",                       MappingLayer.Identity,      "External ID is Cognito-class CIAM for consumer apps.",      new[] { "Cognito" }),
        new AwsServiceEntry("AWS IAM",                 "Microsoft Entra ID · Azure RBAC",                   MappingLayer.Identity,      "Workforce identity + role assignments at scope.",           new[] { "AWS IAM", "\\bIAM\\b" }),
        new AwsServiceEntry("AWS KMS",                 "Azure Key Vault",                                   MappingLayer.Identity,      "Key Vault HSM tier covers customer-managed keys.",          new[] { "AWS KMS", "\\bKMS\\b" }),
        new AwsServiceEntry("AWS Secrets Manager",     "Azure Key Vault · Managed Identities",              MappingLayer.Identity,      "Reference secrets via @Microsoft.KeyVault references.",     new[] { "Secrets Manager" }),

        new AwsServiceEntry("Amazon CloudWatch",       "Log Analytics + Application Insights",              MappingLayer.Observability, "One workspace covers logs, metrics, traces, alerts.",       new[] { "CloudWatch" }),
        new AwsServiceEntry("AWS X-Ray",               "Application Insights distributed tracing",          MappingLayer.Observability, "OpenTelemetry-native ingestion.",                           new[] { "X-Ray", "XRay" }),
        new AwsServiceEntry("AWS CloudTrail",          "Azure Activity Log + Defender for Cloud",           MappingLayer.Observability, "Audit + posture management in one pane.",                   new[] { "CloudTrail" }),
        new AwsServiceEntry("AWS Config",              "Azure Policy + Defender for Cloud",                 MappingLayer.Observability, "Built-in initiatives map most Config rules 1:1.",           new[] { "AWS Config" }),

        new AwsServiceEntry("AWS CodePipeline",        "Azure DevOps Pipelines · GitHub Actions",           MappingLayer.Compute,       "YAML pipelines with Microsoft-hosted or self-hosted agents.", new[] { "CodePipeline" }),
        new AwsServiceEntry("AWS CodeBuild",           "Azure DevOps Pipelines · GitHub Actions",           MappingLayer.Compute,       "Build-as-a-service jobs with parallel pool support.",       new[] { "CodeBuild" }),
        new AwsServiceEntry("AWS CodeCommit",          "Azure DevOps Repos · GitHub",                       MappingLayer.Compute,       "Git hosting with PR + branch policies.",                    new[] { "CodeCommit" }),

        new AwsServiceEntry("Amazon Bedrock",          "Azure OpenAI · Microsoft Foundry",                  MappingLayer.Compute,       "Foundry hosts OpenAI, Mistral, Llama, DeepSeek in one catalog.", new[] { "Bedrock" }),
        new AwsServiceEntry("Amazon SageMaker",        "Azure Machine Learning",                            MappingLayer.Compute,       "Notebook → training → endpoint lifecycle.",                 new[] { "SageMaker" }),
        new AwsServiceEntry("Amazon Rekognition",      "Azure AI Vision",                                   MappingLayer.Compute,       "Image tagging, OCR, face / landmark detection.",            new[] { "Rekognition" }),
        new AwsServiceEntry("Amazon Comprehend",       "Azure AI Language",                                 MappingLayer.Compute,       "NER, sentiment, key-phrase extraction.",                    new[] { "Comprehend" }),
        new AwsServiceEntry("Amazon Textract",         "Azure AI Document Intelligence",                    MappingLayer.Compute,       "Prebuilt + custom document extraction models.",             new[] { "Textract" }),
        new AwsServiceEntry("Amazon Polly",            "Azure AI Speech (Text-to-Speech)",                  MappingLayer.Compute,       "Neural voices with style + role controls.",                 new[] { "Polly" }),
        new AwsServiceEntry("Amazon Transcribe",       "Azure AI Speech (Speech-to-Text)",                  MappingLayer.Compute,       "Real-time and batch with custom vocab.",                    new[] { "Transcribe" }),
    };

    /// <summary>Scan the request's prose + artifact name + artifact prose for
    /// AWS service mentions. Returns the catalog entries (in catalog order)
    /// that match, deduplicated by AWS service name.</summary>
    private static IReadOnlyList<AwsServiceEntry> DetectAwsServices(RunRequest request)
    {
        var haystack = string.Join(" \n ", new[]
        {
            request.Prose,
            request.SourceArtifact?.Name,
            request.SourceArtifact?.Prose,
            request.Title
        }.Where(s => !string.IsNullOrWhiteSpace(s)));

        if (haystack.Length == 0) return Array.Empty<AwsServiceEntry>();

        var hits = new List<AwsServiceEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var svc in KnownAwsServices)
        {
            foreach (var kw in svc.Keywords)
            {
                // Keywords prefixed with \b are already proper regex; others
                // are wrapped with word boundaries to avoid mid-word matches
                // (e.g. "SNS" must not match "trans").
                var pattern = kw.StartsWith("\\b", StringComparison.Ordinal)
                    ? kw
                    : "\\b" + System.Text.RegularExpressions.Regex.Escape(kw) + "\\b";
                if (System.Text.RegularExpressions.Regex.IsMatch(
                        haystack, pattern,
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                {
                    if (seen.Add(svc.AwsName))
                    {
                        hits.Add(svc);
                    }
                    break;
                }
            }
        }
        return hits;
    }

    /// <summary>Stub-mode "common AWS web architecture" bootstrap. When the
    /// user uploads an AWS architecture image but doesn't paste any prose,
    /// real OCR isn't wired yet (Phase 1.1) — so we hand back a representative
    /// service set that covers the most common AWS reference architectures.
    /// This is what makes "upload AWS.jpg" produce a meaningful demo today.</summary>
    private static IReadOnlyList<AwsServiceEntry> DefaultAwsArchitectureSet()
    {
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Amazon CloudFront", "Amazon S3", "Amazon Cognito",
            "Amazon API Gateway", "AWS AppSync", "AWS Lambda",
            "Amazon DynamoDB", "AWS Fargate", "Amazon ECR",
            "Amazon OpenSearch", "AWS CodePipeline", "AWS CodeBuild",
            "Amazon CloudWatch", "AWS IAM"
        };
        return KnownAwsServices.Where(s => keep.Contains(s.AwsName)).ToList();
    }

    /// <summary>Convert detected AWS services to mapping rows (one row per
    /// AWS service, 1:1 or 1:many on the Azure side).</summary>
    private static IReadOnlyList<MappingRow> BuildAwsServiceMapping(
        IReadOnlyList<AwsServiceEntry> detected,
        SourceCloud intermediate)
    {
        var midLabel = intermediate == SourceCloud.Gcp
            ? "GCP equivalent reviewed"
            : "Reviewed";
        return detected
            .Select(s => new MappingRow
            {
                Layer = s.Layer,
                Source = s.AwsName,
                Intermediate = midLabel,
                Azure = s.AzureService,
                Notes = s.Notes
            })
            .ToList();
    }

    // ---------- GCP service catalog ----------
    // Mirror of KnownAwsServices for Google Cloud workloads. Keeps the same
    // shape/conventions so we can light up service-level Mermaid diagrams +
    // mapping tables for GCP samples (Terraform / k8s / prose). Without this
    // catalog GCP runs would fall back to the generic five-row layer rollup.

    private sealed record GcpServiceEntry(
        string GcpName,
        string AzureService,
        MappingLayer Layer,
        string Notes,
        string[] Keywords);

    /// <summary>Curated GCP → Azure service catalog. Order = tie-break order
    /// (more specific keywords first). Keywords matched case-insensitively
    /// with word boundaries against prose + artifact name + artifact prose.</summary>
    private static readonly IReadOnlyList<GcpServiceEntry> KnownGcpServices = new[]
    {
        // Edge / networking
        new GcpServiceEntry("Cloud CDN",                "Azure Front Door · CDN",                            MappingLayer.Networking,    "Edge caching with WAF in a single SKU.",                    new[] { "Cloud CDN" }),
        new GcpServiceEntry("Cloud DNS",                "Azure DNS",                                         MappingLayer.Networking,    "Authoritative DNS with alias records.",                     new[] { "Cloud DNS", "google_dns" }),
        new GcpServiceEntry("Cloud Load Balancing",     "Azure Front Door · Application Gateway",            MappingLayer.Networking,    "Global L7 (Front Door) or regional L7 (App Gateway).",      new[] { "GCLB", "Cloud Load Balanc", "google_compute_global_forwarding_rule", "google_compute_url_map" }),
        new GcpServiceEntry("VPC",                      "VNet · NSGs",                                       MappingLayer.Networking,    "Subnets + firewall rules → VNet + NSGs.",                   new[] { "google_compute_network", "\\bVPC\\b" }),
        new GcpServiceEntry("Cloud Armor",              "Azure Web Application Firewall",                    MappingLayer.Networking,    "WAF + DDoS bundled with Front Door / App Gateway.",         new[] { "Cloud Armor" }),
        new GcpServiceEntry("Cloud NAT",                "Azure NAT Gateway",                                 MappingLayer.Networking,    "Outbound SNAT for private subnets.",                        new[] { "Cloud NAT", "google_compute_router_nat" }),

        // API / messaging / integration
        new GcpServiceEntry("Apigee",                   "Azure API Management",                              MappingLayer.Integration,   "Full lifecycle API management with developer portal.",      new[] { "Apigee" }),
        new GcpServiceEntry("Cloud Endpoints",          "Azure API Management Consumption",                  MappingLayer.Integration,   "Lightweight OpenAPI/gRPC façade.",                          new[] { "Cloud Endpoints" }),
        new GcpServiceEntry("Pub/Sub",                  "Azure Event Hubs · Service Bus",                    MappingLayer.Integration,   "High-throughput pub/sub → Event Hubs; FIFO → Service Bus.", new[] { "Pub/Sub", "PubSub", "google_pubsub" }),
        new GcpServiceEntry("Eventarc",                 "Azure Event Grid",                                  MappingLayer.Integration,   "CloudEvents routing across the platform.",                  new[] { "Eventarc" }),
        new GcpServiceEntry("Cloud Tasks",              "Azure Storage Queues · Service Bus",                MappingLayer.Integration,   "Task queues for HTTP-target workers.",                      new[] { "Cloud Tasks" }),
        new GcpServiceEntry("Cloud Scheduler",          "Azure Logic Apps · Functions Timer Trigger",        MappingLayer.Integration,   "Cron-style invocations.",                                   new[] { "Cloud Scheduler" }),
        new GcpServiceEntry("Workflows",                "Azure Logic Apps · Durable Functions",              MappingLayer.Integration,   "Declarative orchestration → Logic Apps; code → Durable.",   new[] { "google_workflows", "GCP Workflows" }),

        // Compute
        new GcpServiceEntry("Cloud Functions",          "Azure Functions",                                   MappingLayer.Compute,       "Flex Consumption matches CF Gen 2 economics.",              new[] { "Cloud Functions", "google_cloudfunctions" }),
        new GcpServiceEntry("Cloud Run",                "Azure Container Apps",                              MappingLayer.Compute,       "Serverless containers, scale-to-zero, Dapr + KEDA.",        new[] { "Cloud Run", "google_cloud_run" }),
        new GcpServiceEntry("Compute Engine",           "Azure Virtual Machines",                            MappingLayer.Compute,       "Reserved Instances + Hybrid Benefit stack here.",           new[] { "Compute Engine", "\\bGCE\\b", "google_compute_instance" }),
        new GcpServiceEntry("GKE",                      "Azure Kubernetes Service",                          MappingLayer.Compute,       "AKS Automatic ≈ GKE Autopilot.",                            new[] { "\\bGKE\\b", "Google Kubernetes Engine", "google_container_cluster" }),
        new GcpServiceEntry("App Engine",               "Azure App Service",                                 MappingLayer.Compute,       "PaaS with deploy slots, autoscale, custom domains.",        new[] { "App Engine", "google_app_engine" }),
        new GcpServiceEntry("Cloud Build",              "GitHub Actions · Azure DevOps Pipelines",           MappingLayer.Compute,       "Build-as-a-service with Microsoft-hosted runners.",         new[] { "Cloud Build", "google_cloudbuild" }),
        new GcpServiceEntry("Artifact Registry",        "Azure Container Registry",                          MappingLayer.Compute,       "OCI + npm + Maven feeds in one registry.",                  new[] { "Artifact Registry", "google_artifact_registry" }),
        new GcpServiceEntry("Dataflow",                 "Azure Stream Analytics · Event Hubs",               MappingLayer.Compute,       "Streaming pipelines (Apache Beam) → Stream Analytics.",     new[] { "Dataflow", "google_dataflow" }),
        new GcpServiceEntry("Dataproc",                 "Microsoft Fabric · HDInsight",                      MappingLayer.Compute,       "Managed Spark / Hadoop → Fabric Spark.",                    new[] { "Dataproc", "google_dataproc" }),

        // Data / analytics
        new GcpServiceEntry("Cloud Storage",            "Azure Blob Storage",                                MappingLayer.Data,          "Buckets → containers, objects → blobs.",                    new[] { "\\bGCS\\b", "Cloud Storage", "google_storage_bucket" }),
        new GcpServiceEntry("Cloud SQL",                "Azure DB for PostgreSQL · Azure SQL",               MappingLayer.Data,          "Flexible Server for Postgres/MySQL; Azure SQL for SQL.",    new[] { "Cloud SQL", "google_sql" }),
        new GcpServiceEntry("Spanner",                  "Azure Cosmos DB for PostgreSQL",                    MappingLayer.Data,          "Globally distributed relational; pick CMP for HA.",         new[] { "Spanner", "google_spanner" }),
        new GcpServiceEntry("Firestore",                "Azure Cosmos DB (NoSQL API)",                       MappingLayer.Data,          "Document store with multi-region replication.",             new[] { "Firestore", "google_firestore" }),
        new GcpServiceEntry("Bigtable",                 "Azure Cosmos DB (Cassandra API)",                   MappingLayer.Data,          "Wide-column store with predictable latency.",               new[] { "Bigtable", "google_bigtable" }),
        new GcpServiceEntry("BigQuery",                 "Microsoft Fabric Warehouse · Synapse Serverless",   MappingLayer.Data,          "Serverless MPP analytics; same pay-per-scan economics.",    new[] { "BigQuery", "google_bigquery" }),
        new GcpServiceEntry("Memorystore",              "Azure Managed Redis",                               MappingLayer.Data,          "Drop-in Redis with Enterprise tier features.",              new[] { "Memorystore", "google_redis" }),
        new GcpServiceEntry("Filestore",                "Azure Files (Premium)",                             MappingLayer.Data,          "Managed NFS/SMB shares.",                                   new[] { "Filestore", "google_filestore" }),

        // Identity / secrets
        new GcpServiceEntry("Cloud IAM",                "Microsoft Entra ID · Azure RBAC",                   MappingLayer.Identity,      "Workforce identity + scoped role assignments.",             new[] { "Cloud IAM", "google_project_iam", "google_service_account" }),
        new GcpServiceEntry("Workload Identity Federation", "Federated Managed Identities · Entra Workload ID", MappingLayer.Identity,  "Keyless OIDC trust from GitHub/AWS/etc.",                    new[] { "Workload Identity Federation", "\\bWIF\\b" }),
        new GcpServiceEntry("Cloud KMS",                "Azure Key Vault (HSM)",                             MappingLayer.Identity,      "Customer-managed keys with HSM-backed tier.",               new[] { "Cloud KMS", "google_kms" }),
        new GcpServiceEntry("Secret Manager",           "Azure Key Vault",                                   MappingLayer.Identity,      "Reference via @Microsoft.KeyVault references.",             new[] { "Secret Manager", "google_secret_manager" }),
        new GcpServiceEntry("Identity Platform",        "Microsoft Entra External ID",                       MappingLayer.Identity,      "Cognito/Auth0-class CIAM for consumer apps.",               new[] { "Identity Platform", "Firebase Auth" }),

        // Observability
        new GcpServiceEntry("Cloud Logging",            "Azure Log Analytics",                               MappingLayer.Observability, "Single workspace for logs across resources.",               new[] { "Cloud Logging", "Stackdriver Logging" }),
        new GcpServiceEntry("Cloud Monitoring",         "Azure Monitor · Application Insights",              MappingLayer.Observability, "Metrics, traces, alerts; OpenTelemetry-native.",            new[] { "Cloud Monitoring", "Stackdriver Monitoring" }),
        new GcpServiceEntry("Cloud Trace",              "Application Insights distributed tracing",          MappingLayer.Observability, "OTel ingestion + dependency map.",                          new[] { "Cloud Trace" }),
        new GcpServiceEntry("Error Reporting",          "Application Insights Failures",                     MappingLayer.Observability, "Exception aggregation + alerting.",                         new[] { "Error Reporting" }),

        // AI / ML
        new GcpServiceEntry("Vertex AI",                "Azure Machine Learning · Foundry",                  MappingLayer.Compute,       "Notebook → training → endpoint lifecycle in Foundry.",      new[] { "Vertex AI" }),
        new GcpServiceEntry("Document AI",              "Azure AI Document Intelligence",                    MappingLayer.Compute,       "Prebuilt + custom document extraction.",                    new[] { "Document AI" }),
        new GcpServiceEntry("Vision AI",                "Azure AI Vision",                                   MappingLayer.Compute,       "Image tagging, OCR, face / landmark detection.",            new[] { "Vision AI" }),
        new GcpServiceEntry("Speech-to-Text",           "Azure AI Speech (Speech-to-Text)",                  MappingLayer.Compute,       "Real-time and batch with custom vocab.",                    new[] { "Speech-to-Text" }),
        new GcpServiceEntry("Text-to-Speech",           "Azure AI Speech (Text-to-Speech)",                  MappingLayer.Compute,       "Neural voices with style + role controls.",                 new[] { "Text-to-Speech" }),
        new GcpServiceEntry("Natural Language API",     "Azure AI Language",                                 MappingLayer.Compute,       "NER, sentiment, key-phrase extraction.",                    new[] { "Natural Language API" }),
    };

    /// <summary>Scan the request's prose + artifact name + artifact prose for
    /// GCP service mentions. Mirror of <see cref="DetectAwsServices"/>.</summary>
    private static IReadOnlyList<GcpServiceEntry> DetectGcpServices(RunRequest request)
    {
        var haystack = string.Join(" \n ", new[]
        {
            request.Prose,
            request.SourceArtifact?.Name,
            request.SourceArtifact?.Prose,
            request.Title
        }.Where(s => !string.IsNullOrWhiteSpace(s)));

        if (haystack.Length == 0) return Array.Empty<GcpServiceEntry>();

        var hits = new List<GcpServiceEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var svc in KnownGcpServices)
        {
            foreach (var kw in svc.Keywords)
            {
                var pattern = kw.StartsWith("\\b", StringComparison.Ordinal)
                    ? kw
                    : "\\b" + System.Text.RegularExpressions.Regex.Escape(kw) + "\\b";
                if (System.Text.RegularExpressions.Regex.IsMatch(
                        haystack, pattern,
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                {
                    if (seen.Add(svc.GcpName))
                    {
                        hits.Add(svc);
                    }
                    break;
                }
            }
        }
        return hits;
    }

    /// <summary>Default "common GCP web architecture" set used when an image
    /// is uploaded without prose (Phase 1.1 OCR fills this in for real).</summary>
    private static IReadOnlyList<GcpServiceEntry> DefaultGcpArchitectureSet()
    {
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Cloud CDN", "Cloud Storage", "Identity Platform",
            "Cloud Endpoints", "Cloud Functions", "Cloud Run",
            "Firestore", "GKE", "Artifact Registry",
            "BigQuery", "Pub/Sub", "Cloud Build",
            "Cloud Monitoring", "Cloud IAM"
        };
        return KnownGcpServices.Where(s => keep.Contains(s.GcpName)).ToList();
    }

    /// <summary>Convert detected GCP services to mapping rows.</summary>
    private static IReadOnlyList<MappingRow> BuildGcpServiceMapping(
        IReadOnlyList<GcpServiceEntry> detected,
        SourceCloud intermediate)
    {
        var midLabel = intermediate == SourceCloud.Aws
            ? "AWS equivalent reviewed"
            : "Reviewed";
        return detected
            .Select(s => new MappingRow
            {
                Layer = s.Layer,
                Source = s.GcpName,
                Intermediate = midLabel,
                Azure = s.AzureService,
                Notes = s.Notes
            })
            .ToList();
    }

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

    /// <summary>
    /// Generate a Mermaid architecture diagram for the given mapping. Exposed
    /// publicly so the API startup can backfill seeded runs that ship without
    /// a pre-baked diagram (kept private for years; promoted to public in
    /// Phase E once we needed seed-data parity with live POSTed runs).
    /// </summary>
    public static string BuildMermaid(
        SourceCloud source,
        SourceCloud intermediate,
        IReadOnlyList<MappingRow> mapping)
    {
        var src = source.ToString().ToUpperInvariant();

        // When the mapping is service-level (more than the 5 default layer
        // rows, or any row whose source column looks like a specific service
        // rather than the layered "EC2 / ECS / Lambda" rollup), emit an
        // architecture-style diagram that mirrors the source: per-service
        // Azure nodes grouped into one subgraph per layer, with a user node
        // entering at the networking layer and arrows flowing down the
        // canonical stack (networking → integration → compute → data, with
        // identity + observability rendered as side swimlanes).
        var isServiceLevel = mapping.Count > 5
            || mapping.Any(r => !r.Source.Contains('·') && !r.Source.Contains('/'));

        return isServiceLevel
            ? BuildArchitectureMermaid(src, mapping)
            : BuildLayerOverviewMermaid(src, mapping);
    }

    /// <summary>The original layer-rollup diagram. Used when no specific
    /// services were detected (so the mapping is the generic 5-row layer
    /// table). Direct source → Azure flow, no intermediate node.</summary>
    private static string BuildLayerOverviewMermaid(
        string src,
        IReadOnlyList<MappingRow> mapping)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("flowchart LR");
        sb.AppendLine($"    SRC[\"{src} source\"]");
        sb.AppendLine("    subgraph AZ[\"Azure target\"]");
        sb.AppendLine("        direction TB");
        for (var i = 0; i < mapping.Count; i++)
        {
            var row = mapping[i];
            var label = row.Azure.Replace("\"", "'");
            sb.AppendLine($"        A{i}[\"{row.Layer.ToString().ToUpperInvariant()}<br/>{label}\"]");
        }
        sb.AppendLine("    end");
        sb.AppendLine("    SRC --> AZ");
        return sb.ToString();
    }

    /// <summary>Architecture-style diagram. Groups Azure services into
    /// per-layer subgraphs (mirroring the swimlanes you'd see in an AWS
    /// reference architecture), shows the source AWS service as a sub-label
    /// on each Azure node, and threads a User → Frontend → API → Compute →
    /// Data flow through them. Identity + Observability are rendered as side
    /// swimlanes (cross-cutting concerns), matching the AWS sample where IAM
    /// and CloudWatch sit beside the main flow.</summary>
    private static string BuildArchitectureMermaid(
        string src,
        IReadOnlyList<MappingRow> mapping)
    {
        // Layer display order — mirrors the L→R reading order of an AWS
        // reference architecture (edge first, data last).
        var layerOrder = new[]
        {
            MappingLayer.Networking,
            MappingLayer.Integration,
            MappingLayer.Identity,
            MappingLayer.Compute,
            MappingLayer.Data,
            MappingLayer.Observability,
        };
        var layerTitles = new Dictionary<MappingLayer, string>
        {
            [MappingLayer.Networking]    = "Edge & networking",
            [MappingLayer.Integration]   = "API & messaging",
            [MappingLayer.Identity]      = "Identity & secrets",
            [MappingLayer.Compute]       = "Compute",
            [MappingLayer.Data]          = "Data & analytics",
            [MappingLayer.Observability] = "Observability",
        };

        // Bucket mapping rows by layer, preserving original order within
        // each layer (so the catalog order from KnownAwsServices controls
        // which AWS service appears first in each swimlane).
        var byLayer = new Dictionary<MappingLayer, List<(int Index, MappingRow Row)>>();
        for (var i = 0; i < mapping.Count; i++)
        {
            if (!byLayer.TryGetValue(mapping[i].Layer, out var list))
            {
                list = new List<(int, MappingRow)>();
                byLayer[mapping[i].Layer] = list;
            }
            list.Add((i, mapping[i]));
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("flowchart LR");
        sb.AppendLine($"    User((\"User<br/>(browser / API client)\"))");
        sb.AppendLine($"    SRC[\"{src} source<br/>architecture\"]");
        sb.AppendLine("    SRC -. \"translated by Cloud Translator\" .-> AZTarget");
        sb.AppendLine();
        sb.AppendLine("    subgraph AZTarget [\"Azure target architecture\"]");
        sb.AppendLine("        direction LR");

        foreach (var layer in layerOrder)
        {
            if (!byLayer.TryGetValue(layer, out var rows)) continue;
            var title = layerTitles[layer];
            sb.AppendLine($"        subgraph L_{layer} [\"{title}\"]");
            sb.AppendLine("            direction TB");
            foreach (var (i, row) in rows)
            {
                var azure = EscapeMermaid(row.Azure);
                var aws = EscapeMermaid(row.Source);
                // Each Azure tile shows the Azure service prominently with
                // the AWS service it replaces underneath in smaller text.
                sb.AppendLine($"            A{i}[\"<b>{azure}</b><br/><i>was: {aws}</i>\"]");
            }
            sb.AppendLine("        end");
        }
        sb.AppendLine("    end");
        sb.AppendLine();

        // Flow edges: user → first node in each "primary path" layer, then
        // chain primary path layers together. Identity + Observability are
        // attached as dashed side links from the compute layer to indicate
        // cross-cutting concerns rather than serial dependencies.
        var primaryPath = new[]
        {
            MappingLayer.Networking,
            MappingLayer.Integration,
            MappingLayer.Compute,
            MappingLayer.Data,
        };
        string? prevHead = null;
        var userWired = false;
        foreach (var layer in primaryPath)
        {
            if (!byLayer.TryGetValue(layer, out var rows) || rows.Count == 0) continue;
            var head = $"A{rows[0].Index}";
            if (!userWired)
            {
                sb.AppendLine($"    User --> {head}");
                userWired = true;
            }
            if (prevHead is not null)
            {
                sb.AppendLine($"    {prevHead} --> {head}");
            }
            // Fan out within the layer to indicate sibling services.
            for (var k = 1; k < rows.Count; k++)
            {
                sb.AppendLine($"    {head} --- A{rows[k].Index}");
            }
            prevHead = head;
        }
        // If we never wired the user (no primary-path layers detected), at
        // least connect it to the first node in the mapping.
        if (!userWired && mapping.Count > 0)
        {
            sb.AppendLine($"    User --> A0");
        }

        // Cross-cutting: identity + observability attach to the compute head
        // with dashed lines so the diagram reads "compute relies on these"
        // rather than "compute calls these".
        if (byLayer.TryGetValue(MappingLayer.Compute, out var computeRows) && computeRows.Count > 0)
        {
            var computeHead = $"A{computeRows[0].Index}";
            if (byLayer.TryGetValue(MappingLayer.Identity, out var idRows))
            {
                foreach (var (i, _) in idRows)
                {
                    sb.AppendLine($"    {computeHead} -. \"authN/Z\" .-> A{i}");
                }
            }
            if (byLayer.TryGetValue(MappingLayer.Observability, out var obsRows))
            {
                foreach (var (i, _) in obsRows)
                {
                    sb.AppendLine($"    {computeHead} -. \"telemetry\" .-> A{i}");
                }
            }
        }

        // Visual styling — class definitions for Azure-blue tiles so the
        // rendered diagram looks closer to a real architecture canvas than
        // raw Mermaid defaults.
        sb.AppendLine();
        sb.AppendLine("    classDef azure fill:#0078d4,stroke:#003b5c,stroke-width:1px,color:#ffffff;");
        sb.AppendLine("    classDef edge  fill:#106ebe,stroke:#003b5c,stroke-width:1px,color:#ffffff;");
        sb.AppendLine("    classDef data  fill:#005a9e,stroke:#003b5c,stroke-width:1px,color:#ffffff;");
        for (var i = 0; i < mapping.Count; i++)
        {
            var cls = mapping[i].Layer switch
            {
                MappingLayer.Networking => "edge",
                MappingLayer.Data => "data",
                _ => "azure"
            };
            sb.AppendLine($"    class A{i} {cls};");
        }
        return sb.ToString();
    }

    /// <summary>Escape characters that have special meaning in Mermaid node
    /// labels. We keep it minimal — Mermaid is lenient inside `[ "..." ]`.</summary>
    private static string EscapeMermaid(string s)
        => s.Replace("\"", "'").Replace("\n", " ");

    // ---- Sales pitch (Azure-positive talking points, customized by source) ----
    //
    // Phase 1.0 returns a hand-curated narrative. Phase 1.1's Azure Specialist
    // agent will replace this with KB-grounded points sourced from AI Search.

    private static AzureSalesPitch BuildSalesPitch(SourceCloud source) => source switch
    {
        SourceCloud.Aws => new AzureSalesPitch
        {
            Headline = "Move AWS workloads to Azure to unify identity, ops, and AI on the platform your enterprise already runs on.",
            Summary =
                "Azure has documented 1:1 equivalents for the vast majority of AWS services and adds Azure Hybrid Benefit, " +
                "Entra ID single sign-on across your Microsoft 365 estate, and the broadest compliance footprint in the industry — " +
                "so the migration pays for itself before workloads even cut over.",
            KeyPoints = new[]
            {
                new SalesPoint
                {
                    Category = SalesCategory.Value,
                    Title = "Azure Hybrid Benefit on Windows Server + SQL Server",
                    Detail = "Reuse existing Software Assurance licences on Azure VMs and Azure SQL — the biggest single lever to undercut comparable EC2 + RDS pricing.",
                    Metric = "Up to 85% off"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Ecosystem,
                    Title = "Entra ID is the identity your users already have",
                    Detail = "Skip the federation tax. Microsoft 365, Teams, GitHub Enterprise, Defender, Intune — all sign in with the same tenant that runs your Azure subscriptions.",
                    Metric = "1 identity plane"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Ai,
                    Title = "Foundry hosts OpenAI, Mistral, Meta, DeepSeek in one catalog",
                    Detail = "Versus Bedrock's fragmented per-provider plumbing, Foundry gives you one project, one RBAC surface, one billing line for the entire model catalog plus your own fine-tunes.",
                    Metric = "100+ models"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Security,
                    Title = "More compliance certifications than any other cloud",
                    Detail = "FedRAMP High, HIPAA, PCI-DSS, ISO 27001, SOC 1/2/3, IRS 1075, CJIS, EU GDPR, GxP, and 80+ more — across global, regional, and sovereign clouds.",
                    Metric = "90+ certifications"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Hybrid,
                    Title = "Azure Arc governs your remaining AWS + on-prem estate",
                    Detail = "Apply Azure Policy, Defender for Cloud, and Update Manager to EC2 VMs and EKS clusters during the migration window — no dual control plane to build yourself.",
                    Metric = "Single pane"
                }
            },
            Differentiators = new[]
            {
                "Azure Migrate — free, agentless AWS discovery + TCO assessment with right-sized Azure recommendations.",
                "Reserved Instances + Savings Plans + Hybrid Benefit stack: discounts compound where AWS only lets you pick one.",
                "Azure App Service has native .NET, Java, Node, Python, PHP, Ruby support — no Elastic Beanstalk-style indirection.",
                "Azure Front Door rolls CDN, global L7 LB, and managed WAF into one resource (vs. CloudFront + ALB + WAF stacked separately)."
            }
        },

        SourceCloud.Gcp => new AzureSalesPitch
        {
            Headline = "Move GCP workloads to Azure for enterprise-grade governance, the largest regional footprint, and a unified data + AI platform.",
            Summary =
                "Azure pairs GCP's developer ergonomics with deeper enterprise muscle: 60+ regions globally (vs. GCP's ~40), Entra ID as " +
                "the de facto identity standard for Fortune 500s, and Microsoft Fabric — the only platform that unifies lake, warehouse, " +
                "real-time analytics, and BI in one SKU.",
            KeyPoints = new[]
            {
                new SalesPoint
                {
                    Category = SalesCategory.Performance,
                    Title = "60+ Azure regions and the most sovereign-cloud options",
                    Detail = "Sovereign offerings in US Gov, China (21Vianet), Germany, plus dedicated regions in the Middle East and Africa that GCP doesn't reach. Critical for regulated workloads.",
                    Metric = "60+ regions"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Ai,
                    Title = "Foundry: OpenAI + Mistral + Meta + DeepSeek in one project",
                    Detail = "Vertex AI is Google-models-first. Foundry's catalog spans frontier OpenAI models plus the open-weight ecosystem under one RBAC + billing surface.",
                    Metric = "100+ models"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Value,
                    Title = "Microsoft Fabric beats stitching BigQuery + Looker + Dataflow",
                    Detail = "Fabric is one SaaS bundle: OneLake storage, Spark + T-SQL + KQL engines, Data Factory, Power BI, real-time intelligence. One SKU, one governance plane.",
                    Metric = "1 platform"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Ecosystem,
                    Title = "Entra ID is the enterprise identity standard",
                    Detail = "Your customers and partners are far more likely to federate to Entra than to a Google Workspace IdP. Lower friction for B2B + B2C at scale.",
                    Metric = "Enterprise default"
                },
                new SalesPoint
                {
                    Category = SalesCategory.Hybrid,
                    Title = "Azure Arc extends governance to GKE and on-prem",
                    Detail = "Manage your remaining GKE clusters, on-prem Kubernetes, and even AWS VMs with Azure Policy + Defender — parity with Anthos at materially lower licensing cost.",
                    Metric = "Open hybrid"
                }
            },
            Differentiators = new[]
            {
                "Azure Migrate offers GCP discovery + TCO assessment so the business case is signed-off before workloads move.",
                "Reserved capacity discounts up to 72% on VMs, plus per-second billing on most PaaS services.",
                "Azure DevOps + GitHub Enterprise are the same identity tenant — no Workspace ↔ source-control gymnastics.",
                "Azure Container Apps gives Cloud Run-style serverless containers with built-in Dapr + KEDA, not Knative bolted on."
            }
        },

        _ => throw new ArgumentOutOfRangeException(nameof(source), source, "Unsupported source cloud.")
    };

    // ---- Confidence scoring -------------------------------------------------
    //
    // Deterministic linear combination of a handful of evidence signals.
    // Phase 1.1 Validation agent will swap this for an LLM-graded score that
    // cites specific KB documents in the rationale.

    private static MigrationConfidence BuildConfidence(
        SourceCloud source,
        SourceArtifact artifact,
        string? prose,
        string region,
        IReadOnlyList<MappingRow> mapping)
    {
        var factors = new List<ConfidenceFactor>();

        // 1) Source-cloud base confidence. AWS has the most mature parity story
        //    in Microsoft Learn (the entire /aws-professional/ section).
        var baseScore = source == SourceCloud.Aws ? 86 : 82;
        factors.Add(new ConfidenceFactor
        {
            Label = $"{source.ToString().ToUpperInvariant()} → Azure baseline",
            Weight = baseScore,
            Impact = ConfidenceFactorImpact.Positive,
            Notes = source == SourceCloud.Aws
                ? "Architecture Center publishes a comprehensive aws-professional service map with per-layer guidance."
                : "Architecture Center publishes a gcp-professional service map; coverage is broad but slightly thinner than AWS."
        });

        // 2) Source-artifact richness. Real IaC = higher signal than prose alone.
        var artifactBonus = artifact.Kind switch
        {
            SourceArtifactKind.Terraform => 5,
            SourceArtifactKind.Kubernetes => 4,
            SourceArtifactKind.Diagram => 2,
            _ => 1
        };
        factors.Add(new ConfidenceFactor
        {
            Label = $"Source artifact: {artifact.Kind.ToString().ToLowerInvariant()}",
            Weight = artifactBonus,
            Impact = ConfidenceFactorImpact.Positive,
            Notes = artifact.Kind == SourceArtifactKind.Terraform
                ? "Terraform input lets the mapping agent reason over resource arguments, not just service names."
                : artifact.Kind == SourceArtifactKind.Kubernetes
                    ? "Kubernetes YAML carries explicit resource limits and probes the IaC agent can translate verbatim."
                    : artifact.Kind == SourceArtifactKind.Diagram
                        ? "Diagram input requires OCR; the mapping agent infers structure from the visual layout."
                        : "Prose input is the least structured signal but still captures intent."
        });

        // 3) Prose disambiguation alongside any artifact is always a win.
        if (!string.IsNullOrWhiteSpace(prose))
        {
            factors.Add(new ConfidenceFactor
            {
                Label = "Prose context provided",
                Weight = 2,
                Impact = ConfidenceFactorImpact.Positive,
                Notes = "Lets the orchestrator resolve ambiguities (multi-AZ? burst load? RPO target?) the artifact alone can't."
            });
        }

        // 4) Primary regions have full SKU + zonal availability for the
        //    services this stub recommends.
        var primaryRegions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "swedencentral", "westeurope", "northeurope",
            "eastus", "eastus2", "westus2", "westus3", "centralus",
            "canadacentral",
            "uksouth", "francecentral", "germanywestcentral",
            "australiaeast", "japaneast", "koreacentral", "southeastasia"
        };
        if (primaryRegions.Contains(region))
        {
            factors.Add(new ConfidenceFactor
            {
                Label = $"Primary region: {region}",
                Weight = 3,
                Impact = ConfidenceFactorImpact.Positive,
                Notes = "Availability Zones + every recommended SKU present (App Service P-series, Cosmos DB, Front Door Premium)."
            });
        }
        else
        {
            factors.Add(new ConfidenceFactor
            {
                Label = $"Non-primary region: {region}",
                Weight = 4,
                Impact = ConfidenceFactorImpact.Risk,
                Notes = "Some SKUs (Premium Front Door, App Service Environment v3, certain GPU VMs) may be unavailable. Verify in the Azure pricing calculator before commit."
            });
        }

        // 5) Mapping completeness — having all five layers means the translation
        //    has end-to-end coverage.
        if (mapping.Count >= 5)
        {
            factors.Add(new ConfidenceFactor
            {
                Label = "Full 5-layer mapping",
                Weight = 4,
                Impact = ConfidenceFactorImpact.Positive,
                Notes = "Compute, data, networking, identity, and observability all addressed."
            });
        }
        else
        {
            factors.Add(new ConfidenceFactor
            {
                Label = $"Partial mapping ({mapping.Count}/5 layers)",
                Weight = 5,
                Impact = ConfidenceFactorImpact.Risk,
                Notes = "Missing layers will need a manual pass — confidence reduced until the IaC agent fills them in."
            });
        }

        // 6) Phase 1.0 transparency: orchestrator is deterministic, not
        //    LLM-grounded yet. Reduce the score so the user knows.
        factors.Add(new ConfidenceFactor
        {
            Label = "Phase 1.0 stub orchestrator",
            Weight = 4,
            Impact = ConfidenceFactorImpact.Risk,
            Notes = "Score is computed from rules, not from an LLM-graded evidence review. Phase 1.1 Validation agent replaces this."
        });

        // Sum into a 0..100 score, clamped to a sensible band.
        var rawScore = factors.Sum(f => f.Impact switch
        {
            ConfidenceFactorImpact.Positive => f.Weight,
            ConfidenceFactorImpact.Risk => -f.Weight,
            _ => 0
        });
        var score = Math.Clamp(rawScore, 55, 96);

        var band = score switch
        {
            >= 85 => ConfidenceBand.VeryHigh,
            >= 72 => ConfidenceBand.High,
            >= 60 => ConfidenceBand.Medium,
            _ => ConfidenceBand.Low
        };

        var rationale = band switch
        {
            ConfidenceBand.VeryHigh =>
                $"Very high confidence ({score}/100). Azure has documented direct equivalents for every {source.ToString().ToUpperInvariant()} component in the mapping, and the run carries enough source-artifact detail to materialise the IaC immediately. Recommend proceeding to pilot.",
            ConfidenceBand.High =>
                $"High confidence ({score}/100). Most {source.ToString().ToUpperInvariant()} services have 1:1 Azure equivalents; a small number of decisions (SKU tier, zone redundancy) should be confirmed before commit.",
            ConfidenceBand.Medium =>
                $"Medium confidence ({score}/100). The translation is sound at the layer level but some services need workload-specific decisions (data-replication topology, network egress, identity federation pattern).",
            _ =>
                $"Lower confidence ({score}/100). Treat this as a directional draft — open issues in the mapping or unusual region selection mean a human architect should review before quoting."
        };

        return new MigrationConfidence
        {
            Score = score,
            Band = band,
            Rationale = rationale,
            Factors = factors
        };
    }

    // ---- Learn resources (customized per source cloud + layer) --------------
    //
    // Mix of (a) cross-cutting fundamentals (CAF, WAF, Azure Migrate, the
    // source-cloud-professional service map and learning path) plus (b)
    // per-layer Azure product docs picked off the mapping's Azure column.

    private sealed record AzureProductDoc(
        string MatchToken,
        string Title,
        string Url,
        string Description,
        MappingLayer Layer);

    // Match tokens are intentionally short canonical names so substring search
    // against the mapping's Azure column hits cells like "Front Door · Azure
    // DNS · VNet" as well as more verbose ones like "App Service Plan P1v3 × 4".
    private static readonly AzureProductDoc[] AzureProductCatalog =
    {
        // Compute
        new("App Service",      "Azure App Service",        "https://learn.microsoft.com/azure/app-service/",   "Managed PaaS for web apps, APIs, and Linux/Windows containers.",                        MappingLayer.Compute),
        new("Container Apps",   "Azure Container Apps",     "https://learn.microsoft.com/azure/container-apps/","Serverless containers on a Kubernetes-class platform with Dapr + KEDA built in.",       MappingLayer.Compute),
        new("Functions",        "Azure Functions",          "https://learn.microsoft.com/azure/azure-functions/", "Event-driven serverless compute with Flex Consumption + Premium plans.",              MappingLayer.Compute),
        new("AKS",              "Azure Kubernetes Service", "https://learn.microsoft.com/azure/aks/",           "Managed Kubernetes with Azure CNI Overlay, Workload Identity, and AKS Automatic.",      MappingLayer.Compute),
        new("VMs",              "Azure Virtual Machines",   "https://learn.microsoft.com/azure/virtual-machines/","Linux + Windows IaaS with Azure Hybrid Benefit and Spot pricing.",                    MappingLayer.Compute),
        // Data
        new("Cosmos DB",                "Azure Cosmos DB",                 "https://learn.microsoft.com/azure/cosmos-db/",   "Globally distributed multi-model database (NoSQL, MongoDB, Cassandra, Gremlin, vector).", MappingLayer.Data),
        new("PostgreSQL",               "Azure Database for PostgreSQL",   "https://learn.microsoft.com/azure/postgresql/",  "Managed PostgreSQL Flexible Server with HA, zone redundancy, and read replicas.",        MappingLayer.Data),
        new("Blob Storage",             "Azure Blob Storage",              "https://learn.microsoft.com/azure/storage/blobs/","Massively scalable object storage with lifecycle management and immutable blobs.",      MappingLayer.Data),
        new("Storage Account",          "Azure Storage Account",           "https://learn.microsoft.com/azure/storage/common/storage-account-overview", "Unified namespace for blob, file, queue, and table storage.",                    MappingLayer.Data),
        // Networking
        new("Front Door",       "Azure Front Door",                "https://learn.microsoft.com/azure/frontdoor/",         "Global L7 load balancer, CDN, and WAF in one resource.",                   MappingLayer.Networking),
        new("Azure DNS",        "Azure DNS",                       "https://learn.microsoft.com/azure/dns/",               "Managed DNS hosting for public and private zones.",                        MappingLayer.Networking),
        new("VNet",             "Azure Virtual Network",           "https://learn.microsoft.com/azure/virtual-network/",   "Private network with subnets, NSGs, peering, and Private Endpoints.",      MappingLayer.Networking),
        // Identity
        new("Entra ID",            "Microsoft Entra ID",                          "https://learn.microsoft.com/entra/identity/", "Enterprise identity, Conditional Access, MFA, and B2B/B2C federation.",            MappingLayer.Identity),
        new("Managed Identit",     "Managed Identities for Azure Resources",      "https://learn.microsoft.com/entra/identity/managed-identities-azure-resources/overview", "Secretless service-to-service auth — the default pattern for Azure RBAC.", MappingLayer.Identity),
        // Observability
        new("Log Analytics",          "Azure Monitor + Log Analytics",  "https://learn.microsoft.com/azure/azure-monitor/logs/",                    "KQL-queryable log + metric platform powering every Azure service.",  MappingLayer.Observability),
        new("Application Insights",   "Application Insights",           "https://learn.microsoft.com/azure/azure-monitor/app/app-insights-overview", "Distributed tracing, dependency maps, and live metrics for web apps.", MappingLayer.Observability),
    };

    private static IReadOnlyList<LearnResource> BuildLearnResources(
        SourceCloud source,
        IReadOnlyList<MappingRow> mapping)
    {
        var list = new List<LearnResource>();
        var sourceTag = source == SourceCloud.Aws ? "aws-to-azure" : "gcp-to-azure";

        // 1) Source-cloud-specific "professional" landing pages — these are the
        //    canonical Architecture Center entry points for AWS/GCP architects.
        if (source == SourceCloud.Aws)
        {
            list.Add(new LearnResource
            {
                Title = "AWS to Azure services comparison",
                Url = "https://learn.microsoft.com/azure/architecture/aws-professional/services",
                Kind = LearnResourceKind.Reference,
                Description = "Side-by-side table mapping every major AWS service to its Azure equivalent. The single most useful reference for an AWS architect.",
                Tags = new[] { sourceTag, "service-map", "reference" }
            });
            list.Add(new LearnResource
            {
                Title = "Azure for AWS professionals — Architecture Center",
                Url = "https://learn.microsoft.com/azure/architecture/aws-professional/",
                Kind = LearnResourceKind.ArchitectureCenter,
                Description = "Concept guide for AWS architects: accounts → subscriptions, IAM → Entra, regions + AZs, networking model.",
                Tags = new[] { sourceTag, "concepts" }
            });
            list.Add(new LearnResource
            {
                Title = "Migrate AWS workloads to Azure — learning path",
                Url = "https://learn.microsoft.com/training/paths/migrate-aws-workloads-to-azure/",
                Kind = LearnResourceKind.LearningPath,
                Description = "Self-paced training: discovery, assessment, replatforming patterns, and cutover.",
                Tags = new[] { sourceTag, "training" }
            });
        }
        else
        {
            list.Add(new LearnResource
            {
                Title = "GCP to Azure services comparison",
                Url = "https://learn.microsoft.com/azure/architecture/gcp-professional/services",
                Kind = LearnResourceKind.Reference,
                Description = "Side-by-side mapping of GCP services to Azure equivalents.",
                Tags = new[] { sourceTag, "service-map", "reference" }
            });
            list.Add(new LearnResource
            {
                Title = "Azure for Google Cloud professionals",
                Url = "https://learn.microsoft.com/azure/architecture/gcp-professional/",
                Kind = LearnResourceKind.ArchitectureCenter,
                Description = "Concept guide for GCP architects: projects → subscriptions, IAM → Entra, VPC → VNet, billing model.",
                Tags = new[] { sourceTag, "concepts" }
            });
        }

        // 2) Cross-cutting fundamentals — relevant to every migration.
        list.Add(new LearnResource
        {
            Title = "Azure Well-Architected Framework",
            Url = "https://learn.microsoft.com/azure/well-architected/",
            Kind = LearnResourceKind.ArchitectureCenter,
            Description = "Reliability, Security, Cost Optimization, Operational Excellence, Performance Efficiency — the five pillars used in this run's WAF review.",
            Tags = new[] { "waf", "best-practices" }
        });
        list.Add(new LearnResource
        {
            Title = "Cloud Adoption Framework for Azure",
            Url = "https://learn.microsoft.com/azure/cloud-adoption-framework/",
            Kind = LearnResourceKind.ArchitectureCenter,
            Description = "End-to-end playbook: strategy, plan, ready (landing zones), adopt (migrate + innovate), govern, manage, secure.",
            Tags = new[] { "caf", "governance" }
        });
        list.Add(new LearnResource
        {
            Title = "Azure Migrate — discovery and assessment",
            Url = "https://learn.microsoft.com/azure/migrate/migrate-services-overview",
            Kind = LearnResourceKind.Tool,
            Description = $"Free, agentless tool to inventory {source.ToString().ToUpperInvariant()} VMs + databases and produce right-sized Azure TCO estimates.",
            Tags = new[] { sourceTag, "migration", "assessment", "tool" }
        });

        // 3) Per-layer Azure product docs. Walk the mapping, scan the Azure
        //    column for any product whose match token appears as a substring, dedupe.
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in mapping)
        {
            var azureCell = row.Azure ?? string.Empty;
            foreach (var doc in AzureProductCatalog.Where(d => d.Layer == row.Layer))
            {
                if (!azureCell.Contains(doc.MatchToken, StringComparison.OrdinalIgnoreCase)) continue;
                if (!seen.Add(doc.Url)) continue;
                list.Add(new LearnResource
                {
                    Title = $"{doc.Title} — official docs",
                    Url = doc.Url,
                    Kind = LearnResourceKind.Doc,
                    Description = doc.Description,
                    Tags = new[] { row.Layer.ToString().ToLowerInvariant(), sourceTag }
                });
            }
        }

        return list;
    }

    // ===== Agent topology (Phase 1.0 stub) ===================================
    // The agents don't actually run yet — that lands in Phase 1.1. But we
    // synthesize a believable swimlane + message log so the run page can
    // already render the multi-agent UI and stakeholders can see the system
    // shape. Timestamps stay coherent: each activity falls inside the run
    // window and message ordering matches the dataflow.

    private static AgentTopology BuildAgentTopology(
        DateTimeOffset start,
        SourceCloud source,
        SourceCloud intermediate,
        SourceArtifact artifact,
        IReadOnlyList<MappingRow> mapping)
    {
        var src = source.ToString().ToUpperInvariant();
        var mid = intermediate.ToString().ToUpperInvariant();
        var artifactKind = artifact.Kind.ToString().ToLowerInvariant();

        // Per-agent activity windows (offsets in ms from run start).
        var activitySpec = new (string Agent, string Role, int StartMs, int DurMs, string Step, string Output, string[] Inputs, string[] Outputs, int InTok, int OutTok, decimal Usd)[]
        {
            ("Orchestrator",            "Plans the run and routes work between specialists.",          0,  6500, "Routing complete — 11 agents engaged.",                                       $"Coordinated {src} → {mid} → Azure run end-to-end.",          new[] { "request" },                            new[] { "plan", "broadcast" },             420,  280, 0.012m),
            ("Intake",                  "Normalizes prose, IaC, and diagram inputs.",                  100, 600, $"Parsed {artifactKind} artifact + prose.",                                   $"Extracted 1 artifact ({artifact.Name}) into a canonical scope.", new[] { "request" },                        new[] { "intake.scope" },                  680,  140, 0.004m),
            ("SourceCloudSpecialist",   $"{src} domain expert — identifies services in scope.",        750, 800, $"Catalogued {src} services across 5 layers.",                                $"Listed {mapping.Count * 2} {src} primitives in the source design.", new[] { "intake.scope" },              new[] { "source.services" },               520,  310, 0.009m),
            ("AzureSpecialist",         "Azure architect — proposes target services per layer.",        750, 900, "Proposed Azure equivalents grounded in AI Search KB.",                       $"Matched every source layer to a recommended Azure resource set.", new[] { "intake.scope", "source.services" }, new[] { "azure.candidates" },         610,  390, 0.011m),
            ("Mapping",                 "Produces the source → intermediate → Azure mapping table.",    1700, 600, $"Built {mapping.Count}-row mapping table.",                                  $"{mapping.Count} mapping rows synthesised; intermediate lens = {mid}.", new[] { "source.services", "azure.candidates" }, new[] { "mapping.rows" },     340,  260, 0.008m),
            ("Architecture",            "Synthesises the target Mermaid + Excalidraw diagram.",         2350, 700, "Rendered Mermaid graph from mapping rows.",                                  "Mermaid + summary emitted with subgraphs per layer.",          new[] { "mapping.rows" },                       new[] { "diagram.mermaid", "diagram.summary" }, 280, 410, 0.009m),
            ("VisioMcpAgent",           "Binds the Mermaid graph to the official Azure icon pack and emits a Visio MCP spec.", 3100, 500, "Resolved Azure-service tokens against the local v22 icon manifest.", "Visio MCP spec emitted with iconified nodes + edges + pack pointer.", new[] { "diagram.mermaid", "mapping.rows" }, new[] { "visio.spec" }, 240, 320, 0.007m),
            ("Iac",                     "Emits Bicep + Terraform skeletons.",                           3650, 900, "Generated Bicep + Terraform landing-zone skeletons.",                        "main.bicep + main.tf written; Storage + LAW + AppInsights.", new[] { "mapping.rows", "diagram.summary" },       new[] { "iac.bicep", "iac.terraform" },    310,  720, 0.014m),
            ("Cost",                    "Estimates per-resource and per-agent run cost.",               4250, 500, "Priced workload against region SKUs + Foundry token usage.",                 "TotalUsd stub: pending real Foundry usage callbacks.",        new[] { "iac.bicep" },                          new[] { "cost.summary" },                  220,  180, 0.005m),
            ("Security",                "Applies WAF security pillar + identity hardening review.",     4800, 450, "Audited identity + network surface against WAF security pillar.",            "Recommends Managed Identities + Private Endpoints + Entra ID.", new[] { "mapping.rows", "iac.bicep" },        new[] { "waf.security", "critique" },      290,  220, 0.007m),
            ("Validation",              "Scores migration confidence and gates the result.",            5300, 700, "Aggregated factors → confidence band assigned.",                             "Confidence score + factor breakdown attached to the run.",    new[] { "mapping.rows", "iac.bicep", "waf.security" }, new[] { "confidence" },             260,  190, 0.006m)
        };

        var activities = activitySpec.Select(s => new AgentActivity
        {
            Agent = s.Agent,
            Role = s.Role,
            Status = AgentActivityStatus.Completed,
            CurrentStep = s.Step,
            StartedAt = start.AddMilliseconds(s.StartMs),
            CompletedAt = start.AddMilliseconds(s.StartMs + s.DurMs),
            DurationMs = s.DurMs,
            InputTokens = s.InTok,
            OutputTokens = s.OutTok,
            CostUsd = s.Usd,
            Output = s.Output,
            Inputs = s.Inputs,
            Outputs = s.Outputs
        }).ToList();

        // Agent-to-agent message log. Each entry is timestamped between the
        // activities' start/end so the conversation visibly tracks the swimlane.
        var msgSpec = new (int OffsetMs, string From, string To, AgentMessageKind Kind, string Topic, string Summary, string? RefId)[]
        {
            (   0, "Orchestrator",           "Intake",                AgentMessageKind.Handoff,  "Parse source artifact",       $"Parse the {artifactKind} input + any prose into a canonical scope object.", "request"),
            ( 720, "Intake",                 "Orchestrator",          AgentMessageKind.Response, "Scope normalized",            $"Artifact {artifact.Name} extracted; {src} workload scope ready for routing.", "intake.scope"),
            ( 760, "Orchestrator",           "SourceCloudSpecialist", AgentMessageKind.Request,  "Identify source services",    $"List all {src} primitives in scope, grouped by layer.", "intake.scope"),
            ( 770, "Orchestrator",           "AzureSpecialist",       AgentMessageKind.Broadcast,"Stand by for mapping",        "Listen for source services, then propose Azure equivalents grounded in the KB.", null),
            (1550, "SourceCloudSpecialist",  "AzureSpecialist",       AgentMessageKind.Handoff,  $"{src} services listed",     $"Found {mapping.Count * 2}+ {src} services across 5 layers — your turn to propose Azure mappings.", "source.services"),
            (1690, "AzureSpecialist",        "Mapping",               AgentMessageKind.Handoff,  "Azure candidates ready",      "Layer-by-layer Azure proposals attached — please reconcile into the mapping table.", "azure.candidates"),
            (2300, "Mapping",                "Orchestrator",          AgentMessageKind.Response, "Mapping table built",         $"{mapping.Count} rows emitted with source / {mid} / Azure columns.", "mapping.rows"),
            (2360, "Orchestrator",           "Architecture",          AgentMessageKind.Request,  "Draw the target",             "Render a Mermaid + Excalidraw diagram from the mapping rows.", "mapping.rows"),
            (3060, "Architecture",           "VisioMcpAgent",         AgentMessageKind.Handoff,  "Mermaid ready",               "Mermaid graph + node labels handed off — bind to the official Azure icon pack and emit a Visio MCP spec.", "diagram.mermaid"),
            (3580, "VisioMcpAgent",          "Orchestrator",          AgentMessageKind.Response, "Visio MCP spec ready",        "Iconified nodes + edges + pack pointer assembled; ready for the Visio MCP server extension.", "visio.spec"),
            (3610, "Architecture",           "Iac",                   AgentMessageKind.Handoff,  "Topology ready",              "Layers + node ids handed off — emit Bicep + Terraform from this shape.", "diagram.summary"),
            (4050, "Iac",                    "Cost",                  AgentMessageKind.Question, "Region pricing?",             "Need per-SKU pricing for App Service P1v3 + Cosmos serverless to seed cost cards.", "iac.bicep"),
            (4230, "Cost",                   "Iac",                   AgentMessageKind.Answer,   "Pricing returned",            "App Service P1v3 ≈ $146/mo, Cosmos serverless ≈ $0.28/M RU in target region.", "cost.summary"),
            (4550, "Iac",                    "Orchestrator",          AgentMessageKind.Response, "IaC emitted",                 "Bicep + Terraform skeletons attached to the run.", "iac.bicep"),
            (4830, "Security",               "Validation",            AgentMessageKind.Critique, "Tighten identity surface",    "Recommend Managed Identities + Private Endpoints + Conditional Access before sign-off.", "waf.security"),
            (5900, "Validation",             "Orchestrator",          AgentMessageKind.Response, "Confidence scored",           "Confidence factors aggregated; band + score attached to the run.", "confidence"),
            (6450, "Orchestrator",           "*",                     AgentMessageKind.Broadcast,"Run complete",                $"All 11 agents reported in. {src} → {mid} → Azure translation ready for review.", null)
        };

        var messages = msgSpec.Select((m, i) => new AgentMessage
        {
            Sequence = i + 1,
            At = start.AddMilliseconds(m.OffsetMs),
            From = m.From,
            To = m.To,
            Kind = m.Kind,
            Topic = m.Topic,
            Summary = m.Summary,
            RefId = m.RefId
        }).ToList();

        var totalMs = activities.Max(a => (a.StartedAt!.Value.AddMilliseconds(a.DurationMs!.Value) - start).TotalMilliseconds);
        return new AgentTopology
        {
            StartedAt = start,
            CompletedAt = start.AddMilliseconds(totalMs),
            TotalDurationMs = (int)totalMs,
            Activities = activities,
            Messages = messages
        };
    }

    // ===== Proposed agents (roadmap) =========================================
    // Curated list of specialist agents we'd add next. Order matters: higher
    // Priority surfaces first. Source-cloud-specific entries are appended on
    // top of the shared core so the AWS run gets RDS-aware data movement and
    // the GCP run gets BigQuery-aware analytics modernization.

    private static IReadOnlyList<ProposedAgent> BuildProposedAgents(SourceCloud source)
    {
        var src = source.ToString().ToUpperInvariant();
        var list = new List<ProposedAgent>
        {
            new()
            {
                Name = "FinOpsOptimizer",
                Role = "Models Reservations, Savings Plans, and Azure Hybrid Benefit to find the lowest 3-year TCO.",
                Why = "Turns the cost summary into a signed-off business case. Closes deals faster by quantifying the savings stack instead of quoting list price.",
                Priority = 5,
                Inputs = new[] { "mapping.rows", "iac.bicep", "cost.summary" },
                Outputs = new[] { "finops.recommendations", "finops.tco" },
                DependsOn = new[] { "Cost", "Iac" }
            },
            new()
            {
                Name = "IdentityMapper",
                Role = $"Maps {src} IAM roles / service accounts to Entra ID groups + Managed Identities + WIF.",
                Why = "Identity is the #1 stuck point in cross-cloud cutovers. A dedicated agent removes weeks from the migration timeline.",
                Priority = 5,
                Inputs = new[] { "source.services", "intake.scope" },
                Outputs = new[] { "identity.mapping", "identity.bicep" },
                DependsOn = new[] { "SourceCloudSpecialist", "AzureSpecialist" }
            },
            new()
            {
                Name = "DataMovementPlanner",
                Role = $"Designs the {src} → Azure data cutover (Azure DMS, Data Factory, AzCopy) with downtime windows.",
                Why = "Data gravity is the single biggest migration risk. Sequencing replication + cutover up-front prevents weekend war-rooms.",
                Priority = 5,
                Inputs = new[] { "mapping.rows", "intake.scope" },
                Outputs = new[] { "data.cutover.plan", "data.runbook" },
                DependsOn = new[] { "Mapping", "AzureSpecialist" }
            },
            new()
            {
                Name = "ComplianceMapper",
                Role = "Translates source compliance posture (PCI / HIPAA / FedRAMP / SOC2) into Azure Policy initiatives + Defender benchmarks.",
                Why = "Regulated customers can't move without a policy proof. Auto-generating initiatives is a procurement accelerator.",
                Priority = 4,
                Inputs = new[] { "intake.scope", "azure.candidates" },
                Outputs = new[] { "compliance.posture", "azurepolicy.initiative" },
                DependsOn = new[] { "Intake", "AzureSpecialist" }
            },
            new()
            {
                Name = "NetworkBoundaryArchitect",
                Role = $"Translates {src} VPC / peering / transit gateway topology to Azure VNet + vWAN + Private DNS.",
                Why = "Networking decisions are sticky and expensive to revisit. Front-loading hub-spoke + Private Endpoint design saves rearchitecture later.",
                Priority = 4,
                Inputs = new[] { "source.services", "mapping.rows" },
                Outputs = new[] { "network.topology", "network.bicep" },
                DependsOn = new[] { "SourceCloudSpecialist", "AzureSpecialist" }
            },
            new()
            {
                Name = "ResilienceAndDRPlanner",
                Role = "Picks paired regions, sets RPO/RTO targets, enforces zone redundancy + multi-region failover.",
                Why = "Surfaces reliability gaps before go-live and aligns the run with the WAF reliability pillar.",
                Priority = 4,
                Inputs = new[] { "mapping.rows", "azure.candidates" },
                Outputs = new[] { "dr.plan", "reliability.gaps" },
                DependsOn = new[] { "AzureSpecialist", "Validation" }
            },
            new()
            {
                Name = "AiRefactorAgent",
                Role = "Detects AWS Bedrock / GCP Vertex AI SDK calls and rewrites them to Foundry-compatible SDKs.",
                Why = "AI workloads are the highest-value moves to Azure. An AI-aware code rewriter materially shortens the modernization PR.",
                Priority = 4,
                Inputs = new[] { "intake.scope", "source.services" },
                Outputs = new[] { "ai.codepatches", "ai.modelchoice" },
                DependsOn = new[] { "Intake", "SourceCloudSpecialist" }
            },
            new()
            {
                Name = "ObservabilityBridge",
                Role = $"Auto-migrates {src} dashboards (CloudWatch / Cloud Monitoring) to Azure Monitor + Managed Prometheus + Grafana.",
                Why = "Day-2 ops is the silent killer of cutovers. Bringing dashboards over preserves the on-call team's muscle memory.",
                Priority = 3,
                Inputs = new[] { "iac.bicep", "mapping.rows" },
                Outputs = new[] { "observability.dashboards", "observability.alerts" },
                DependsOn = new[] { "Iac", "Mapping" }
            },
            new()
            {
                Name = "MigrationWavePlanner",
                Role = "Splits the workload graph into dependency-aware waves with target dates.",
                Why = "Programmes with 20+ workloads stall without an explicit wave plan. Auto-sequencing is a programme-management force multiplier.",
                Priority = 3,
                Inputs = new[] { "mapping.rows", "data.cutover.plan" },
                Outputs = new[] { "waves.plan", "waves.gantt" },
                DependsOn = new[] { "DataMovementPlanner", "Mapping" }
            },
            new()
            {
                Name = "CustomerVoiceAgent",
                Role = "Drafts stakeholder talking points, exec summary, and procurement-ready BVA from the run.",
                Why = "Closes the loop between the technical run and the sales narrative — turns every translation into a ready-to-share artifact.",
                Priority = 3,
                Inputs = new[] { "confidence", "finops.tco", "azure.salespitch" },
                Outputs = new[] { "exec.summary", "bva.deck" },
                DependsOn = new[] { "FinOpsOptimizer", "Validation" }
            }
        };

        return list;
    }

    /// <summary>
    /// Deterministic SHA-256 over the inputs that uniquely identify a
    /// translation request. The API uses this to short-circuit obvious
    /// duplicate submissions; the frontend can also compute it locally to
    /// warn the user before POSTing.
    /// </summary>
    public static string ComputeInputHash(RunRequest request)
    {
        var parts = new[]
        {
            request.SourceCloud.ToString().ToLowerInvariant(),
            (request.TargetRegion ?? "").Trim().ToLowerInvariant(),
            (request.Prose ?? "").Trim(),
            request.SourceArtifact?.Kind.ToString().ToLowerInvariant() ?? "",
            (request.SourceArtifact?.Name ?? "").Trim().ToLowerInvariant(),
            (request.SourceArtifact?.Prose ?? "").Trim(),
            (request.BusinessUseCase ?? "").Trim(),
            (request.BusinessGoal ?? "").Trim()
        };
        var joined = string.Join("\u001f", parts); // unit separator
        var bytes = System.Text.Encoding.UTF8.GetBytes(joined);
        var hash = System.Security.Cryptography.SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // ===== VisioMcpAgent =====================================================
    // The 11th specialist in the topology. Takes the Mermaid diagram + the
    // mapping rows and emits a Visio-MCP-ready spec — i.e. a self-contained
    // JSON blob the Visio MCP server VS Code extension can consume to render
    // a fully-styled .vsdx using the official Microsoft Azure icon pack.
    //
    // Why a static dictionary instead of reading assets/azure-icons/manifest.json
    // at runtime? Two reasons: (a) the API container shouldn't have to ship the
    // manifest file separately, and (b) keeping the mapping next to the code
    // that emits it makes the contract reviewable in a single PR. We mirror the
    // structure of manifest.json exactly so the two never drift — and the
    // tests cover the round-trip.

    /// <summary>Source URL the icon pack is fetched from.</summary>
    private const string IconPackSource = "https://learn.microsoft.com/en-us/azure/architecture/icons/";
    /// <summary>Icon pack version this build references.</summary>
    private const string IconPackVersion = "V22";
    /// <summary>Direct ZIP download for the pinned version.</summary>
    private const string IconPackDownloadUrl = "https://arch-center.azureedge.net/icons/Azure_Public_Service_Icons_V22.zip";
    /// <summary>Repo-relative root under which <c>IconRelativePath</c> entries resolve.</summary>
    private const string IconPackLocalRoot = "assets/azure-icons/svg/Azure_Public_Service_Icons/Icons";
    /// <summary>Marketplace URL of the consuming Visio MCP server extension.</summary>
    private const string VisioMcpMarketplaceUrl = "https://marketplace.visualstudio.com/items?itemName=DeveshPrasad.visio-mcp-server";

    /// <summary>Curated Azure-service-token → (displayName, category, icon file)
    /// map. Mirrors <c>assets/azure-icons/manifest.json</c>. Keep the two in
    /// sync when adding services. Case-insensitive lookup is performed by
    /// <see cref="ResolveIcon"/>.</summary>
    private static readonly IReadOnlyDictionary<string, (string DisplayName, string Category, string File)> IconManifest =
        new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["App Service"]              = ("Azure App Service",            "web",         "web/10035-icon-service-App-Services.svg"),
            ["App Services"]             = ("Azure App Service",            "web",         "web/10035-icon-service-App-Services.svg"),
            ["Azure App Service"]        = ("Azure App Service",            "web",         "web/10035-icon-service-App-Services.svg"),
            ["Static Web Apps"]          = ("Azure Static Web Apps",        "web",         "web/01007-icon-service-Static-Apps.svg"),
            ["Container Apps"]           = ("Azure Container Apps",         "containers",  "other/02989-icon-service-Container-Apps-Environments.svg"),
            ["Functions"]                = ("Azure Functions",              "compute",     "compute/10029-icon-service-Function-Apps.svg"),
            ["Azure Functions"]          = ("Azure Functions",              "compute",     "compute/10029-icon-service-Function-Apps.svg"),
            ["Function Apps"]            = ("Azure Functions",              "compute",     "compute/10029-icon-service-Function-Apps.svg"),
            ["Durable Functions"]        = ("Azure Durable Functions",      "compute",     "compute/10029-icon-service-Function-Apps.svg"),
            ["VMs"]                      = ("Azure Virtual Machines",       "compute",     "compute/10021-icon-service-Virtual-Machine.svg"),
            ["Virtual Machines"]         = ("Azure Virtual Machines",       "compute",     "compute/10021-icon-service-Virtual-Machine.svg"),
            ["Azure Virtual Machines"]   = ("Azure Virtual Machines",       "compute",     "compute/10021-icon-service-Virtual-Machine.svg"),
            ["AKS"]                      = ("Azure Kubernetes Service",     "containers",  "compute/10023-icon-service-Kubernetes-Services.svg"),
            ["Azure Kubernetes Service"] = ("Azure Kubernetes Service",     "containers",  "compute/10023-icon-service-Kubernetes-Services.svg"),
            ["Container Registry"]       = ("Azure Container Registry",     "containers",  "containers/10105-icon-service-Container-Registries.svg"),
            ["Azure Container Registry"] = ("Azure Container Registry",     "containers",  "containers/10105-icon-service-Container-Registries.svg"),
            ["Azure DB for PostgreSQL"]  = ("Azure Database for PostgreSQL","databases",   "databases/10131-icon-service-Azure-Database-PostgreSQL-Server.svg"),
            ["Azure SQL"]                = ("Azure SQL Database",           "databases",   "databases/10130-icon-service-SQL-Database.svg"),
            ["Azure SQL HA"]             = ("Azure SQL Database HA",        "databases",   "databases/10130-icon-service-SQL-Database.svg"),
            ["Azure Cosmos DB for PostgreSQL"] = ("Azure Cosmos DB for PostgreSQL","databases","databases/10121-icon-service-Azure-Cosmos-DB.svg"),
            ["Cosmos DB"]                = ("Azure Cosmos DB",              "databases",   "databases/10121-icon-service-Azure-Cosmos-DB.svg"),
            ["Apache Gremlin API"]       = ("Azure Cosmos DB Gremlin API",  "databases",   "databases/10121-icon-service-Azure-Cosmos-DB.svg"),
            ["Blob Storage"]             = ("Azure Blob Storage",           "storage",     "storage/10086-icon-service-Storage-Accounts.svg"),
            ["Storage Queues"]           = ("Azure Storage Queues",         "storage",     "storage/10086-icon-service-Storage-Accounts.svg"),
            ["Storage Account"]          = ("Azure Storage Account",        "storage",     "storage/10086-icon-service-Storage-Accounts.svg"),
            ["Front Door"]               = ("Azure Front Door",             "networking",  "networking/10073-icon-service-Front-Door-and-CDN-Profiles.svg"),
            ["CDN"]                      = ("Azure CDN",                    "networking",  "networking/10073-icon-service-Front-Door-and-CDN-Profiles.svg"),
            ["Azure DNS"]                = ("Azure DNS",                    "networking",  "networking/10064-icon-service-DNS-Zones.svg"),
            ["VNet"]                     = ("Azure Virtual Network",        "networking",  "networking/10061-icon-service-Virtual-Networks.svg"),
            ["NSGs"]                     = ("Network Security Groups",      "networking",  "networking/10067-icon-service-Network-Security-Groups.svg"),
            ["Load Balancer"]            = ("Azure Load Balancer",          "networking",  "networking/10062-icon-service-Load-Balancers.svg"),
            ["Azure Web Application Firewall"] = ("Azure Web Application Firewall", "networking", "networking/10362-icon-service-Web-Application-Firewall-Policies(WAF).svg"),
            ["Azure DDoS Protection"]    = ("Azure DDoS Protection",        "networking",  "networking/10072-icon-service-DDoS-Protection-Plans.svg"),
            ["Application Gateway"]      = ("Azure Application Gateway",    "networking",  "networking/10076-icon-service-Application-Gateways.svg"),
            ["API Management"]           = ("Azure API Management",         "integration", "integration/10042-icon-service-API-Management-Services.svg"),
            ["Azure API Management"]     = ("Azure API Management",         "integration", "integration/10042-icon-service-API-Management-Services.svg"),
            ["SignalR"]                  = ("Azure SignalR Service",        "web",         "web/10052-icon-service-SignalR.svg"),
            ["Service Bus"]              = ("Azure Service Bus",            "integration", "integration/10836-icon-service-Azure-Service-Bus.svg"),
            ["Event Grid"]               = ("Azure Event Grid",             "integration", "integration/10215-icon-service-Event-Grid-Domains.svg"),
            ["Event Hubs"]               = ("Azure Event Hubs",             "analytics",   "analytics/00039-icon-service-Event-Hubs.svg"),
            ["Notification Hubs"]        = ("Azure Notification Hubs",      "web",         "web/10053-icon-service-Notification-Hub-Namespaces.svg"),
            ["Logic Apps"]               = ("Azure Logic Apps",             "integration", "integration/02631-icon-service-Logic-Apps.svg"),
            ["Entra ID"]                 = ("Microsoft Entra ID",           "identity",    "identity/10340-icon-service-Entra-Identity-Roles-and-Administrators.svg"),
            ["Microsoft Entra ID"]       = ("Microsoft Entra ID",           "identity",    "identity/10340-icon-service-Entra-Identity-Roles-and-Administrators.svg"),
            ["Microsoft Entra External ID"] = ("Microsoft Entra External ID","identity",   "identity/03338-icon-service-External-Identities.svg"),
            ["Azure RBAC"]               = ("Azure role-based access control","identity",  "identity/10340-icon-service-Entra-Identity-Roles-and-Administrators.svg"),
            ["Managed Identities"]       = ("Azure Managed Identities",     "identity",    "identity/10227-icon-service-Managed-Identities.svg"),
            ["Log Analytics"]            = ("Log Analytics workspace",      "monitor",     "monitor/00009-icon-service-Log-Analytics-Workspaces.svg"),
            ["Application Insights"]     = ("Application Insights",         "monitor",     "monitor/00012-icon-service-Application-Insights.svg"),
            ["Application Insights distributed tracing"] = ("Application Insights distributed tracing","monitor","monitor/00012-icon-service-Application-Insights.svg"),
            ["Azure Activity Log"]       = ("Azure Activity Log",           "monitor",     "monitor/00007-icon-service-Activity-Log.svg"),
            ["Defender for Cloud"]       = ("Microsoft Defender for Cloud", "security",    "security/10241-icon-service-Microsoft-Defender-for-Cloud.svg"),
            ["Azure Policy"]             = ("Azure Policy",                 "management + governance", "management + governance/10316-icon-service-Policy.svg"),
            ["Key Vault"]                = ("Azure Key Vault",              "security",    "security/10245-icon-service-Key-Vaults.svg"),
            ["Azure Key Vault"]          = ("Azure Key Vault",              "security",    "security/10245-icon-service-Key-Vaults.svg"),
            ["Azure DevOps"]             = ("Azure DevOps",                 "devops",      "devops/10261-icon-service-Azure-DevOps.svg"),
            ["Azure DevOps Pipelines"]   = ("Azure DevOps Pipelines",       "devops",      "devops/10261-icon-service-Azure-DevOps.svg"),
            ["Azure DevOps Repos"]       = ("Azure DevOps Repos",           "devops",      "devops/10261-icon-service-Azure-DevOps.svg"),
            ["Synapse SQL"]              = ("Azure Synapse SQL",            "analytics",   "analytics/00606-icon-service-Azure-Synapse-Analytics.svg"),
            ["Synapse Serverless SQL"]   = ("Azure Synapse Serverless SQL", "analytics",   "analytics/00606-icon-service-Azure-Synapse-Analytics.svg"),
            ["Synapse pipelines"]        = ("Azure Synapse pipelines",      "analytics",   "analytics/00606-icon-service-Azure-Synapse-Analytics.svg"),
            ["Microsoft Fabric Warehouse"] = ("Microsoft Fabric Warehouse", "analytics",   "analytics/00606-icon-service-Azure-Synapse-Analytics.svg"),
            ["Fabric SQL endpoint"]      = ("Microsoft Fabric SQL endpoint","analytics",   "analytics/00606-icon-service-Azure-Synapse-Analytics.svg"),
            ["Azure Data Factory"]       = ("Azure Data Factory",           "analytics",   "analytics/00606-icon-service-Azure-Synapse-Analytics.svg"),
            ["Azure AI Search"]          = ("Azure AI Search",              "web",         "web/10044-icon-service-Cognitive-Search.svg"),
            ["Azure OpenAI"]             = ("Azure OpenAI",                 "ai + machine learning", "ai + machine learning/03438-icon-service-Azure-OpenAI.svg"),
            ["Microsoft Foundry"]        = ("Microsoft Foundry",            "ai + machine learning", "ai + machine learning/03438-icon-service-Azure-OpenAI.svg"),
            ["Azure Machine Learning"]   = ("Azure Machine Learning",       "ai + machine learning", "ai + machine learning/10166-icon-service-Machine-Learning.svg"),
            ["Azure AI Vision"]          = ("Azure AI Vision",              "ai + machine learning", "ai + machine learning/00792-icon-service-Computer-Vision.svg"),
            ["Azure AI Language"]        = ("Azure AI Language",            "ai + machine learning", "ai + machine learning/02876-icon-service-Language.svg"),
            ["Azure AI Document Intelligence"] = ("Azure AI Document Intelligence","ai + machine learning","ai + machine learning/00819-icon-service-Form-Recognizers.svg"),
            ["Azure AI Speech (Text-to-Speech)"] = ("Azure AI Speech",       "ai + machine learning", "ai + machine learning/00797-icon-service-Speech-Services.svg"),
            ["Azure AI Speech (Speech-to-Text)"] = ("Azure AI Speech",       "ai + machine learning", "ai + machine learning/00797-icon-service-Speech-Services.svg"),
            ["Managed Redis"]            = ("Azure Managed Redis",          "databases",   "new icons/03675-icon-service-Azure-Managed-Redis.svg"),
            ["Azure Managed Redis"]      = ("Azure Managed Redis",          "databases",   "new icons/03675-icon-service-Azure-Managed-Redis.svg")
        };

    /// <summary>Fallback tile used when a token isn't in the manifest. Lets the
    /// Visio MCP server still render *something* meaningful instead of a blank.</summary>
    private static readonly (string DisplayName, string Category, string File) IconFallback =
        ("Azure resource", "general", "general/10001-icon-service-All-Resources.svg");

    /// <summary>Looks the token up in the manifest, falling back to the
    /// generic "All Resources" tile. Returns the resolved triple plus a flag
    /// indicating whether the lookup was a real hit.</summary>
    private static (string DisplayName, string Category, string File, bool Resolved) ResolveIcon(string token)
    {
        if (IconManifest.TryGetValue(token, out var hit))
        {
            return (hit.DisplayName, hit.Category, hit.File, true);
        }
        return (IconFallback.DisplayName, IconFallback.Category, IconFallback.File, false);
    }

    /// <summary>Splits a mapping row's Azure column into discrete service
    /// tokens. The orchestrator currently joins services with " · " and
    /// occasionally " + ", so we split on both. Empty fragments are dropped.</summary>
    private static IReadOnlyList<string> TokenizeAzureServices(string azure)
    {
        if (string.IsNullOrWhiteSpace(azure)) return Array.Empty<string>();
        return azure
            .Split(new[] { " · ", "·", " + " }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList();
    }

    /// <summary>Build the Visio MCP spec attached to every run. One
    /// <see cref="VisioSpecNode"/> per Azure-service token in the mapping table
    /// (so a row like "App Service · Functions" yields two iconified nodes),
    /// edges between them within the same layer plus an edge from the layer's
    /// first node to the next layer's first node.</summary>
    internal static VisioSpec BuildVisioSpec(
        string runId,
        string title,
        DateTimeOffset generatedAt,
        string mermaid,
        IReadOnlyList<MappingRow> mapping)
    {
        var nodes = new List<VisioSpecNode>(mapping.Count * 2);
        var firstNodeIdPerRow = new string?[mapping.Count];

        for (var i = 0; i < mapping.Count; i++)
        {
            var row = mapping[i];
            var tokens = TokenizeAzureServices(row.Azure);
            if (tokens.Count == 0)
            {
                tokens = new[] { row.Azure?.Trim() ?? "Azure resource" };
            }

            for (var j = 0; j < tokens.Count; j++)
            {
                var token = tokens[j];
                var icon = ResolveIcon(token);
                var nodeId = j == 0 ? $"A{i}" : $"A{i}_{j}";
                firstNodeIdPerRow[i] ??= nodeId;
                nodes.Add(new VisioSpecNode
                {
                    Id = nodeId,
                    Layer = row.Layer.ToString().ToLowerInvariant(),
                    Label = token,
                    AzureService = token,
                    DisplayName = icon.DisplayName,
                    IconCategory = icon.Category,
                    IconRelativePath = icon.File,
                    IconResolved = icon.Resolved
                });
            }
        }

        var edges = new List<VisioSpecEdge>();
        // Within each row: chain the row's tokens left → right so multi-service
        // cells render as a horizontal cluster in Visio.
        for (var i = 0; i < mapping.Count; i++)
        {
            var rowNodes = nodes.Where(n => n.Id == $"A{i}" || n.Id.StartsWith($"A{i}_", StringComparison.Ordinal)).ToList();
            for (var j = 0; j < rowNodes.Count - 1; j++)
            {
                edges.Add(new VisioSpecEdge { From = rowNodes[j].Id, To = rowNodes[j + 1].Id, Label = null });
            }
        }
        // Between rows: connect each layer's primary node to the next layer's
        // primary node so the spec carries the same top-down flow as Mermaid.
        for (var i = 0; i < mapping.Count - 1; i++)
        {
            var from = firstNodeIdPerRow[i];
            var to = firstNodeIdPerRow[i + 1];
            if (from is not null && to is not null)
            {
                edges.Add(new VisioSpecEdge { From = from, To = to, Label = "downstream" });
            }
        }

        var iconPack = new VisioSpecIconPack
        {
            Source = IconPackSource,
            Version = IconPackVersion,
            DownloadUrl = IconPackDownloadUrl,
            LocalRoot = IconPackLocalRoot
        };

        const string instructions =
            "Install the Visio MCP server VS Code extension " +
            "(https://marketplace.visualstudio.com/items?itemName=DeveshPrasad.visio-mcp-server), " +
            "then pass this JSON to it. Each node's `iconRelativePath` resolves under " +
            "`iconPack.localRoot` (run `./assets/azure-icons/refresh.sh` first to materialize the SVGs locally). " +
            "The `mermaidSource` field is included so the extension can fall back to text-only rendering " +
            "if an icon is missing. Group nodes by `layer` to mirror the architecture's swimlanes.";

        return new VisioSpec
        {
            RunId = runId,
            Title = title,
            GeneratedAt = generatedAt.ToString("o"),
            MermaidSource = mermaid,
            IconPack = iconPack,
            Nodes = nodes,
            Edges = edges,
            Instructions = instructions,
            McpServerMarketplaceUrl = VisioMcpMarketplaceUrl
        };
    }
}

