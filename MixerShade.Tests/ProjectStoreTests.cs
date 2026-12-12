using System.Numerics;
using System.Text.Json;
using Xunit;

namespace MixerShade.Tests;

public sealed class ProjectStoreTests : IDisposable
{
    private readonly string tempDirectory;

    public ProjectStoreTests()
    {
        tempDirectory = Path.Combine(Path.GetTempPath(), $"MixerShadeProjectTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempDirectory))
            Directory.Delete(tempDirectory, recursive: true);
    }

    [Fact]
    public void DefaultProjectPath_TargetsApplicationBaseDirectory()
    {
        Assert.Equal(
            Path.Combine(AppContext.BaseDirectory, "MixerShade.project.json"),
            ProjectStore.DefaultProjectPath);
    }

    [Fact]
    public void Load_ThrowsOnBlankPathOrMissingFile()
    {
        Assert.ThrowsAny<ArgumentException>(() => ProjectStore.Load("  ", null!, null!));
        Assert.Throws<FileNotFoundException>(() =>
            ProjectStore.Load(Path.Combine(tempDirectory, "missing.json"), null!, null!));
    }

    [Fact]
    public void Load_ThrowsOnUnsupportedProjectVersion()
    {
        string path = WriteProjectFile(new MixerShadeProject
        {
            Version = 99,
            CameraPosition = new Vector3(1f, 0f, 0f),
            CameraTarget = Vector3.Zero,
            CameraUp = Vector3.UnitZ
        });

        Assert.Throws<InvalidDataException>(() => ProjectStore.Load(path, null!, null!));
    }

    [Fact]
    public void Load_ThrowsWhenCameraPositionEqualsTarget()
    {
        string path = WriteProjectFile(new MixerShadeProject
        {
            Version = 1,
            CameraPosition = new Vector3(1f, 2f, 3f),
            CameraTarget = new Vector3(1f, 2f, 3f),
            CameraUp = Vector3.UnitZ
        });

        Assert.Throws<InvalidDataException>(() => ProjectStore.Load(path, null!, null!));
    }

    [Fact]
    public void Load_ThrowsWhenCameraUpIsZero()
    {
        string path = WriteProjectFile(new MixerShadeProject
        {
            Version = 1,
            CameraPosition = new Vector3(1f, 0f, 0f),
            CameraTarget = Vector3.Zero,
            CameraUp = Vector3.Zero
        });

        Assert.Throws<InvalidDataException>(() => ProjectStore.Load(path, null!, null!));
    }

    [Fact]
    public void Load_ThrowsOnNullJsonPayload()
    {
        string path = Path.Combine(tempDirectory, "null.json");
        File.WriteAllText(path, "null");

        Assert.Throws<InvalidDataException>(() => ProjectStore.Load(path, null!, null!));
    }

    private string WriteProjectFile(MixerShadeProject project)
    {
        string path = Path.Combine(tempDirectory, $"{Guid.NewGuid():N}.json");
        string json = JsonSerializer.Serialize(project, new JsonSerializerOptions { IncludeFields = true });
        File.WriteAllText(path, json);
        return path;
    }
}
