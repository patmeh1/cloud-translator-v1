using System.Collections.Concurrent;
using CloudTranslator.Domain;

namespace CloudTranslator.Memory;

/// <summary>
/// Phase 1.0 in-memory <see cref="IRunStore"/>. Thread-safe (each method is a
/// single concurrent-dictionary operation under the hood). Pre-seeded with the
/// same demo runs the frontend mocks ship so the dashboard renders identically
/// whether <c>NEXT_PUBLIC_API_BASE_URL</c> is set or not.
/// </summary>
public sealed class InMemoryRunStore : IRunStore
{
    private readonly ConcurrentDictionary<string, Run> _runs = new(StringComparer.Ordinal);

    public InMemoryRunStore() : this(RunSeedData.Build()) { }

    public InMemoryRunStore(IEnumerable<Run> seed)
    {
        foreach (var r in seed)
        {
            _runs[r.Id] = r;
        }
    }

    public Task AddAsync(Run run, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!_runs.TryAdd(run.Id, run))
        {
            throw new InvalidOperationException($"Run '{run.Id}' already exists.");
        }
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Run run, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!_runs.ContainsKey(run.Id))
        {
            throw new KeyNotFoundException($"Run '{run.Id}' not found.");
        }
        _runs[run.Id] = run;
        return Task.CompletedTask;
    }

    public Task<Run?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        _runs.TryGetValue(id, out var run);
        return Task.FromResult(run);
    }

    public Task<IReadOnlyList<Run>> ListAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Run> ordered = _runs.Values
            .OrderByDescending(r => r.CreatedAt)
            .ToArray();
        return Task.FromResult(ordered);
    }
}
