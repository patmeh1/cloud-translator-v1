using CloudTranslator.Domain;

namespace CloudTranslator.Agents;

/// <summary>
/// Coordinates the 10 Cloud Translator agents to produce a complete <see cref="Run"/>
/// for a given <see cref="RunRequest"/>.
///
/// Phase 1.0 ships <c>StubRunOrchestrator</c>, which synthesizes a deterministic
/// run without calling Foundry. Phase 1.1 replaces it with a Foundry-backed
/// implementation that fans out to the persistent agents.
/// </summary>
public interface IRunOrchestrator
{
    /// <summary>
    /// Kick off (and, in the stub case, immediately complete) a translation run.
    /// Implementations should always return a fully-populated <see cref="Run"/>;
    /// async, long-running execution is layered on top in Phase 1.1.
    /// </summary>
    Task<Run> StartAsync(RunRequest request, CancellationToken cancellationToken = default);
}
