using CloudTranslator.Domain;
using CloudTranslator.Memory;

namespace CloudTranslator.Tests;

public class InMemoryRunStoreTests
{
    [Fact]
    public async Task Seeded_store_contains_four_runs_newest_first()
    {
        var store = new InMemoryRunStore();

        var runs = (await store.ListAsync()).ToArray();

        Assert.Equal(4, runs.Length);
        // Seed data is ordered such that newest CreatedAt is first.
        for (var i = 1; i < runs.Length; i++)
        {
            Assert.True(runs[i - 1].CreatedAt >= runs[i].CreatedAt);
        }
    }

    [Fact]
    public async Task Add_then_Get_returns_same_run()
    {
        var store = new InMemoryRunStore(Array.Empty<Run>());
        var run = SampleRun("run_TEST00000001");

        await store.AddAsync(run);

        var fetched = await store.GetAsync(run.Id);
        Assert.NotNull(fetched);
        Assert.Equal(run.Id, fetched!.Id);
    }

    [Fact]
    public async Task Add_duplicate_throws()
    {
        var store = new InMemoryRunStore(Array.Empty<Run>());
        var run = SampleRun("run_TEST00000002");

        await store.AddAsync(run);

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddAsync(run));
    }

    [Fact]
    public async Task Update_missing_throws()
    {
        var store = new InMemoryRunStore(Array.Empty<Run>());

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            store.UpdateAsync(SampleRun("run_TEST00000003")));
    }

    [Fact]
    public async Task Get_missing_returns_null()
    {
        var store = new InMemoryRunStore(Array.Empty<Run>());

        Assert.Null(await store.GetAsync("does-not-exist"));
    }

    private static Run SampleRun(string id) => new()
    {
        Id = id,
        Title = "Sample run",
        SourceCloud = SourceCloud.Aws,
        IntermediateCloud = SourceCloud.Gcp,
        Status = RunStatus.Completed,
        CreatedAt = DateTimeOffset.UtcNow,
        DurationSeconds = 0,
        SourceArtifact = new SourceArtifact
        {
            Kind = SourceArtifactKind.Prose,
            Name = "prose-input.txt",
            Prose = "hello"
        },
        Cost = new CostSummary { TotalUsd = 0m },
        Waf = new WafFindings()
    };
}
