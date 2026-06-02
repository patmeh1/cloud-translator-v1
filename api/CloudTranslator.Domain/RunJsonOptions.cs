using System.Text.Json;
using System.Text.Json.Serialization;

namespace CloudTranslator.Domain;

/// <summary>
/// Shared JSON settings so the API and tests round-trip <see cref="Run"/> the same way
/// and produce wire shape that matches the TypeScript frontend types.
/// </summary>
public static class RunJsonOptions
{
    /// <summary>Build a fresh, fully-configured <see cref="JsonSerializerOptions"/> instance.</summary>
    public static JsonSerializerOptions CreateDefault()
    {
        var opts = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };
        opts.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return opts;
    }
}
