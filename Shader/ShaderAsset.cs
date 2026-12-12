using System.Runtime.CompilerServices;
using System.Text.Json;

public enum ShaderLanguage { Slang }
public enum ExportTarget { SPIRV }

public abstract class ShaderAsset : IExportable
{
    private static readonly Dictionary<string, Func<int, string, ShaderLanguage, IReadOnlyDictionary<string, JsonElement>, ShaderAsset>> Factories =
        new(StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<string, JsonElement> EmptyProperties =
        new Dictionary<string, JsonElement>();

    static ShaderAsset()
    {
        foreach (Type type in typeof(ShaderAsset).Assembly.GetTypes())
        {
            if (!type.IsAbstract && type.IsSubclassOf(typeof(ShaderAsset)))
                RuntimeHelpers.RunClassConstructor(type.TypeHandle);
        }
    }

    public int Id { get; }
    public string Name { get; set; }
    public string SourceCode { get; set; }
    public string? SourcePath { get; set; }
    public ShaderLanguage Language { get; set; }

    public abstract string Kind { get; }
    public abstract ShaderEntryPoint EntryPoint { get; }

    protected ShaderAsset(int id, string name, ShaderLanguage language = ShaderLanguage.Slang)
        : this(id, name, string.Empty, language) { }

    protected ShaderAsset(int id, string name, string sourceCode, ShaderLanguage language = ShaderLanguage.Slang)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Id = id;
        Name = name;
        SourceCode = sourceCode ?? string.Empty;
        Language = language;
    }

    protected static void RegisterKind(
        string kind,
        Func<int, string, ShaderLanguage, IReadOnlyDictionary<string, JsonElement>, ShaderAsset> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentNullException.ThrowIfNull(factory);
        Factories[kind] = factory;
    }

    public static ShaderAsset CreateFromMetadata(
        string kind,
        int id,
        string name,
        ShaderLanguage language,
        IReadOnlyDictionary<string, JsonElement>? properties = null)
    {
        if (string.IsNullOrWhiteSpace(kind) || !Factories.TryGetValue(kind, out var factory))
            throw new InvalidDataException($"Unsupported shader asset kind '{kind}'.");

        return factory(id, name, language, properties ?? EmptyProperties);
    }

    public virtual byte[] Compile()
    {
        if (string.IsNullOrWhiteSpace(SourceCode))
            throw new InvalidOperationException("Shader source is empty.");

        return new SlangShaderProgram(SourceCode, EntryPoint).Compile();
    }

    public virtual IReadOnlyDictionary<string, object?> GetMetadataProperties() =>
        new Dictionary<string, object?>();

    public virtual string GetSourceExtension() => Language switch
    {
        ShaderLanguage.Slang => ".slang",
        _ => throw new ArgumentOutOfRangeException(nameof(Language), Language, null)
    };

    public virtual string Export(ExportTarget target, string outputPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        if (target != ExportTarget.SPIRV)
            throw new ArgumentOutOfRangeException(nameof(target), target, null);

        string fullPath = Path.GetFullPath(outputPath);
        byte[] binary = Compile();
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllBytes(fullPath, binary);
        return fullPath;
    }

    public virtual string GetFileExtension(ExportTarget target) => target switch
    {
        ExportTarget.SPIRV => ".spv",
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
    };

    public override string ToString() => $"[{Id}] {Name}";
}
