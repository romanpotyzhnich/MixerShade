using System.Text;
using Xunit;

namespace MixerShade.Tests;

public sealed class SlangShaderProgramTests
{
    private const uint SpirvMagicNumber = 0x07230203u;

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new SlangShaderProgram("   ", new ShaderEntryPoint("vertMain", ShaderStage.Vertex)));

        Assert.Throws<ArgumentException>(() =>
            new SlangShaderProgram("void main() {}"));

        Assert.ThrowsAny<ArgumentException>(() =>
            new SlangShaderProgram("void main() {}", new ShaderEntryPoint(" ", ShaderStage.Vertex)));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlangShaderProgram("void main() {}", new ShaderEntryPoint("geomMain", ShaderStage.Geometry)));
    }

    [Fact]
    public void Compile_SingleVertexStagePreservesEntryPointName()
    {
        string source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "main_shaders", "vertex.slang"));
        SlangShaderProgram program = new(source, new ShaderEntryPoint("vertMain", ShaderStage.Vertex));

        byte[] spirv = program.Compile();

        Assert.Equal(SpirvMagicNumber, BitConverter.ToUInt32(spirv, 0));
        Assert.Contains("vertMain", Encoding.ASCII.GetString(spirv));
    }

    [Fact]
    public void Compile_CombinedVertexAndFragmentStagesProducesSpirvWithBothEntryPoints()
    {
        string source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "main_shaders", "shader.slang"));
        SlangShaderProgram program = new(
            source,
            new ShaderEntryPoint("vertMain", ShaderStage.Vertex),
            new ShaderEntryPoint("fragMain", ShaderStage.Fragment));

        byte[] spirv = program.Compile();
        string ascii = Encoding.ASCII.GetString(spirv);

        Assert.Equal(SpirvMagicNumber, BitConverter.ToUInt32(spirv, 0));
        Assert.Contains("vertMain", ascii);
        Assert.Contains("fragMain", ascii);
    }

    [Fact]
    public void Compile_ThrowsSlangCompilationExceptionOnInvalidCode()
    {
        SlangShaderProgram program = new(
            "this is not valid slang syntax;",
            new ShaderEntryPoint("fragMain", ShaderStage.Fragment));

        Assert.Throws<SlangCompilationException>(() => program.Compile());
    }
}
