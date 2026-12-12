using Xunit;

namespace MixerShade.Tests;

public sealed class ShaderAssetRepositoryTests : IDisposable
{
    private readonly string repoDirectory;
    private readonly string externalDirectory;
    private readonly ShaderAssetRepository repository;

    public ShaderAssetRepositoryTests()
    {
        string root = Path.Combine(Path.GetTempPath(), $"MixerShadeRepoTests_{Guid.NewGuid():N}");
        repoDirectory = Path.Combine(root, "repo");
        externalDirectory = Path.Combine(root, "external");
        Directory.CreateDirectory(repoDirectory);
        Directory.CreateDirectory(externalDirectory);
        repository = new ShaderAssetRepository(repoDirectory);
    }

    public void Dispose()
    {
        string? root = Path.GetDirectoryName(repoDirectory);
        if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void AddAndGetById_RoundTripsVertexAndFragmentAssets()
    {
        VertexShader vert = new(1, "vert_main", attributeCount: 3)
        {
            SourceCode = "// vert"
        };
        FragmentShader frag = new(2, "frag_main")
        {
            SourceCode = "// frag"
        };

        repository.Add(vert);
        repository.Add(frag);

        ShaderAsset? loadedVert = repository.GetById(1);
        ShaderAsset? loadedFrag = repository.GetById(2);

        VertexShader typedVert = Assert.IsType<VertexShader>(loadedVert);
        Assert.Equal("vert_main", typedVert.Name);
        Assert.Equal(3, typedVert.AttributeCount);
        Assert.Equal("// vert", typedVert.SourceCode);

        FragmentShader typedFrag = Assert.IsType<FragmentShader>(loadedFrag);
        Assert.Equal("frag_main", typedFrag.Name);
        Assert.Equal("// frag", typedFrag.SourceCode);
    }

    [Fact]
    public void GetAll_ReturnsAssetsOrderedById()
    {
        repository.Add(new FragmentShader(10, "second") { SourceCode = "// 10" });
        repository.Add(new VertexShader(3, "first", 4) { SourceCode = "// 3" });

        IReadOnlyList<ShaderAsset> all = repository.GetAll();

        Assert.Equal(2, all.Count);
        Assert.Equal(3, all[0].Id);
        Assert.Equal(10, all[1].Id);
    }

    [Fact]
    public void Add_ThrowsWhenDuplicateIdExists()
    {
        repository.Add(new FragmentShader(1, "frag") { SourceCode = "// v1" });

        Assert.Throws<InvalidOperationException>(() =>
            repository.Add(new FragmentShader(1, "frag_dup") { SourceCode = "// v2" }));
    }

    [Fact]
    public void Update_PersistsModifiedPropertiesAndSource()
    {
        VertexShader vert = new(5, "v", attributeCount: 2) { SourceCode = "// old" };
        repository.Add(vert);

        vert.AttributeCount = 6;
        vert.SourceCode = "// new";
        repository.Update(vert);

        VertexShader updated = Assert.IsType<VertexShader>(repository.GetById(5));
        Assert.Equal(6, updated.AttributeCount);
        Assert.Equal("// new", updated.SourceCode);
    }

    [Fact]
    public void Update_ThrowsWhenAssetDoesNotExist()
    {
        Assert.Throws<KeyNotFoundException>(() =>
            repository.Update(new FragmentShader(99, "missing") { SourceCode = "//" }));
    }

    [Fact]
    public void Save_PersistsCustomSourcePathAndDeleteDoesNotDeleteExternalFile()
    {
        string externalFile = Path.Combine(externalDirectory, "custom.slang");
        FragmentShader frag = new(4, "custom")
        {
            SourcePath = externalFile,
            SourceCode = "// external shader"
        };

        repository.Save(frag);

        Assert.True(File.Exists(externalFile));
        Assert.Equal("// external shader", File.ReadAllText(externalFile));

        ShaderAsset? reloaded = repository.GetById(4);
        Assert.NotNull(reloaded);
        Assert.Equal(Path.GetFullPath(externalFile), reloaded!.SourcePath);

        repository.Delete(4);
        Assert.Null(repository.GetById(4));
        Assert.True(File.Exists(externalFile));
    }

    [Fact]
    public void Delete_RemovesRepoManagedMetadataAndSource()
    {
        repository.Add(new FragmentShader(12, "managed") { SourceCode = "// managed" });
        string expectedJson = Path.Combine(repoDirectory, "12.json");
        string expectedSlang = Path.Combine(repoDirectory, "12.slang");

        Assert.True(File.Exists(expectedJson));
        Assert.True(File.Exists(expectedSlang));

        repository.Delete(12);

        Assert.False(File.Exists(expectedJson));
        Assert.False(File.Exists(expectedSlang));
    }

    [Fact]
    public void Delete_ThrowsWhenIdDoesNotExist()
    {
        Assert.Throws<KeyNotFoundException>(() => repository.Delete(404));
    }

    [Fact]
    public void GetById_ThrowsWhenMetadataHasUnsupportedKind()
    {
        File.WriteAllText(
            Path.Combine(repoDirectory, "77.json"),
            """
            {
              "Id": 77,
              "Name": "unknown",
              "Kind": "UnknownKind",
              "Language": 0
            }
            """);
        File.WriteAllText(Path.Combine(repoDirectory, "77.slang"), "// source");

        Assert.Throws<InvalidDataException>(() => repository.GetById(77));
    }
}
