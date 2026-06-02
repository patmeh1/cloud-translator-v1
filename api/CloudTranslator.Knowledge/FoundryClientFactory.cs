using System;
using Azure.AI.Agents.Persistent;
using Azure.AI.Inference;
using Azure.AI.Projects;
using Azure.Core;
using Azure.Identity;

namespace CloudTranslator.Knowledge;

/// <summary>
/// Single source of truth for constructing Microsoft Foundry SDK clients with
/// the right credential chain. Everything is MI-only — never accept API keys.
///
/// Resolution order:
///   1. Production / Azure-hosted: System-assigned ManagedIdentityCredential
///      (App Service MI). MI client ID can be supplied via
///      AZURE_CLIENT_ID environment variable when user-assigned identity is wired in.
///   2. Local dev: DefaultAzureCredential lets developers fall back to
///      AzureCliCredential / VisualStudioCredential / etc. without code changes.
/// </summary>
public sealed class FoundryClientFactory
{
    private readonly Uri _projectEndpoint;
    private readonly TokenCredential _credential;

    public FoundryClientFactory(FoundryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.ProjectEndpoint))
        {
            throw new InvalidOperationException(
                "FoundryOptions.ProjectEndpoint is required. Bind from FOUNDRY__PROJECT_ENDPOINT app setting.");
        }

        _projectEndpoint = new Uri(options.ProjectEndpoint);
        _credential = options.UseManagedIdentity
            ? string.IsNullOrWhiteSpace(options.ManagedIdentityClientId)
                ? new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned)
                : new ManagedIdentityCredential(ManagedIdentityId.FromUserAssignedClientId(options.ManagedIdentityClientId))
            : new DefaultAzureCredential();
    }

    /// <summary>
    /// Construct an AIProjectClient — entry point for managing connections,
    /// agents, deployments, evaluations, and indexes inside the Foundry project.
    /// </summary>
    public AIProjectClient CreateProjectClient() => new(_projectEndpoint, _credential);

    /// <summary>
    /// Construct a PersistentAgentsClient — used to create/run hosted agents
    /// (the Orchestrator and AzureSpecialist live here).
    /// </summary>
    public PersistentAgentsClient CreateAgentsClient() => new(_projectEndpoint.ToString(), _credential);

    /// <summary>
    /// Construct a ChatCompletionsClient bound to a specific deployment.
    /// Used by lightweight in-process agents that don't need hosted state.
    /// </summary>
    public ChatCompletionsClient CreateChatClient() => new(_projectEndpoint, _credential);

    /// <summary>
    /// Construct an EmbeddingsClient — used by the KB indexer + retrieval layer.
    /// </summary>
    public EmbeddingsClient CreateEmbeddingsClient() => new(_projectEndpoint, _credential);

    public Uri ProjectEndpoint => _projectEndpoint;
    public TokenCredential Credential => _credential;
}

/// <summary>
/// Bound from configuration section <c>Foundry</c> (env: <c>FOUNDRY__*</c>).
/// </summary>
public sealed class FoundryOptions
{
    /// <summary>Foundry project endpoint (e.g. https://&lt;subdomain&gt;.services.ai.azure.com/api/projects/&lt;proj&gt;).</summary>
    public string ProjectEndpoint { get; set; } = string.Empty;

    /// <summary>Foundry account (AIServices) endpoint — used by tooling/diagnostics.</summary>
    public string AccountEndpoint { get; set; } = string.Empty;

    /// <summary>Deployment name for the primary chat model (e.g. gpt-4.1).</summary>
    public string DeploymentChat { get; set; } = "gpt-4.1";

    /// <summary>Deployment name for the fast/cheap chat model (e.g. gpt-4.1-mini).</summary>
    public string DeploymentChatMini { get; set; } = "gpt-4.1-mini";

    /// <summary>Deployment name for the embedding model (e.g. text-embedding-3-large).</summary>
    public string DeploymentEmbedding { get; set; } = "text-embedding-3-large";

    /// <summary>Use managed identity. true for Azure-hosted, false for local dev.</summary>
    public bool UseManagedIdentity { get; set; } = true;

    /// <summary>Optional user-assigned MI client ID. Null/empty = system-assigned.</summary>
    public string? ManagedIdentityClientId { get; set; }
}
