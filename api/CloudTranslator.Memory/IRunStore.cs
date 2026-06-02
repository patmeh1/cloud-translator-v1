using CloudTranslator.Domain;

namespace CloudTranslator.Memory;

/// <summary>
/// Persistence boundary for translation runs.
/// Phase 1.0 ships an in-memory implementation; Phase 1.1 swaps in Cosmos NoSQL.
/// </summary>
public interface IRunStore
{
    /// <summary>Persist a new run. Throws if a run with the same id already exists.</summary>
    Task AddAsync(Run run, CancellationToken cancellationToken = default);

    /// <summary>Replace an existing run (same id). Throws if the run does not exist.</summary>
    Task UpdateAsync(Run run, CancellationToken cancellationToken = default);

    /// <summary>Fetch a single run, or null if not found.</summary>
    Task<Run?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>List runs newest-first.</summary>
    Task<IReadOnlyList<Run>> ListAsync(CancellationToken cancellationToken = default);
}
