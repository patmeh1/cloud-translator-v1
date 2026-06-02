namespace CloudTranslator.Domain;

/// <summary>The original artifact a user submitted alongside or instead of prose.</summary>
public sealed record SourceArtifact
{
    public required SourceArtifactKind Kind { get; init; }
    public required string Name { get; init; }
    public string? Prose { get; init; }
    public string? Excerpt { get; init; }
    public string? SourcePath { get; init; }
}

/// <summary>One row of the source/intermediate/azure service-mapping table.</summary>
public sealed record MappingRow
{
    public required MappingLayer Layer { get; init; }
    public required string Source { get; init; }
    public required string Intermediate { get; init; }
    public required string Azure { get; init; }
    public string? Notes { get; init; }
}

/// <summary>Well-Architected Framework findings, bucketed by pillar.</summary>
public sealed record WafFindings
{
    public IReadOnlyList<string> Reliability { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Security { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Cost { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Operations { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> PerformanceEfficiency { get; init; } = Array.Empty<string>();
}

/// <summary>One row in the per-run cost breakdown (per model deployment or per agent).</summary>
public sealed record CostBreakdownEntry
{
    public required string Label { get; init; }
    public required CostBreakdownKind Kind { get; init; }
    public int? InputTokens { get; init; }
    public int? OutputTokens { get; init; }
    public int? EmbeddingTokens { get; init; }
    public int? SearchQueries { get; init; }
    public required decimal Usd { get; init; }
}

/// <summary>Aggregate spend for a run, with per-model and per-agent breakdowns.</summary>
public sealed record CostSummary
{
    public int InputTokens { get; init; }
    public int OutputTokens { get; init; }
    public int EmbeddingTokens { get; init; }
    public int SearchQueries { get; init; }
    public decimal ModelCostUsd { get; init; }
    public decimal SearchCostUsd { get; init; }
    public decimal TotalUsd { get; init; }
    public IReadOnlyList<CostBreakdownEntry> ByModel { get; init; } = Array.Empty<CostBreakdownEntry>();
    public IReadOnlyList<CostBreakdownEntry> ByAgent { get; init; } = Array.Empty<CostBreakdownEntry>();
}

/// <summary>
/// One sales talking point inside an <see cref="AzureSalesPitch"/>. Used by the
/// frontend to render a card with optional metric chip (e.g. "Up to 85% off").
/// </summary>
public sealed record SalesPoint
{
    public required string Title { get; init; }
    public required string Detail { get; init; }
    /// <summary>Headline number / phrase shown as a badge, e.g. "85% off".</summary>
    public string? Metric { get; init; }
    public SalesCategory Category { get; init; } = SalesCategory.Value;
}

/// <summary>
/// Azure-positive sales narrative for a single run, customized by source cloud.
/// Surfaces the strongest arguments for the AWS→Azure or GCP→Azure move so
/// the run page doubles as a stakeholder-ready pitch.
/// </summary>
public sealed record AzureSalesPitch
{
    public required string Headline { get; init; }
    public required string Summary { get; init; }
    public IReadOnlyList<SalesPoint> KeyPoints { get; init; } = Array.Empty<SalesPoint>();
    /// <summary>Short "only on Azure" differentiator bullets.</summary>
    public IReadOnlyList<string> Differentiators { get; init; } = Array.Empty<string>();
}

/// <summary>One signal that contributed to the overall migration confidence score.</summary>
public sealed record ConfidenceFactor
{
    public required string Label { get; init; }
    /// <summary>Absolute weight (0..30) of this factor's contribution to the total score.</summary>
    public required int Weight { get; init; }
    public required ConfidenceFactorImpact Impact { get; init; }
    public string? Notes { get; init; }
}

/// <summary>
/// Quantified confidence (0..100) that this AWS/GCP-to-Azure translation is
/// production-ready. Deterministically derived in the stub orchestrator; the
/// Phase 1.1 Validation agent will replace this with an evidence-graded score.
/// </summary>
public sealed record MigrationConfidence
{
    /// <summary>0..100. Higher = more evidence we can land this on Azure cleanly.</summary>
    public required int Score { get; init; }
    public required ConfidenceBand Band { get; init; }
    public required string Rationale { get; init; }
    public IReadOnlyList<ConfidenceFactor> Factors { get; init; } = Array.Empty<ConfidenceFactor>();
}

/// <summary>
/// A single curated Microsoft Learn / Architecture Center / docs.microsoft.com
/// pointer. The orchestrator emits a list tailored to the source cloud and to
/// the layers (compute / data / networking / identity / observability) present
/// in the run's mapping.
/// </summary>
public sealed record LearnResource
{
    public required string Title { get; init; }
    public required string Url { get; init; }
    public required LearnResourceKind Kind { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
}

/// <summary>
/// One agent's contribution to a run — what role it played, when it ran, how
/// long it took, and a short summary of what it produced. Used by the frontend
/// to render a swimlane so users can see exactly which agent did what.
/// </summary>
public sealed record AgentActivity
{
    public required string Agent { get; init; }
    /// <summary>Plain-English role description, e.g. "Diagram synthesizer".</summary>
    public required string Role { get; init; }
    public required AgentActivityStatus Status { get; init; }
    /// <summary>What the agent is currently doing (or last did, if completed).</summary>
    public required string CurrentStep { get; init; }
    public DateTimeOffset? StartedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public int? DurationMs { get; init; }
    public int? InputTokens { get; init; }
    public int? OutputTokens { get; init; }
    public decimal? CostUsd { get; init; }
    /// <summary>Short one-line summary of the agent's final output.</summary>
    public string? Output { get; init; }
    /// <summary>Named inputs this agent consumed (e.g. "intake.artifact", "mapping.rows").</summary>
    public IReadOnlyList<string> Inputs { get; init; } = Array.Empty<string>();
    /// <summary>Named outputs this agent produced.</summary>
    public IReadOnlyList<string> Outputs { get; init; } = Array.Empty<string>();
}

/// <summary>
/// One message in the agent-to-agent conversation log. Lets the UI render a
/// chronological "the agents are talking to each other" feed.
/// </summary>
public sealed record AgentMessage
{
    /// <summary>Monotonic 1-based ordinal in the conversation.</summary>
    public required int Sequence { get; init; }
    public required DateTimeOffset At { get; init; }
    public required string From { get; init; }
    public required string To { get; init; }
    public required AgentMessageKind Kind { get; init; }
    public required string Topic { get; init; }
    public required string Summary { get; init; }
    /// <summary>Optional artifact id this message references (e.g. "mapping.rows", "iac.bicep").</summary>
    public string? RefId { get; init; }
}

/// <summary>
/// Per-run snapshot of how the multi-agent system actually ran: per-agent
/// activities + the message log between them.
/// </summary>
public sealed record AgentTopology
{
    public required DateTimeOffset StartedAt { get; init; }
    public required DateTimeOffset CompletedAt { get; init; }
    public required int TotalDurationMs { get; init; }
    public IReadOnlyList<AgentActivity> Activities { get; init; } = Array.Empty<AgentActivity>();
    public IReadOnlyList<AgentMessage> Messages { get; init; } = Array.Empty<AgentMessage>();
}

/// <summary>
/// A specialist agent we haven't built yet but think should join the topology.
/// Surfaced on the run page as a "what we could add next" roadmap so the sales
/// engine doubles as a product-direction surface.
/// </summary>
public sealed record ProposedAgent
{
    public required string Name { get; init; }
    /// <summary>Plain-English role description.</summary>
    public required string Role { get; init; }
    /// <summary>Why this agent is worth adding — the business value pitch.</summary>
    public required string Why { get; init; }
    public ProposedAgentStatus Status { get; init; } = ProposedAgentStatus.Proposed;
    /// <summary>1 (nice-to-have) .. 5 (must-have next).</summary>
    public int Priority { get; init; } = 3;
    public IReadOnlyList<string> Inputs { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Outputs { get; init; } = Array.Empty<string>();
    /// <summary>Existing agent names this proposal would build on top of.</summary>
    public IReadOnlyList<string> DependsOn { get; init; } = Array.Empty<string>();
}

// ===== Visio MCP spec =======================================================
// Emitted by the VisioMcpAgent. Designed to be handed to the Visio MCP server
// extension (https://marketplace.visualstudio.com/items?itemName=DeveshPrasad.visio-mcp-server)
// which uses it to render a fully-styled .vsdx with real Azure shapes from the
// official icon pack (assets/azure-icons/).

/// <summary>Single shape in a Visio MCP spec — a node from the Mermaid graph
/// resolved to a concrete Azure service + icon file.</summary>
public sealed record VisioSpecNode
{
    /// <summary>Stable id matching the Mermaid node id (e.g. "A0").</summary>
    public required string Id { get; init; }
    /// <summary>Mapping layer (compute / data / networking / identity / observability) or "intermediate"/"source".</summary>
    public required string Layer { get; init; }
    /// <summary>Human-readable label as it appears in the Mermaid graph.</summary>
    public required string Label { get; init; }
    /// <summary>Azure service token used to look up the icon (e.g. "App Service").</summary>
    public string? AzureService { get; init; }
    /// <summary>Friendly Azure service name from the manifest.</summary>
    public string? DisplayName { get; init; }
    /// <summary>Icon-pack category (e.g. "compute", "databases").</summary>
    public string? IconCategory { get; init; }
    /// <summary>SVG filename relative to <c>assets/azure-icons/svg/Azure_Public_Service_Icons/Icons/</c>.</summary>
    public string? IconRelativePath { get; init; }
    /// <summary>True when the manifest had a curated match; false for the fallback tile.</summary>
    public bool IconResolved { get; init; }
}

/// <summary>Directed edge in the Visio MCP spec — mirrors a Mermaid arrow.</summary>
public sealed record VisioSpecEdge
{
    public required string From { get; init; }
    public required string To { get; init; }
    public string? Label { get; init; }
}

/// <summary>Pointer to the icon pack the spec references, so the Visio MCP
/// server can hydrate icons from a known checkout or re-download them.</summary>
public sealed record VisioSpecIconPack
{
    public required string Source { get; init; }
    public required string Version { get; init; }
    public required string DownloadUrl { get; init; }
    /// <summary>Repo-relative root (under which the <c>iconRelativePath</c> entries resolve).</summary>
    public required string LocalRoot { get; init; }
}

/// <summary>Hand-off contract from VisioMcpAgent → Visio MCP server.
/// Returned by <c>GET /api/runs/{id}/visio-spec</c>.</summary>
public sealed record VisioSpec
{
    public required string RunId { get; init; }
    public required string Title { get; init; }
    public required string GeneratedAt { get; init; }
    public required string MermaidSource { get; init; }
    public required VisioSpecIconPack IconPack { get; init; }
    public IReadOnlyList<VisioSpecNode> Nodes { get; init; } = Array.Empty<VisioSpecNode>();
    public IReadOnlyList<VisioSpecEdge> Edges { get; init; } = Array.Empty<VisioSpecEdge>();
    /// <summary>Friendly instructions for the Visio MCP server / human reviewer.</summary>
    public required string Instructions { get; init; }
    /// <summary>Marketplace URL of the consuming Visio MCP server extension.</summary>
    public required string McpServerMarketplaceUrl { get; init; }
}

/// <summary>
/// A single translation run from a source cloud to Azure, through the *other*
/// hyperscaler as an intermediate "lens".
/// Wire shape mirrors the TypeScript <c>Run</c> interface in
/// <c>web/app/_data/runs.ts</c> exactly (camelCase JSON, enums as kebab-free lowercase strings).
/// </summary>
public sealed record Run
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required SourceCloud SourceCloud { get; init; }
    public required SourceCloud IntermediateCloud { get; init; }
    public required RunStatus Status { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public int? DurationSeconds { get; init; }
    public required SourceArtifact SourceArtifact { get; init; }
    public IReadOnlyList<MappingRow> Mapping { get; init; } = Array.Empty<MappingRow>();
    public required CostSummary Cost { get; init; }
    public required WafFindings Waf { get; init; }
    public string Bicep { get; init; } = string.Empty;
    public string Terraform { get; init; } = string.Empty;
    public string DiagramSummary { get; init; } = string.Empty;

    /// <summary>
    /// Mermaid graph source for the target Azure architecture. Optional.
    /// Empty when the orchestrator hasn't synthesized a diagram (Phase 0.5
    /// seed data). The frontend offers it as a `.mmd` download and can render
    /// it client-side.
    /// </summary>
    public string DiagramMermaid { get; init; } = string.Empty;

    /// <summary>
    /// Azure sales pitch tailored to the source cloud — the "why Azure" story
    /// the run page surfaces alongside the technical mapping. Optional so that
    /// older seed data (Phase 0.5) keeps round-tripping cleanly.
    /// </summary>
    public AzureSalesPitch? Sales { get; init; }

    /// <summary>
    /// Quantified migration confidence (0..100 + band + factors). Optional for
    /// seed-data compatibility; populated by the orchestrator on new runs.
    /// </summary>
    public MigrationConfidence? Confidence { get; init; }

    /// <summary>
    /// Curated Microsoft Learn / Architecture Center pointers, customized to
    /// the source cloud and to the layers present in the mapping. Defaults to
    /// empty for older seed data.
    /// </summary>
    public IReadOnlyList<LearnResource> LearnResources { get; init; } = Array.Empty<LearnResource>();

    /// <summary>
    /// Per-agent execution snapshot — what each agent did, when, and the
    /// message log between them. Optional so the existing seed runs keep
    /// round-tripping without modification.
    /// </summary>
    public AgentTopology? AgentTopology { get; init; }

    /// <summary>
    /// Roadmap of specialist agents the team could add next. Surfaced on the
    /// run page so the sales engine also drives product direction.
    /// </summary>
    public IReadOnlyList<ProposedAgent> ProposedAgents { get; init; } = Array.Empty<ProposedAgent>();

    /// <summary>
    /// Optional business use case the workload supports (e.g. "Customer-facing
    /// e-commerce checkout"). Mirrored from the inbound <see cref="RunRequest"/>
    /// so the run page can display it and the Sales agent can tailor copy.
    /// </summary>
    public string? BusinessUseCase { get; init; }

    /// <summary>
    /// Optional business goal driving the migration (e.g. "Reduce hosting
    /// cost by 20%"). Mirrored from <see cref="RunRequest"/>.
    /// </summary>
    public string? BusinessGoal { get; init; }

    /// <summary>
    /// SHA-256 hash of the inputs that uniquely identify a translation request
    /// (source cloud + prose + artifact name + business fields). Used by the
    /// API to detect duplicate submissions and let the client confirm before
    /// creating a near-identical run. Optional for seed-data compatibility.
    /// </summary>
    public string? InputHash { get; init; }

    /// <summary>
    /// Visio MCP-ready spec built by the <c>VisioMcpAgent</c>. Pairs the
    /// Mermaid diagram with concrete Azure icon-pack references so the
    /// Visio MCP server extension can render a styled .vsdx without further
    /// setup. Optional so seed runs and tests remain backwards-compatible.
    /// </summary>
    public VisioSpec? VisioSpec { get; init; }
}
