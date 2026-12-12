using System.Text.Json;
using Xunit;

namespace MixerShade.Tests;

public sealed class ShaderAssetTests : IDisposable
{
    private const uint SpirvMagicNumber = 0x07230203u;
    private readonly string tempDirectory;

    public ShaderAssetTests()
    {
        tempDirectory = Path.Combine(Path.GetTempPath(), $"MixerShadeAssetTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempDirectory))
            Directory.Delete(tempDirectory, recursive: true);
    }

    [Fact]
    public void VertexShader_DescribesItsOwnKindEntryPointAndMetadata()
    {
        ShaderAsset asset = new VertexShader(7, "main_vert", attributeCount: 4);

        Assert.Equal("Vertex", asset.Kind);
        Assert.Equal(new ShaderEntryPoint("vertMain", ShaderStage.Vertex), asset.EntryPoint);
        Assert.Equal(".slang", asset.GetSourceExtension());
        Assert.Equal("[7] main_vert", asset.ToString());

        IReadOnlyDictionary<string, object?> metadata = asset.GetMetadataProperties();
        Assert.Equal(4, metadata[nameof(VertexShader.AttributeCount)]);
    }

    [Fact]
    public void FragmentShader_DescribesItsOwnKindAndEntryPoint()
    {
        ShaderAsset asset = new FragmentShader(9, "main_frag");

        Assert.Equal("Fragment", asset.Kind);
        Assert.Equal(new ShaderEntryPoint("fragMain", ShaderStage.Fragment), asset.EntryPoint);
        Assert.Equal(".slang", asset.GetSourceExtension());
        Assert.Empty(asset.GetMetadataProperties());
    }

    [Fact]
    public void CreateFromMetadata_ReconstructsVertexAndFragmentShaders()
    {
        Dictionary<string, JsonElement> vertexProps = new()
        {
            [nameof(VertexShader.AttributeCount)] = JsonSerializer.SerializeToElement(5)
        };

        ShaderAsset vert = ShaderAsset.CreateFromMetadata("Vertex", 1, "vert", ShaderLanguage.Slang, vertexProps);
        ShaderAsset frag = ShaderAsset.CreateFromMetadata("Fragment", 2, "frag", ShaderLanguage.Slang);

        VertexShader typedVert = Assert.IsType<VertexShader>(vert);
        Assert.Equal(5, typedVert.AttributeCount);
        Assert.IsType<FragmentShader>(frag);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ComputeUnknown")]
    public void CreateFromMetadata_ThrowsForUnsupportedKind(string kind)
    {
        Assert.Throws<InvalidDataException>(() =>
            ShaderAsset.CreateFromMetadata(kind, 1, "bad", ShaderLanguage.Slang));
    }

    [Fact]
    public void CreateFromMetadata_ThrowsWhenVertexAttributeCountMissing()
    {
        Assert.Throws<InvalidDataException>(() =>
            ShaderAsset.CreateFromMetadata("Vertex", 1, "vert", ShaderLanguage.Slang));
    }

    [Fact]
    public void Compile_PolymorphicallyCompilesMainVertexAndFragmentShadersToSpirv()
    {
        string shaderDir = Path.Combine(AppContext.BaseDirectory, "main_shaders");
        ShaderAsset[] assets =
        [
            new VertexShader(1, "vertex", 3)
            {
                SourceCode = File.ReadAllText(Path.Combine(shaderDir, "vertex.slang"))
            },
            new FragmentShader(2, "fragment")
            {
                SourceCode = File.ReadAllText(Path.Combine(shaderDir, "fragment.slang"))
            }
        ];

        foreach (ShaderAsset asset in assets)
        {
            byte[] spirv = asset.Compile();
            Assert.True(spirv.Length >= 20);
            Assert.Equal(SpirvMagicNumber, BitConverter.ToUInt32(spirv, 0));
        }
    }

    [Fact]
    public void Compile_FragmentShaderWithSharedVertexSourceResolvesVsOutputAndPushConstants()
    {
        string shaderDir = Path.Combine(AppContext.BaseDirectory, "main_shaders");
        string vertexSource = File.ReadAllText(Path.Combine(shaderDir, "vertex.slang"));

        ShaderAsset fragment = new FragmentShader(2, "raymarch")
        {
            SharedSource = vertexSource,
            SourceCode = """
                [shader("fragment")]
                float4 fragMain(VSOutput vertIn) : SV_TARGET {
                    float2 localPos = vertIn.pos.xy - pc.viewportOrigin;
                    float2 u = float2(localPos.x, pc.resolution.y - localPos.y);
                    float t = pc.time;
                    float3 d = normalize(float3(2.0 * u - pc.resolution.xy, pc.resolution.y));
                    return float4(d.xy * sin(t), 0.5, 1.0);
                }
                """
        };

        byte[] spirv = fragment.Compile();
        Assert.True(spirv.Length >= 20);
        Assert.Equal(SpirvMagicNumber, BitConverter.ToUInt32(spirv, 0));
    }

    [Fact]
    public void Compile_ThrowsWhenSourceCodeIsEmpty()
    {
        ShaderAsset asset = new FragmentShader(1, "empty");

        Assert.Throws<InvalidOperationException>(() => asset.Compile());
    }

    [Fact]
    public void Export_WritesValidSpirvBinaryToDisk()
    {
        string shaderDir = Path.Combine(AppContext.BaseDirectory, "main_shaders");
        ShaderAsset asset = new FragmentShader(2, "fragment")
        {
            SourceCode = File.ReadAllText(Path.Combine(shaderDir, "fragment.slang"))
        };
        IExportable exportable = asset;

        string ext = exportable.GetFileExtension(ExportTarget.SPIRV);
        Assert.Equal(".spv", ext);

        string outputPath = Path.Combine(tempDirectory, "nested", "fragment" + ext);
        string writtenPath = exportable.Export(ExportTarget.SPIRV, outputPath);

        Assert.Equal(Path.GetFullPath(outputPath), writtenPath);
        Assert.True(File.Exists(writtenPath));
        byte[] diskBytes = File.ReadAllBytes(writtenPath);
        Assert.Equal(asset.Compile(), diskBytes);
        Assert.Equal(SpirvMagicNumber, BitConverter.ToUInt32(diskBytes, 0));
    }

    [Fact]
    public void Export_ThrowsOnInvalidOutputPath()
    {
        IExportable exportable = new VertexShader(1, "v");

        Assert.ThrowsAny<ArgumentException>(() => exportable.Export(ExportTarget.SPIRV, "  "));
    }
}
