using CloudTranslator.Agents;
using CloudTranslator.Domain;

namespace CloudTranslator.Tests;

public class StubRunOrchestratorTests
{
    [Fact]
    public async Task Empty_prose_and_no_artifact_throws()
    {
        var orch = new StubRunOrchestrator();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws }));
    }

    [Fact]
    public async Task Aws_source_yields_gcp_intermediate()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "Three-tier web app on EC2."
        });

        Assert.Equal(SourceCloud.Aws, run.SourceCloud);
        Assert.Equal(SourceCloud.Gcp, run.IntermediateCloud);
        Assert.Equal(RunStatus.Completed, run.Status);
    }

    [Fact]
    public async Task Gcp_source_yields_aws_intermediate()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Gcp,
            Prose = "GKE cluster with Cloud SQL."
        });

        Assert.Equal(SourceCloud.Gcp, run.SourceCloud);
        Assert.Equal(SourceCloud.Aws, run.IntermediateCloud);
    }

    [Fact]
    public async Task Title_synthesized_when_null()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "anything",
            SourceArtifact = new SourceArtifact { Kind = SourceArtifactKind.Terraform, Name = "main.tf" }
        });

        Assert.Contains("AWS", run.Title);
        Assert.Contains("main.tf", run.Title);
        Assert.Contains("Azure", run.Title);
    }

    [Fact]
    public async Task Falls_back_to_prose_artifact_when_none_provided()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Gcp,
            Prose = "Cloud Run + Firestore."
        });

        Assert.Equal(SourceArtifactKind.Prose, run.SourceArtifact.Kind);
        Assert.Equal("prose-input.txt", run.SourceArtifact.Name);
        Assert.Equal("Cloud Run + Firestore.", run.SourceArtifact.Prose);
    }

    [Fact]
    public async Task Mapping_always_has_five_layers()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "anything"
        });

        Assert.Equal(5, run.Mapping.Count);
        Assert.Contains(run.Mapping, m => m.Layer == MappingLayer.Compute);
        Assert.Contains(run.Mapping, m => m.Layer == MappingLayer.Data);
        Assert.Contains(run.Mapping, m => m.Layer == MappingLayer.Networking);
        Assert.Contains(run.Mapping, m => m.Layer == MappingLayer.Identity);
        Assert.Contains(run.Mapping, m => m.Layer == MappingLayer.Observability);
    }

    [Fact]
    public async Task Id_starts_with_run_prefix_and_is_unique_per_clock_tick()
    {
        var orch = new StubRunOrchestrator();
        var r1 = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "a" });
        var r2 = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "b" });

        Assert.StartsWith("run_", r1.Id);
        Assert.StartsWith("run_", r2.Id);
        Assert.NotEqual(r1.Id, r2.Id);
    }

    [Fact]
    public async Task TargetRegion_appears_in_diagram_summary()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "anything",
            TargetRegion = "swedencentral"
        });

        Assert.Contains("swedencentral", run.DiagramSummary);
    }
}
