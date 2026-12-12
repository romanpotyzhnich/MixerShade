using System.Text.Json;

public class VertexShader : ShaderAsset
{
    public int AttributeCount { get; set; }

    static VertexShader() => RegisterKind(
        "Vertex",
        (id, name, language, properties) =>
        {
            if (!properties.TryGetValue(nameof(AttributeCount), out JsonElement attributeElement) ||
                !attributeElement.TryGetInt32(out int attributeCount))
            {
                throw new InvalidDataException("VertexShader metadata is missing a valid AttributeCount.");
            }

            return new VertexShader(id, name, attributeCount, language);
        });

    public VertexShader(
        int id,
        string name,
        int attributeCount = 3,
        ShaderLanguage language = ShaderLanguage.Slang)
        : base(id, name, language)
    {
        AttributeCount = attributeCount;
    }

    public override string Kind => "Vertex";
    public override ShaderEntryPoint EntryPoint => new("vertMain", ShaderStage.Vertex);

    public override IReadOnlyDictionary<string, object?> GetMetadataProperties() =>
        new Dictionary<string, object?>
        {
            [nameof(AttributeCount)] = AttributeCount
        };
}
