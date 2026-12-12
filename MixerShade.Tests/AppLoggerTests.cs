using System.Numerics;
using Xunit;

namespace MixerShade.Tests;

[CollectionDefinition("StaticState", DisableParallelization = true)]
public sealed class StaticStateCollection;

[Collection("StaticState")]
public sealed class AppLoggerTests : IDisposable
{
    private readonly string tempDirectory;

    public AppLoggerTests()
    {
        tempDirectory = Path.Combine(Path.GetTempPath(), $"MixerShadeLoggerTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempDirectory))
            Directory.Delete(tempDirectory, recursive: true);
    }

    [Fact]
    public void InitializeAndWrite_RecordsInfoWarningErrorAndStatusEntries()
    {
        AppLogger.Initialize(tempDirectory);
        AppLogger.Info("Engine ready");
        AppLogger.Warning("Fallback active");
        AppLogger.Error("Pipeline crashed");
        AppLogger.LogStatus("Saved shader cleanly.");
        AppLogger.LogStatus("Shader compilation failed: syntax error");

        string logFile = Path.Combine(tempDirectory, "logs", "MixerShade.log");
        Assert.True(File.Exists(logFile));

        string content = File.ReadAllText(logFile);
        Assert.Contains("[INFO] Engine ready", content);
        Assert.Contains("[WARNING] Fallback active", content);
        Assert.Contains("[ERROR] Pipeline crashed", content);
        Assert.Contains("[INFO] Saved shader cleanly.", content);
        Assert.Contains("[ERROR] Shader compilation failed: syntax error", content);
    }

    [Fact]
    public void EditorUI_IsPointerOverSceneViewport_ReturnsFalseWhenViewportUninitialized()
    {
        Assert.False(EditorUI.IsPointerOverSceneViewport(new Vector2(100f, 100f)));
    }
}
