using System.Numerics;
using System.Text.Json;
using mixer;

public sealed class MixerShadeProject
{
    public int Version { get; set; } = 1;
    public string VertexSource { get; set; } = string.Empty;
    public string FragmentSource { get; set; } = string.Empty;
    public string VertexPath { get; set; } = string.Empty;
    public string FragmentPath { get; set; } = string.Empty;
    public string CustomObjectPath { get; set; } = string.Empty;
    public string PipelineName { get; set; } = string.Empty;
    public bool PipelineSelected { get; set; }
    public int SelectedObject { get; set; }
    public int ActiveShaderStage { get; set; }
    public int ActiveSceneTab { get; set; }
    public bool CustomPipelineReady { get; set; }
    public bool LogPanelOpen { get; set; }
    public MixerShadeLayout Layout { get; set; } = new();
    public Vector3 CameraPosition { get; set; }
    public Vector3 CameraTarget { get; set; }
    public Vector3 CameraUp { get; set; }
    public List<MixerShadeSceneObject>? SceneObjects { get; set; } = [];
}

public sealed class MixerShadeLayout
{
    public float PipelineWidth { get; set; }
    public float PipelineHeight { get; set; }
    public float CodeWidth { get; set; }
}

public sealed class MixerShadeSceneObject
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public Vector3 Position { get; set; }
    public Vector3 Rotation { get; set; }
    public Vector3 Scale { get; set; } = Vector3.One;
}

public static class ProjectStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        IncludeFields = true,
        WriteIndented = true
    };

    public static string DefaultProjectPath =>
        Path.Combine(AppContext.BaseDirectory, "MixerShade.project.json");

    public static void Save(string path, Window window)
    {
        string fullPath = GetProjectPath(path);
        MixerShadeProject project = EditorUI.CaptureProjectState();
        int cameraResult = window.GetCamera(out Vector3 cameraPosition, out Vector3 cameraTarget, out Vector3 cameraUp);
        if (cameraResult != 0)
            throw new InvalidOperationException($"Could not read camera state (error {cameraResult}).");
        project.CameraPosition = cameraPosition;
        project.CameraTarget = cameraTarget;
        project.CameraUp = cameraUp;

        string json = JsonSerializer.Serialize(project, JsonOptions);
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(fullPath, json);
    }

    public static void Load(string path, Engine engine, Window window)
    {
        string fullPath = GetProjectPath(path);
        string json = File.ReadAllText(fullPath);
        MixerShadeProject project = JsonSerializer.Deserialize<MixerShadeProject>(json, JsonOptions)
            ?? throw new InvalidDataException("The project file is empty or invalid.");
        if (project.Version != 1)
            throw new InvalidDataException($"Unsupported project version: {project.Version}.");

        ValidateCamera(project);
        EditorUI.RestoreProjectState(project, engine, window);

        int positionResult = window.SetCameraPosition(project.CameraPosition);
        int targetResult = window.SetCameraTarget(project.CameraTarget);
        int upResult = window.SetCameraUp(project.CameraUp);
        if (positionResult != 0 || targetResult != 0 || upResult != 0)
        {
            throw new InvalidOperationException(
                $"Could not restore camera (position error {positionResult}, target error {targetResult}, up error {upResult}).");
        }

    }

    private static string GetProjectPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Path.GetFullPath(path);
    }

    private static void ValidateCamera(MixerShadeProject project)
    {
        if (!IsFinite(project.CameraPosition) ||
            !IsFinite(project.CameraTarget) ||
            !IsFinite(project.CameraUp) ||
            Vector3.DistanceSquared(project.CameraPosition, project.CameraTarget) <= 0.000001f ||
            project.CameraUp.LengthSquared() <= 0.000001f)
        {
            throw new InvalidDataException("The project contains an invalid camera state.");
        }
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
}
