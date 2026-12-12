using System.Globalization;
using System.Text.Json;

public sealed class ShaderAssetRepository : IRepository<ShaderAsset>
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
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

        if (File.Exists(GetMetadataPath(entity.Id)) ||
            (string.IsNullOrWhiteSpace(entity.SourcePath) && File.Exists(GetDefaultSourcePath(entity))))
        {
            throw new InvalidOperationException($"A shader asset with ID {entity.Id} already exists.");
        }

        WriteAsset(entity);
    }

    public void Update(ShaderAsset entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (!File.Exists(GetMetadataPath(entity.Id)))
            throw new KeyNotFoundException($"No shader asset with ID {entity.Id} exists.");

        WriteAsset(entity);
    }

    public void Save(ShaderAsset entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        WriteAsset(entity);
    }

    public void Delete(int id)
    {
        string metadataPath = GetMetadataPath(id);
        if (!File.Exists(metadataPath))
            throw new KeyNotFoundException($"No shader asset with ID {id} exists.");

        AssetMetadata metadata = ReadMetadata(metadataPath);
        File.Delete(metadataPath);

        string sourcePath = ResolveReadSourcePath(metadata);
        if (IsInsideRepositoryDirectory(sourcePath) && File.Exists(sourcePath))
            File.Delete(sourcePath);
    }

    private void WriteAsset(ShaderAsset asset)
    {
        string sourcePath = ResolveWriteSourcePath(asset);
        string? sourceDirectory = Path.GetDirectoryName(sourcePath);
        if (!string.IsNullOrEmpty(sourceDirectory))
            Directory.CreateDirectory(sourceDirectory);

        AssetMetadata metadata = AssetMetadata.FromAsset(asset, sourcePath);

        File.WriteAllText(sourcePath, asset.SourceCode);
        File.WriteAllText(
            GetMetadataPath(asset.Id),
            JsonSerializer.Serialize(metadata, JsonOptions));
    }

    private ShaderAsset ReadAsset(string metadataPath)
    {
        AssetMetadata metadata = ReadMetadata(metadataPath);
        string sourcePath = ResolveReadSourcePath(metadata);
        ShaderAsset asset = ShaderAsset.CreateFromMetadata(
            metadata.Kind,
            metadata.Id,
            metadata.Name,
            metadata.Language,
            metadata.Properties);
        asset.SourcePath = sourcePath;
        asset.SourceCode = File.ReadAllText(sourcePath);
        return asset;
    }

    private static AssetMetadata ReadMetadata(string metadataPath)
    {
        AssetMetadata metadata = JsonSerializer.Deserialize<AssetMetadata>(File.ReadAllText(metadataPath))
            ?? throw new InvalidDataException($"Shader asset metadata '{metadataPath}' is empty.");
        if (string.IsNullOrWhiteSpace(metadata.Name))
            throw new InvalidDataException($"Shader asset metadata '{metadataPath}' has no name.");

        return metadata;
    }

    private string ResolveWriteSourcePath(ShaderAsset asset) =>
        string.IsNullOrWhiteSpace(asset.SourcePath)
            ? GetDefaultSourcePath(asset)
            : Path.GetFullPath(asset.SourcePath);

    private string ResolveReadSourcePath(AssetMetadata metadata) =>
        string.IsNullOrWhiteSpace(metadata.SourcePath)
            ? Path.Combine(directoryPath, metadata.Id.ToString(CultureInfo.InvariantCulture) + ".slang")
            : Path.GetFullPath(metadata.SourcePath);

    private bool IsInsideRepositoryDirectory(string path)
    {
        string repoRoot = directoryPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                          Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(repoRoot, StringComparison.OrdinalIgnoreCase);
    }

    private string GetMetadataPath(int id) =>
        Path.Combine(directoryPath, id.ToString(CultureInfo.InvariantCulture) + ".json");

    private string GetDefaultSourcePath(ShaderAsset asset) =>
        Path.Combine(directoryPath, asset.Id.ToString(CultureInfo.InvariantCulture) + asset.GetSourceExtension());

    private sealed record AssetMetadata(
        int Id,
        string Name,
        string Kind,
        ShaderLanguage Language,
        string? SourcePath = null,
        Dictionary<string, JsonElement>? Properties = null)
    {
        public static AssetMetadata FromAsset(ShaderAsset asset, string sourcePath) => new(
            asset.Id,
            asset.Name,
            asset.Kind,
            asset.Language,
            sourcePath,
            asset.GetMetadataProperties().ToDictionary(
                pair => pair.Key,
                pair => JsonSerializer.SerializeToElement(pair.Value)));
    }
}
