using Slangc.NET;

public enum ShaderStage
{
    Vertex,
    Fragment,
    Compute,
    Geometry,
    Mesh
}

public sealed record ShaderEntryPoint(string Name, ShaderStage Stage);

public sealed class SlangShaderProgram
{
    private readonly ShaderEntryPoint[] entryPoints;

    public string SourceCode { get; }

    public SlangShaderProgram(string sourceCode, params ShaderEntryPoint[] entryPoints)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceCode);
        ArgumentNullException.ThrowIfNull(entryPoints);
        if (entryPoints.Length == 0)
            throw new ArgumentException("At least one shader entry point is required.", nameof(entryPoints));

        foreach (ShaderEntryPoint entryPoint in entryPoints)
        {
            ArgumentNullException.ThrowIfNull(entryPoint);
            ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint.Name);
            _ = GetStageArgument(entryPoint.Stage);
        }

        SourceCode = sourceCode;
        this.entryPoints = [.. entryPoints];
    }

    public byte[] Compile()
    {
        string sourcePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.slang");

        try
        {
            File.WriteAllText(sourcePath, SourceCode);
            List<string> arguments = [sourcePath, "-target", "spirv", "-fvk-use-entrypoint-name"];

            foreach (ShaderEntryPoint entryPoint in entryPoints)
            {
                arguments.Add("-entry");
                arguments.Add(entryPoint.Name);
                arguments.Add("-stage");
                arguments.Add(GetStageArgument(entryPoint.Stage));
            }

            try
            {
                return SlangCompiler.Compile(arguments.ToArray());
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                throw new SlangCompilationException(exception.Message, exception);
            }
        }
        finally
        {
            File.Delete(sourcePath);
        }
    }

    private static string GetStageArgument(ShaderStage stage) => stage switch
    {
        ShaderStage.Vertex => "vertex",
        ShaderStage.Fragment => "fragment",
        ShaderStage.Compute => "compute",
        _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null)
    };
}

public sealed class SlangCompilationException : Exception
{
    public SlangCompilationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
