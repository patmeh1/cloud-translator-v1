namespace CloudTranslator.Agents;

/// <summary>
/// Marker for the 10 Cloud Translator agents. The actual agent registration +
/// orchestration wiring (Microsoft Agent Framework) is added in Phase 1.
///
/// Prompt files live in <c>Prompts/</c> and are loaded at runtime by name.
/// </summary>
public enum AgentName
{
    Orchestrator,
    Intake,
    SourceCloudSpecialist,
    AzureSpecialist,
    Mapping,
    Architecture,
    Iac,
    Security,
    Cost,
    Validation
}

/// <summary>Registry-style helper for fetching a prompt by enum value.</summary>
public static class AgentPrompts
{
    /// <summary>Relative filename within <c>Prompts/</c> for each agent.</summary>
    public static string FileName(AgentName name) => name switch
    {
        AgentName.Orchestrator           => "orchestrator.md",
        AgentName.Intake                 => "intake.md",
        AgentName.SourceCloudSpecialist  => "source-cloud-specialist.md",
        AgentName.AzureSpecialist        => "azure-specialist.md",
        AgentName.Mapping                => "mapping.md",
        AgentName.Architecture           => "architecture.md",
        AgentName.Iac                    => "iac.md",
        AgentName.Security               => "security.md",
        AgentName.Cost                   => "cost.md",
        AgentName.Validation             => "validation.md",
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
    };
}
