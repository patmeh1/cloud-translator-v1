using System.Text.Json;
using CloudTranslator.Domain;
using CloudTranslator.Memory;

namespace CloudTranslator.Tests;

public class RunSerializationTests
{
    private static readonly JsonSerializerOptions Options = RunJsonOptions.CreateDefault();

    [Fact]
    public void Seeded_run_serializes_with_camelCase_and_lowercase_enums()
    {
        var run = RunSeedData.Build().First(r => r.Id == "run_01HXYZ7K3M2QA8");

        var json = JsonSerializer.Serialize(run, Options);

        // camelCase property names
        Assert.Contains("\"sourceCloud\":", json);
        Assert.Contains("\"intermediateCloud\":", json);
        Assert.Contains("\"createdAt\":", json);
        Assert.DoesNotContain("\"SourceCloud\":", json);

        // enums serialized as lowercase strings (camelCase policy)
        Assert.Contains("\"sourceCloud\":\"aws\"", json);
        Assert.Contains("\"status\":\"completed\"", json);
    }

    [Fact]
    public void MappingRow_layer_serializes_as_lowercase()
    {
        var run = RunSeedData.Build().First();

        var json = JsonSerializer.Serialize(run.Mapping, Options);

        Assert.Contains("\"layer\":\"compute\"", json);
    }

    [Fact]
    public void Roundtrip_preserves_run_shape()
    {
        var original = RunSeedData.Build().First(r => r.Id == "run_01HXYZ7K3M2QA8");

        var json = JsonSerializer.Serialize(original, Options);
        var roundtripped = JsonSerializer.Deserialize<Run>(json, Options);

        Assert.NotNull(roundtripped);
        Assert.Equal(original.Id, roundtripped!.Id);
        Assert.Equal(original.SourceCloud, roundtripped.SourceCloud);
        Assert.Equal(original.IntermediateCloud, roundtripped.IntermediateCloud);
        Assert.Equal(original.Status, roundtripped.Status);
        Assert.Equal(original.Mapping.Count, roundtripped.Mapping.Count);
        Assert.Equal(original.Cost.TotalUsd, roundtripped.Cost.TotalUsd);
    }

    [Fact]
    public void Null_optional_fields_are_omitted()
    {
        var minimal = new Run
        {
            Id = "run_TEST",
            Title = "t",
            SourceCloud = SourceCloud.Aws,
            IntermediateCloud = SourceCloud.Gcp,
            Status = RunStatus.Pending,
            CreatedAt = DateTimeOffset.UnixEpoch,
            SourceArtifact = new SourceArtifact { Kind = SourceArtifactKind.Prose, Name = "x" },
            Cost = new CostSummary(),
            Waf = new WafFindings()
        };

        var json = JsonSerializer.Serialize(minimal, Options);

        Assert.DoesNotContain("\"prose\":", json);
        Assert.DoesNotContain("\"excerpt\":", json);
        Assert.DoesNotContain("\"durationSeconds\":", json);
    }
}
