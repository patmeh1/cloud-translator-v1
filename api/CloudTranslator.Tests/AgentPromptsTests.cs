using CloudTranslator.Agents;

namespace CloudTranslator.Tests;

public class AgentPromptsTests
{
    [Fact]
    public void Every_AgentName_maps_to_a_prompt_file()
    {
        foreach (AgentName name in Enum.GetValues<AgentName>())
        {
            var file = AgentPrompts.FileName(name);
            Assert.False(string.IsNullOrWhiteSpace(file), $"Missing prompt mapping for {name}.");
            Assert.EndsWith(".md", file);
        }
    }

    [Fact]
    public void Unknown_AgentName_throws()
    {
        // ReSharper disable once HeapView.BoxingAllocation
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AgentPrompts.FileName((AgentName)999));
    }
}
