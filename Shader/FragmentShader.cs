
public class FragmentShader : ShaderAsset, IExportable
{
    public FragmentShader(int id, string name,
                          ShaderLanguage language = ShaderLanguage.Slang)
        : base(id, name, language)
    {
    }

    public override byte[] Compile()
    {
        if (string.IsNullOrWhiteSpace(SourceCode))
            throw new InvalidOperationException("Shader source is empty.");

        return new SlangShaderProgram(
            SourceCode,
            new ShaderEntryPoint("fragMain", ShaderStage.Fragment)).Compile();
    }

    public string Export(ExportTarget target) =>
        $"// {target} fragment shader '{Name}' (з {Language})";

    public string GetFileExtension() => Language switch
    {
        ShaderLanguage.Slang => ".slang",
        _ => throw new ArgumentOutOfRangeException(nameof(Language), Language, null)
    };
}