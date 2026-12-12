using System;
using System.Security;
using System.Text;
using System.Text.Json;
using mixer;
using MixerGLDotNet.lib;
using MixerGLDotNet.lib.mixer;

static public class MainMenuBarUI
{
    static public bool Active { get; set; }

    static private float windowHeight;
    static private float windowWidth;
    static private readonly byte[] projectPathBuffer = new byte[4096];
    static private bool projectPathInitialized;
    static private string? currentProjectPath;
    static private string? pendingOverwritePath;
    private const string OverwriteWindowTitle = "Confirm project overwrite";

    static private float getNormalizedScale()
    {
        return Math.Min(windowWidth / 1080f, windowHeight / 1920f);
    }

    static private float getNormalizedValue(float value)
    {
        return value * getNormalizedScale();
    }

    static public void render(Engine engine, Window window)
    {
        if(!ImGui.BeginMainMenuBar())
        {
            RenderOverwriteConfirmation(window);
            return;
        }

        windowHeight = ImGui.GetWindowHeight();
        windowWidth = ImGui.GetWindowWidth();

        if(ImGui.BeginMenu("File"))
        {
            EnsureProjectPathInitialized();
            ImGui.InputText("Project file", projectPathBuffer, (uint)projectPathBuffer.Length, (MixerImGuiInputTextFlags)0);
            if (ImGui.MenuItem("Save Project"))
                SaveProject(window);
            if (ImGui.MenuItem("Load Project"))
                LoadProject(engine, window);
            ImGui.EndMenu();
        }
        
        if(ImGui.BeginMenu("Project"))
        {
            if(ImGui.BeginMenu("Create"))
            {
                if(ImGui.Button("Shader Pass", 100f, 20f))
                {}
                if(ImGui.Button("Compute Pass", 100f, 20f))
                {}

                ImGui.EndMenu();
            }
            ImGui.EndMenu();
        }

        if(ImGui.BeginMenu("Window"))
        {
            if (ImGui.MenuItem(AppLogger.PanelOpen ? "Hide Log" : "Show Log"))
                AppLogger.PanelOpen = !AppLogger.PanelOpen;
            ImGui.EndMenu();
        }

        if(ImGui.BeginMenu("Help"))
        {
            ImGui.EndMenu();
        }

        ImGui.EndMainMenuBar();
        RenderOverwriteConfirmation(window);
    }

    static private void EnsureProjectPathInitialized()
    {
        if (projectPathInitialized)
            return;

        byte[] pathBytes = Encoding.UTF8.GetBytes(ProjectStore.DefaultProjectPath);
        Array.Copy(pathBytes, projectPathBuffer, pathBytes.Length);
        projectPathInitialized = true;
    }

    static private string GetProjectPath()
    {
        int length = Array.IndexOf(projectPathBuffer, (byte)0);
        if (length < 0)
            length = projectPathBuffer.Length;
        return Encoding.UTF8.GetString(projectPathBuffer, 0, length).Trim();
    }

    static private void SaveProject(Window window)
    {
        pendingOverwritePath = null;
        try
        {
            string path = Path.GetFullPath(GetProjectPath());
            if (File.Exists(path) && !IsCurrentProject(path))
            {
                pendingOverwritePath = path;
                return;
            }

            SaveProjectToPath(path, window);
        }
        catch (Exception exception) when (IsProjectOperationException(exception))
        {
            EditorUI.ReportStatus($"Project save failed: {exception.Message}", LogLevel.Error);
        }
    }

    static private void RenderOverwriteConfirmation(Window window)
    {
        if (pendingOverwritePath is null)
            return;

        ImGui.SetNextWindowSize(420f, 130f, 0);
        bool visible = ImGui.Begin(OverwriteWindowTitle);
        if (visible)
        {
            ImGui.Text($"A project already exists at:\n{pendingOverwritePath}");
            ImGui.Text("Do you want to overwrite it?");
            if (ImGui.Button("Overwrite", 100f, 26f))
            {
                string path = pendingOverwritePath;
                pendingOverwritePath = null;
                try
                {
                    SaveProjectToPath(path, window);
                }
                catch (Exception exception) when (IsProjectOperationException(exception))
                {
                    EditorUI.ReportStatus($"Project save failed: {exception.Message}", LogLevel.Error);
                }
            }

            ImGui.SameLine();
            if (ImGui.Button("Cancel", 100f, 26f))
            {
                pendingOverwritePath = null;
            }
        }
        ImGui.End();
    }

    static private void SaveProjectToPath(string path, Window window)
    {
        ProjectStore.Save(path, window);
        currentProjectPath = path;
        EditorUI.ReportStatus($"Project saved: {path}", LogLevel.Info);
    }

    static private void LoadProject(Engine engine, Window window)
    {
        try
        {
            string path = Path.GetFullPath(GetProjectPath());
            ProjectStore.Load(path, engine, window);
            currentProjectPath = path;
            pendingOverwritePath = null;
        }
        catch (Exception exception) when (IsProjectOperationException(exception))
        {
            EditorUI.ReportStatus($"Project load failed: {exception.Message}", LogLevel.Error);
        }
    }

    static private bool IsCurrentProject(string path) =>
        currentProjectPath is not null &&
        string.Equals(path, currentProjectPath, StringComparison.OrdinalIgnoreCase);

    static private bool IsProjectOperationException(Exception exception) =>
        exception is IOException
            or UnauthorizedAccessException
            or ArgumentException
            or InvalidOperationException
            or InvalidDataException
            or NotSupportedException
            or JsonException
            or SecurityException;
}