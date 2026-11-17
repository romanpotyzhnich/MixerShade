public class VertexShader : ShaderAsset, IExportable
{
    public int AttributeCount { get; set; }

    public VertexShader(int id, string name, int attributeCount,
                        ShaderLanguage language = ShaderLanguage.Slang)
        : base(id, name, language)
    {
        AttributeCount = attributeCount;
    }

    public override byte[] Compile()
    {
        if (string.IsNullOrWhiteSpace(SourceCode))
            throw new InvalidOperationException("Shader source is empty.");

        return new SlangShaderProgram(
            SourceCode,
            new ShaderEntryPoint("vertMain", ShaderStage.Vertex)).Compile();
    }

    public string Export(ExportTarget target) =>
        $"// {target} vertex shader '{Name}' (з {Language}, {AttributeCount} attributes)";

    public string GetFileExtension() => Language switch
    {
        ShaderLanguage.Slang => ".slang",
        _ => throw new ArgumentOutOfRangeException(nameof(Language), Language, null)
    };
}