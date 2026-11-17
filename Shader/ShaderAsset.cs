using Slangc.NET;


public enum ShaderLanguage  { Slang }
public enum ExportTarget    { SPIRV }

public abstract class ShaderAsset
{
    public int Id { get; }
    public string Name { get; }
    public string SourceCode { get; set; }
    public ShaderLanguage Language { get; set; }

    protected ShaderAsset(int id, string name, ShaderLanguage language = ShaderLanguage.Slang)
        : this(id, name, string.Empty, language) { }

    protected ShaderAsset(int id, string name, string sourceCode, ShaderLanguage language = ShaderLanguage.Slang)
    {
        Id = id;
        Name = name;
        SourceCode = sourceCode;
        Language = language;
    }

    public abstract byte[] Compile();

    public override string ToString() => $"[{Id}] {Name}";
}