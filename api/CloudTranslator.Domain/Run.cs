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
}
