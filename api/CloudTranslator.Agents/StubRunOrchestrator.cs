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
            Bicep = "// Bicep skeleton — populated by IaC agent in Phase 1.1\n",
            Terraform = "# Terraform skeleton — populated by IaC agent in Phase 1.1\n",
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
}
