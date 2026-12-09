using System.Globalization;
using System.Text.Json;

public sealed class ShaderAssetRepository : IRepository<ShaderAsset>
{
    private readonly string directoryPath;

    public ShaderAssetRepository(string? directoryPath = null)
    {
        this.directoryPath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(directoryPath)
                ? Path.Combine(AppContext.BaseDirectory, "ShaderAssets")
                : directoryPath);
        Directory.CreateDirectory(this.directoryPath);
    }

    public IReadOnlyList<ShaderAsset> GetAll() =>
        Directory.EnumerateFiles(directoryPath, "*.json")
            .Select(ReadAsset)
            .OrderBy(asset => asset.Id)
            .ToArray();

    public ShaderAsset? GetById(int id)
    {
        string metadataPath = GetMetadataPath(id);
        return File.Exists(metadataPath) ? ReadAsset(metadataPath) : null;
    }

    public void Add(ShaderAsset entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        EnsureSupported(entity);

        if (File.Exists(GetMetadataPath(entity.Id)) || File.Exists(GetSourcePath(entity.Id)))
            throw new InvalidOperationException($"A shader asset with ID {entity.Id} already exists.");

        WriteAsset(entity);
    }

    public void Update(ShaderAsset entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        EnsureSupported(entity);

        if (!File.Exists(GetMetadataPath(entity.Id)))
            throw new KeyNotFoundException($"No shader asset with ID {entity.Id} exists.");

        WriteAsset(entity);
    }

    public void Delete(int id)
    {
        string metadataPath = GetMetadataPath(id);
        if (!File.Exists(metadataPath))
            throw new KeyNotFoundException($"No shader asset with ID {id} exists.");

        File.Delete(metadataPath);
        File.Delete(GetSourcePath(id));
    }

    private void WriteAsset(ShaderAsset asset)
    {
        AssetMetadata metadata = asset switch
        {
            VertexShader vertexShader => new AssetMetadata(
                vertexShader.Id, vertexShader.Name, "Vertex", vertexShader.Language, vertexShader.AttributeCount),
            FragmentShader fragmentShader => new AssetMetadata(
                fragmentShader.Id, fragmentShader.Name, "Fragment", fragmentShader.Language),
            _ => throw new NotSupportedException($"Shader asset type '{asset.GetType().Name}' is not supported.")
        };

        File.WriteAllText(GetSourcePath(asset.Id), asset.SourceCode);
        File.WriteAllText(
            GetMetadataPath(asset.Id),
            JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));
    }

    private ShaderAsset ReadAsset(string metadataPath)
    {
        AssetMetadata metadata = JsonSerializer.Deserialize<AssetMetadata>(File.ReadAllText(metadataPath))
            ?? throw new InvalidDataException($"Shader asset metadata '{metadataPath}' is empty.");
        if (string.IsNullOrWhiteSpace(metadata.Name))
            throw new InvalidDataException($"Shader asset metadata '{metadataPath}' has no name.");

        string source = File.ReadAllText(GetSourcePath(metadata.Id));
        ShaderAsset asset = metadata.Kind switch
        {
            "Vertex" when metadata.AttributeCount.HasValue =>
                new VertexShader(metadata.Id, metadata.Name, metadata.AttributeCount.Value, metadata.Language),
            "Fragment" => new FragmentShader(metadata.Id, metadata.Name, metadata.Language),
            _ => throw new InvalidDataException(
                $"Shader asset metadata '{metadataPath}' has an unsupported shader type.")
        };
        asset.SourceCode = source;
        return asset;
    }

    private void EnsureSupported(ShaderAsset asset)
    {
        if (asset is not VertexShader and not FragmentShader)
            throw new NotSupportedException($"Shader asset type '{asset.GetType().Name}' is not supported.");
    }

    private string GetMetadataPath(int id) =>
        Path.Combine(directoryPath, id.ToString(CultureInfo.InvariantCulture) + ".json");

    private string GetSourcePath(int id) =>
        Path.Combine(directoryPath, id.ToString(CultureInfo.InvariantCulture) + ".slang");

    private sealed record AssetMetadata(int Id, string Name, string Kind, ShaderLanguage Language, int? AttributeCount = null);
}
