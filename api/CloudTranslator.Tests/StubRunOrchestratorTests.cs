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

    [Fact]
    public async Task Aws_run_produces_aws_specific_sales_pitch()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "anything"
        });

        Assert.NotNull(run.Sales);
        Assert.Contains("AWS", run.Sales!.Headline);
        Assert.NotEmpty(run.Sales.KeyPoints);
        Assert.NotEmpty(run.Sales.Differentiators);
        // AWS pitch must mention Azure Hybrid Benefit — the strongest AWS-specific lever.
        Assert.Contains(run.Sales.KeyPoints, p => p.Title.Contains("Hybrid Benefit", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Gcp_run_produces_gcp_specific_sales_pitch()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Gcp,
            Prose = "anything"
        });

        Assert.NotNull(run.Sales);
        Assert.Contains("GCP", run.Sales!.Headline);
        // GCP pitch must reference regions or Fabric — two of the strongest GCP differentiators.
        Assert.Contains(run.Sales.KeyPoints, p =>
            p.Title.Contains("regions", StringComparison.OrdinalIgnoreCase) ||
            p.Title.Contains("Fabric", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Confidence_score_lies_in_clamped_range_and_has_band()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "anything",
            TargetRegion = "swedencentral",
            SourceArtifact = new SourceArtifact { Kind = SourceArtifactKind.Terraform, Name = "main.tf" }
        });

        Assert.NotNull(run.Confidence);
        Assert.InRange(run.Confidence!.Score, 55, 96);
        Assert.NotEmpty(run.Confidence.Rationale);
        Assert.NotEmpty(run.Confidence.Factors);
        // AWS + terraform + primary region + full mapping → at least High band.
        Assert.True(
            run.Confidence.Band is ConfidenceBand.High or ConfidenceBand.VeryHigh,
            $"Expected High or VeryHigh, got {run.Confidence.Band} ({run.Confidence.Score}).");
    }

    [Fact]
    public async Task Confidence_drops_for_non_primary_region()
    {
        var orch = new StubRunOrchestrator();
        var primary = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "anything",
            TargetRegion = "swedencentral"
        });
        var obscure = await orch.StartAsync(new RunRequest
        {
            SourceCloud = SourceCloud.Aws,
            Prose = "anything",
            TargetRegion = "qatarcentral"
        });

        Assert.NotNull(primary.Confidence);
        Assert.NotNull(obscure.Confidence);
        Assert.True(
            primary.Confidence!.Score > obscure.Confidence!.Score,
            $"Primary-region run ({primary.Confidence.Score}) should score higher than non-primary ({obscure.Confidence.Score}).");
    }

    [Fact]
    public async Task Learn_resources_include_source_specific_and_cross_cutting()
    {
        var orch = new StubRunOrchestrator();
        var awsRun = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "x" });
        var gcpRun = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Gcp, Prose = "x" });

        Assert.NotEmpty(awsRun.LearnResources);
        Assert.NotEmpty(gcpRun.LearnResources);

        // Source-specific: AWS run must include aws-professional; GCP must include gcp-professional.
        Assert.Contains(awsRun.LearnResources, r => r.Url.Contains("aws-professional"));
        Assert.Contains(gcpRun.LearnResources, r => r.Url.Contains("gcp-professional"));
        Assert.DoesNotContain(awsRun.LearnResources, r => r.Url.Contains("gcp-professional"));
        Assert.DoesNotContain(gcpRun.LearnResources, r => r.Url.Contains("aws-professional"));

        // Cross-cutting: every run gets WAF + CAF + Azure Migrate.
        foreach (var run in new[] { awsRun, gcpRun })
        {
            Assert.Contains(run.LearnResources, r => r.Url.Contains("well-architected"));
            Assert.Contains(run.LearnResources, r => r.Url.Contains("cloud-adoption-framework"));
            Assert.Contains(run.LearnResources, r => r.Url.Contains("azure/migrate"));
        }
    }

    [Fact]
    public async Task Learn_resources_include_per_layer_product_docs_from_mapping()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "x" });

        // AWS default mapping puts App Service in compute, Cosmos DB in data,
        // Front Door in networking, Entra ID in identity, Log Analytics in
        // observability — so we expect at least one product doc per layer.
        Assert.Contains(run.LearnResources, r => r.Url.Contains("/azure/app-service"));
        Assert.Contains(run.LearnResources, r => r.Url.Contains("/azure/cosmos-db"));
        Assert.Contains(run.LearnResources, r => r.Url.Contains("/azure/frontdoor"));
        Assert.Contains(run.LearnResources, r => r.Url.Contains("/entra/identity"));
        Assert.Contains(run.LearnResources, r => r.Url.Contains("azure-monitor"));

        // Every resource has a non-empty https URL.
        Assert.All(run.LearnResources, r =>
        {
            Assert.StartsWith("https://learn.microsoft.com/", r.Url);
            Assert.False(string.IsNullOrWhiteSpace(r.Title));
        });
    }

    [Fact]
    public async Task Agent_topology_lists_all_ten_agents_with_completed_status()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "x" });

        Assert.NotNull(run.AgentTopology);
        Assert.Equal(11, run.AgentTopology!.Activities.Count);

        var expected = new[]
        {
            "Orchestrator", "Intake", "SourceCloudSpecialist", "AzureSpecialist",
            "Mapping", "Architecture", "VisioMcpAgent", "Iac", "Cost", "Security", "Validation"
        };
        foreach (var name in expected)
        {
            Assert.Contains(run.AgentTopology.Activities, a => a.Agent == name);
        }

        Assert.All(run.AgentTopology.Activities, a =>
        {
            Assert.Equal(AgentActivityStatus.Completed, a.Status);
            Assert.False(string.IsNullOrWhiteSpace(a.Role));
            Assert.False(string.IsNullOrWhiteSpace(a.CurrentStep));
            Assert.NotNull(a.StartedAt);
            Assert.NotNull(a.CompletedAt);
            Assert.True(a.DurationMs > 0);
        });
    }

    [Fact]
    public async Task Agent_topology_has_a_coherent_message_log()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "x" });

        var topology = run.AgentTopology!;
        Assert.NotEmpty(topology.Messages);

        // Sequence numbers must be strictly monotonic starting at 1.
        for (int i = 0; i < topology.Messages.Count; i++)
        {
            Assert.Equal(i + 1, topology.Messages[i].Sequence);
        }

        // Conversation must include all four core message kinds — proves the
        // multi-agent collaboration story renders.
        Assert.Contains(topology.Messages, m => m.Kind == AgentMessageKind.Request);
        Assert.Contains(topology.Messages, m => m.Kind == AgentMessageKind.Response);
        Assert.Contains(topology.Messages, m => m.Kind == AgentMessageKind.Handoff);
        Assert.Contains(topology.Messages, m => m.Kind == AgentMessageKind.Question);
        Assert.Contains(topology.Messages, m => m.Kind == AgentMessageKind.Answer);

        // Every message's From + To must be a real agent name (or "*" for broadcasts).
        var known = topology.Activities.Select(a => a.Agent).ToHashSet();
        Assert.All(topology.Messages, m =>
        {
            Assert.True(known.Contains(m.From), $"Unknown sender: {m.From}");
            Assert.True(m.To == "*" || known.Contains(m.To), $"Unknown receiver: {m.To}");
            Assert.False(string.IsNullOrWhiteSpace(m.Topic));
            Assert.False(string.IsNullOrWhiteSpace(m.Summary));
        });

        // Timestamps stay within the topology window.
        Assert.All(topology.Messages, m =>
        {
            Assert.InRange(m.At, topology.StartedAt, topology.CompletedAt);
        });
    }

    [Fact]
    public async Task Proposed_agents_are_priority_ordered_with_required_metadata()
    {
        var orch = new StubRunOrchestrator();
        var run = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "x" });

        Assert.NotEmpty(run.ProposedAgents);
        Assert.True(run.ProposedAgents.Count >= 7, $"Expected at least 7 proposed agents, got {run.ProposedAgents.Count}.");

        // High-priority must-haves should be present.
        Assert.Contains(run.ProposedAgents, p => p.Name == "FinOpsOptimizer" && p.Priority == 5);
        Assert.Contains(run.ProposedAgents, p => p.Name == "IdentityMapper" && p.Priority == 5);
        Assert.Contains(run.ProposedAgents, p => p.Name == "DataMovementPlanner" && p.Priority == 5);

        // Every proposed agent must be fully populated.
        Assert.All(run.ProposedAgents, p =>
        {
            Assert.False(string.IsNullOrWhiteSpace(p.Name));
            Assert.False(string.IsNullOrWhiteSpace(p.Role));
            Assert.False(string.IsNullOrWhiteSpace(p.Why));
            Assert.InRange(p.Priority, 1, 5);
            Assert.NotEmpty(p.Inputs);
            Assert.NotEmpty(p.Outputs);
        });
    }

    [Fact]
    public async Task Agent_topology_message_for_aws_run_mentions_aws()
    {
        var orch = new StubRunOrchestrator();
        var awsRun = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Aws, Prose = "x" });
        var gcpRun = await orch.StartAsync(new RunRequest { SourceCloud = SourceCloud.Gcp, Prose = "x" });

        // The message log should reflect the source cloud so the conversation
        // reads naturally per-run.
        Assert.Contains(awsRun.AgentTopology!.Messages, m => m.Summary.Contains("AWS"));
        Assert.Contains(gcpRun.AgentTopology!.Messages, m => m.Summary.Contains("GCP"));
    }
}
