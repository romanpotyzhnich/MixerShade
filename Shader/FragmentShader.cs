using System.Text.RegularExpressions;

public partial class FragmentShader : ShaderAsset
{
    static FragmentShader() => RegisterKind(
        "Fragment",
        (id, name, language, _) => new FragmentShader(id, name, language));

    public string? SharedSource { get; set; }

    public FragmentShader(
        int id,
        string name,
        ShaderLanguage language = ShaderLanguage.Slang)
        : base(id, name, language)
    {
    }

    public override string Kind => "Fragment";
    public override ShaderEntryPoint EntryPoint => new("fragMain", ShaderStage.Fragment);

    public override byte[] Compile()
    {
        if (string.IsNullOrWhiteSpace(SourceCode))
            throw new InvalidOperationException("Shader source is empty.");

        string compilationSource = NeedsSharedDeclarations() && !string.IsNullOrWhiteSpace(SharedSource)
            ? string.Join(Environment.NewLine, SharedSource, SourceCode)
            : SourceCode;

        return new SlangShaderProgram(compilationSource, EntryPoint).Compile();
    }

    private bool NeedsSharedDeclarations() =>
        !VsOutputStructRegex().IsMatch(SourceCode) &&
        !PushConstantsStructRegex().IsMatch(SourceCode);

    [GeneratedRegex(@"\bstruct\s+VSOutput\b")]
    private static partial Regex VsOutputStructRegex();

    [GeneratedRegex(@"\bstruct\s+PushConstants\b")]
    private static partial Regex PushConstantsStructRegex();
}
