namespace CloudTranslator.Domain;

/// <summary>
/// What the client POSTs to <c>/api/runs</c> to kick off a translation.
/// Either <see cref="SourceArtifact"/> or <see cref="Prose"/> (or both) must be supplied.
/// </summary>
public sealed record RunRequest
{
    /// <summary>Source cloud declared by the user. Intake agent verifies in Phase 1.1.</summary>
    public required SourceCloud SourceCloud { get; init; }

    /// <summary>Free-form prose description of the source architecture.</summary>
    public string? Prose { get; init; }

    /// <summary>Original artifact (file upload / sample reference / pasted IaC).</summary>
    public SourceArtifact? SourceArtifact { get; init; }

    /// <summary>Target Azure region (e.g. <c>swedencentral</c>).</summary>
    public string? TargetRegion { get; init; }

    /// <summary>
    /// Optional human-friendly title. If null, the orchestrator synthesizes one
    /// from the source cloud + sample name.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Optional business use case the workload supports (e.g. "Customer-facing
    /// e-commerce checkout"). Shown on the run detail page and used by the
    /// Sales agent to tailor the executive summary.
    /// </summary>
    public string? BusinessUseCase { get; init; }

    /// <summary>
    /// Optional business goal driving the migration (e.g. "Reduce hosting
    /// cost by 20% within 6 months while improving DR posture").
    /// </summary>
    public string? BusinessGoal { get; init; }
}
