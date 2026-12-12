using System.Numerics;
using System.Text;
using MixerGLDotNet.lib;
using MixerGLDotNet.lib.mixer;
using mixer;

public static class EditorUI
{
    private const int SourceBufferSize = 1024 * 1024;
    private const int PathBufferSize = 4096;
    private const int ThemeColorCount = 25;
    private const int ThemeStyleVarCount = 8;
    private const uint TabItemSetSelected = 1u << 1;
    private const int VertexAssetId = 1;
    private const int FragmentAssetId = 2;

    private static readonly string defaultShaderDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "MixerShade",
        "Shaders");
    private static readonly byte[] vertexSourceBuffer = new byte[SourceBufferSize];
    private static readonly byte[] fragmentSourceBuffer = new byte[SourceBufferSize];
    private static readonly byte[] vertexPathBuffer = new byte[PathBufferSize];
    private static readonly byte[] fragmentPathBuffer = new byte[PathBufferSize];
    private static readonly byte[] customObjectPathBuffer = new byte[PathBufferSize];
    private static readonly List<SceneObjectEntry> sceneObjects = [];

    private static ShaderAssetRepository shaderRepository = new(defaultShaderDirectory);
    private static VertexShader vertexAsset = new(VertexAssetId, "vertex", 3);
    private static FragmentShader fragmentAsset = new(FragmentAssetId, "fragment");

    private static string vertexTemplate = string.Empty;
    private static string fragmentTemplate = string.Empty;
    private static string statusMessage = "Scene uses the built-in pipeline; Preview uses the custom pipeline.";
    private static void SetStatus(string message, LogLevel level = LogLevel.Info)
    {
        if (statusMessage == message)
            return;

        statusMessage = message;
        AppLogger.LogStatus(message, level);
    }
    private static bool initialized;
    private static int selectedObject;
    private static bool pipelineSelected = true;
    private static int activeSceneTab;
    private static bool restoreSceneTabSelection;
    private static readonly byte[] pipelineNameBuffer = new byte[128];
    private static int activeShaderStage;
    private static bool restoreShaderTabSelection;
    private static uint customPipelineIndex = Window.AppendGraphicsPipeline;
    private static bool customPipelineReady;
    private static bool applyLayoutImmediately;
    private static EditorLayout currentLayout;
    private static float pipelineWidth;
    private static float pipelineHeight;
    private static float codeWidth;
    private static Vector2 sceneViewportPosition;
    private static Vector2 sceneViewportSize;

    private readonly record struct EditorLayout(
        float LeftWidth,
        float PipelineHeight,
        float PropertiesY,
        float PropertiesHeight,
        float CodeX,
        float CodeWidth,
        float SceneX,
        float SceneWidth,
        float MainTop,
        float MainHeight)
    {
        private const float Margin = 8f;
        private const float Gap = 10f;

        public static EditorLayout Create(
            float windowWidth,
            float windowHeight,
            float pipelineWidth,
            float pipelineHeight,
            float codeWidth)
        {
            const float mainTop = 38f;
            float availableWidth = Math.Max(0f, windowWidth - Margin * 2f);
            float mainHeight = Math.Max(0f, windowHeight - mainTop - Margin);
            float maxLeftWidth = Math.Max(0f, availableWidth - Gap * 2f);
            float leftWidth = pipelineWidth > 0f
                ? Math.Min(pipelineWidth, maxLeftWidth)
                : Math.Min(availableWidth * 0.35f, Math.Clamp(availableWidth * 0.17f, 220f, 360f));
            float maxPipelineHeight = Math.Max(0f, mainHeight - Gap);
            float actualPipelineHeight = pipelineHeight > 0f
                ? Math.Min(pipelineHeight, maxPipelineHeight)
                : Math.Max(0f, mainHeight - Math.Min(450f, mainHeight * 0.38f) - Gap);
            float contentWidth = Math.Max(0f, availableWidth - leftWidth - Gap * 2f);
            float actualCodeWidth = codeWidth > 0f
                ? Math.Min(codeWidth, contentWidth)
                : contentWidth * 0.54f;
            float sceneWidth = Math.Max(0f, contentWidth - actualCodeWidth);
            float sceneX = Margin + leftWidth + Gap;
            float actualCodeX = sceneX + sceneWidth + Gap;
            float propertiesHeight = Math.Max(0f, mainHeight - actualPipelineHeight - Gap);

            return new EditorLayout(
                leftWidth,
                actualPipelineHeight,
                mainTop + actualPipelineHeight + Gap,
                propertiesHeight,
                actualCodeX,
                actualCodeWidth,
                sceneX,
                sceneWidth,
                mainTop,
                mainHeight);
        }
    }

    private sealed class SceneObjectEntry(MixerObject model, string name, string path)
    {
        public MixerObject Model { get; } = model;
        public string Name { get; } = name;
        public string Path { get; } = path;
    }

    public static bool Active { get; set; }

    public static bool IsPointerOverSceneViewport(Vector2 position) =>
        sceneViewportSize.X > 0f &&
        sceneViewportSize.Y > 0f &&
        position.X >= sceneViewportPosition.X &&
        position.Y >= sceneViewportPosition.Y &&
        position.X < sceneViewportPosition.X + sceneViewportSize.X &&
        position.Y < sceneViewportPosition.Y + sceneViewportSize.Y;

    public static void PushTheme()
    {
        ImGui.PushStyleColor(MixerImGuiCol.Text, 238, 236, 244, 255);
        ImGui.PushStyleColor(MixerImGuiCol.TextDisabled, 151, 142, 194, 255);
        ImGui.PushStyleColor(MixerImGuiCol.WindowBg, 71, 66, 87, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ChildBg, 77, 77, 77, 255);
        ImGui.PushStyleColor(MixerImGuiCol.PopupBg, 71, 66, 87, 245);
        ImGui.PushStyleColor(MixerImGuiCol.Border, 151, 142, 194, 180);
        ImGui.PushStyleColor(MixerImGuiCol.BorderShadow, 35, 32, 45, 255);
        ImGui.PushStyleColor(MixerImGuiCol.FrameBg, 77, 77, 77, 255);
        ImGui.PushStyleColor(MixerImGuiCol.FrameBgHovered, 92, 86, 112, 255);
        ImGui.PushStyleColor(MixerImGuiCol.FrameBgActive, 71, 66, 87, 255);
        ImGui.PushStyleColor(MixerImGuiCol.TitleBg, 71, 66, 87, 255);
        ImGui.PushStyleColor(MixerImGuiCol.TitleBgActive, 77, 77, 77, 255);
        ImGui.PushStyleColor(MixerImGuiCol.TitleBgCollapsed, 71, 66, 87, 255);
        ImGui.PushStyleColor(MixerImGuiCol.MenuBarBg, 71, 66, 87, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ScrollbarBg, 77, 77, 77, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ScrollbarGrab, 151, 142, 194, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ScrollbarGrabHovered, 230, 172, 0, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ScrollbarGrabActive, 255, 188, 20, 255);
        ImGui.PushStyleColor(MixerImGuiCol.CheckMark, 230, 172, 0, 255);
        ImGui.PushStyleColor(MixerImGuiCol.SliderGrab, 230, 172, 0, 255);
        ImGui.PushStyleColor(MixerImGuiCol.SliderGrabActive, 255, 188, 20, 255);
        ImGui.PushStyleColor(MixerImGuiCol.Button, 77, 77, 77, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ButtonHovered, 151, 142, 194, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ButtonActive, 230, 172, 0, 255);
        ImGui.PushStyleColor(MixerImGuiCol.Header, 71, 66, 87, 255);

        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.WindowRounding, 6f);
        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.ChildRounding, 5f);
        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.FrameRounding, 4f);
        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.TabRounding, 5f);
        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.GrabRounding, 4f);
        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.WindowBorderSize, 1f);
        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.FrameBorderSize, 1f);
        ImGui.PushStyleVarFloat(MixerImGuiStyleVar.ScrollbarRounding, 4f);
    }

    public static void PopTheme()
    {
        ImGui.PopStyleVar(ThemeStyleVarCount);
        ImGui.PopStyleColor(ThemeColorCount);
    }

    public static void ReportShaderError(string message)
    {
        SetStatus(message, LogLevel.Error);
    }

    public static void ReportStatus(string message, LogLevel level = LogLevel.Info)
    {
        SetStatus(message, level);
    }

    public static void Initialize(
        string initialVertexSource,
        string initialFragmentSource,
        MixerObject initialObject,
        string initialObjectName,
        string initialObjectPath)
    {
        Initialize(
            new VertexShader(VertexAssetId, "vertex", 3) { SourceCode = initialVertexSource },
            new FragmentShader(FragmentAssetId, "fragment") { SourceCode = initialFragmentSource },
            initialObject,
            initialObjectName,
            initialObjectPath);
    }

    public static void Initialize(
        VertexShader initialVertexShader,
        FragmentShader initialFragmentShader,
        MixerObject initialObject,
        string initialObjectName,
        string initialObjectPath)
    {
        ArgumentNullException.ThrowIfNull(initialVertexShader);
        ArgumentNullException.ThrowIfNull(initialFragmentShader);
        ArgumentNullException.ThrowIfNull(initialObject);
        ArgumentException.ThrowIfNullOrWhiteSpace(initialObjectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(initialObjectPath);

        vertexTemplate = initialVertexShader.SourceCode;
        fragmentTemplate = initialFragmentShader.SourceCode;
        sceneObjects.Clear();
        sceneObjects.Add(new SceneObjectEntry(initialObject, initialObjectName, Path.GetFullPath(initialObjectPath)));
        selectedObject = 0;
        pipelineSelected = true;

        shaderRepository = new ShaderAssetRepository(defaultShaderDirectory);
        string initialVertexPath = string.IsNullOrWhiteSpace(initialVertexShader.SourcePath)
            ? Path.Combine(defaultShaderDirectory, "vertex.slang")
            : Path.GetFullPath(initialVertexShader.SourcePath);
        string initialFragmentPath = string.IsNullOrWhiteSpace(initialFragmentShader.SourcePath)
            ? Path.Combine(defaultShaderDirectory, "fragment.slang")
            : Path.GetFullPath(initialFragmentShader.SourcePath);

        SetBufferText(vertexPathBuffer, initialVertexPath);
        SetBufferText(fragmentPathBuffer, initialFragmentPath);
        SetBufferText(vertexSourceBuffer, vertexTemplate);
        SetBufferText(fragmentSourceBuffer, fragmentTemplate);

        initialVertexShader.SourcePath = initialVertexPath;
        initialFragmentShader.SourcePath = initialFragmentPath;
        vertexAsset = initialVertexShader;
        fragmentAsset = initialFragmentShader;

        SetBufferText(pipelineNameBuffer, "Custom");
        initialized = true;
    }

    public static MixerShadeProject CaptureProjectState()
    {
        if (!initialized)
            throw new InvalidOperationException("The editor has not been initialized.");

        return new MixerShadeProject
        {
            VertexSource = GetBufferText(vertexSourceBuffer),
            FragmentSource = GetBufferText(fragmentSourceBuffer),
            VertexPath = GetBufferText(vertexPathBuffer),
            FragmentPath = GetBufferText(fragmentPathBuffer),
            CustomObjectPath = GetBufferText(customObjectPathBuffer),
            PipelineName = GetBufferText(pipelineNameBuffer),
            PipelineSelected = pipelineSelected,
            SelectedObject = selectedObject,
            ActiveShaderStage = activeShaderStage,
            ActiveSceneTab = activeSceneTab,
            CustomPipelineReady = customPipelineReady,
            LogPanelOpen = AppLogger.PanelOpen,
            Layout = new MixerShadeLayout
            {
                PipelineWidth = pipelineWidth,
                PipelineHeight = pipelineHeight,
                CodeWidth = codeWidth
            },
            SceneObjects = sceneObjects.Select(entry => new MixerShadeSceneObject
            {
                Name = entry.Name,
                Path = entry.Path,
                Position = entry.Model.position,
                Rotation = entry.Model.rotation,
                Scale = entry.Model.scale
            }).ToList()
        };
    }

    public static void RestoreProjectState(MixerShadeProject project, Engine engine, Window window)
    {
        ValidateProjectState(project);
        List<SceneObjectEntry> restoredObjects = [];
        bool committed = false;

        try
        {
            foreach (MixerShadeSceneObject savedObject in project.SceneObjects!)
            {
                string path = Path.GetFullPath(savedObject.Path);
                MixerObject model = new(window, path);
                restoredObjects.Add(new SceneObjectEntry(model, savedObject.Name, path));

                int result = model.SetTransform(savedObject.Position, savedObject.Rotation, savedObject.Scale);
                if (result != 0)
                    throw new InvalidOperationException($"Could not restore {savedObject.Name} transform (error {result}).");
            }

            while (sceneObjects.Count > 0)
            {
                int lastObjectIndex = sceneObjects.Count - 1;
                sceneObjects[lastObjectIndex].Model.Dispose();
                sceneObjects.RemoveAt(lastObjectIndex);
            }

            sceneObjects.AddRange(restoredObjects);
            restoredObjects.Clear();
            SetBufferText(vertexSourceBuffer, project.VertexSource);
            SetBufferText(fragmentSourceBuffer, project.FragmentSource);
            SetBufferText(vertexPathBuffer, project.VertexPath);
            SetBufferText(fragmentPathBuffer, project.FragmentPath);
            SyncShaderAssetsFromBuffers();
            SetBufferText(customObjectPathBuffer, project.CustomObjectPath);
            SetBufferText(pipelineNameBuffer, project.PipelineName);
            pipelineSelected = project.PipelineSelected;
            selectedObject = project.SelectedObject;
            activeShaderStage = project.ActiveShaderStage;
            activeSceneTab = project.ActiveSceneTab;
            restoreShaderTabSelection = true;
            restoreSceneTabSelection = true;
            AppLogger.PanelOpen = project.LogPanelOpen;
            pipelineWidth = project.Layout!.PipelineWidth;
            pipelineHeight = project.Layout.PipelineHeight;
            codeWidth = project.Layout.CodeWidth;
            applyLayoutImmediately = true;
            customPipelineReady = false;

            if (!project.CustomPipelineReady)
            {
                SetStatus("Project loaded.", LogLevel.Info);
            }
            else if (ApplyCustomPipeline(engine, window))
            {
                SetStatus("Project loaded; custom pipeline restored.", LogLevel.Info);
            }

            committed = true;
        }
        finally
        {
            if (!committed)
            {
                foreach (SceneObjectEntry entry in restoredObjects)
                {
                    try
                    {
                        entry.Model.Dispose();
                    }
                    catch (InvalidOperationException exception)
                    {
                        AppLogger.Error($"Could not clean up a project object: {exception.Message}");
                    }
                }
            }
        }
    }

    public static void InitializeCustomPipeline(Engine engine, Window window)
    {
        if (ApplyCustomPipeline(engine, window))
        {
            int result = window.SetActiveGraphicsPipeline(0);
            if (result != 0)
                SetStatus($"Custom pipeline is ready, but the built-in scene pipeline could not be selected (error {result}).", LogLevel.Warning);
            else
                SetStatus("Scene uses the built-in pipeline; Preview uses the custom pipeline.", LogLevel.Info);
        }
    }

    public static void renderEditorUI(Engine engine, Window window)
    {
        sceneViewportSize = Vector2.Zero;
        if (!Active || !initialized)
            return;

        int sizeResult = window.GetSize(out int windowWidth, out int windowHeight);
        if (sizeResult != 0)
        {
            SetStatus($"Could not read window size (error {sizeResult}).", LogLevel.Error);
            return;
        }
        if (windowWidth <= 0 || windowHeight <= 0)
            return;

        currentLayout = EditorLayout.Create(windowWidth, windowHeight, pipelineWidth, pipelineHeight, codeWidth);

        uint sizeCondition = applyLayoutImmediately ? 0u : 4u;
        ImGui.SetNextWindowPos(8f, currentLayout.MainTop, 0);
        ImGui.SetNextWindowSize(currentLayout.LeftWidth, currentLayout.PipelineHeight, sizeCondition);
        ImGui.Begin("Pipeline");
        pipelineWidth = ImGui.GetWindowWidth();
        pipelineHeight = ImGui.GetWindowHeight();
        currentLayout = EditorLayout.Create(windowWidth, windowHeight, pipelineWidth, pipelineHeight, codeWidth);
        float leftContentWidth = Math.Max(0f, currentLayout.LeftWidth - 20f);
        ImGui.PushStyleColor(MixerImGuiCol.Header, 77, 77, 77, 255);
        ImGui.PushStyleColor(MixerImGuiCol.HeaderHovered, 151, 142, 194, 255);
        ImGui.PushStyleColor(MixerImGuiCol.HeaderActive, 230, 172, 0, 255);

        ImGui.Text("Pipelines");
        string pipelineName = GetBufferText(pipelineNameBuffer).Trim();
        string pipelineLabel = string.IsNullOrEmpty(pipelineName) ? "(Unnamed Pipeline)" : pipelineName;
        if (ImGui.Button($"{(pipelineSelected ? "> " : "  ")}{pipelineLabel}##custom-pipeline", leftContentWidth, 22f))
            pipelineSelected = true;
        if (ImGui.BeginPopupContextItem("custom-pipeline-context"))
        {
            RenderAddObjectMenuItems(window);
            ImGui.EndPopup();
        }
        ImGui.Separator();
        ImGui.Text("Objects");
        int objectToRemove = -1;
        int objectCountAtStart = sceneObjects.Count;
        for (int obj = 0; obj < objectCountAtStart; obj++)
        {
            string objectLabel = $"{(!pipelineSelected && selectedObject == obj ? "> " : "  ")}{sceneObjects[obj].Name}##object-{obj}";
            if (ImGui.Button(objectLabel, leftContentWidth, 22f))
            {
                selectedObject = obj;
                pipelineSelected = false;
            }

            if (ImGui.BeginPopupContextItem($"object-context-{obj}"))
            {
                RenderAddObjectMenuItems(window);
                ImGui.Separator();
                if (ImGui.MenuItem("Remove Object"))
                    objectToRemove = obj;
                ImGui.EndPopup();
            }
        }

        ImGui.PopStyleColor(3);
        ImGui.Separator();
        ImGui.Text(statusMessage);
        if (ImGui.BeginPopupContextWindow("pipeline-add-object"))
        {
            RenderAddObjectMenuItems(window);
            ImGui.EndPopup();
        }
        ImGui.End();
        if (objectToRemove >= 0)
            RemoveSceneObject(objectToRemove);

        ImGui.SetNextWindowPos(8f, currentLayout.PropertiesY, 0);
        ImGui.SetNextWindowSize(currentLayout.LeftWidth, currentLayout.PropertiesHeight, sizeCondition);
        ImGui.Begin("Properties");
        if (pipelineSelected)
            RenderPipelineProperties(engine, window);
        else if (selectedObject >= 0 && selectedObject < sceneObjects.Count)
            RenderObjectProperties(sceneObjects[selectedObject]);
        ImGui.End();

        ImGui.SetNextWindowPos(currentLayout.CodeX, currentLayout.MainTop, 0);
        ImGui.SetNextWindowSize(currentLayout.CodeWidth, currentLayout.MainHeight, sizeCondition);
        ImGui.Begin("Code");
        codeWidth = ImGui.GetWindowWidth();
        currentLayout = EditorLayout.Create(windowWidth, windowHeight, pipelineWidth, pipelineHeight, codeWidth);
        if (ImGui.BeginTabBar("ShaderCodeTabs"))
        {
            uint vertexTabFlags = restoreShaderTabSelection && activeShaderStage == 0 ? TabItemSetSelected : 0u;
            if (ImGui.BeginTabItem(
                "Custom (VS)",
                flags: vertexTabFlags))
            {
                activeShaderStage = 0;
                RenderCodeEditor(vertexSourceBuffer, window);
                ImGui.EndTabItem();
            }
            uint fragmentTabFlags = restoreShaderTabSelection && activeShaderStage == 1 ? TabItemSetSelected : 0u;
            if (ImGui.BeginTabItem(
                "Custom (PS)",
                flags: fragmentTabFlags))
            {
                activeShaderStage = 1;
                RenderCodeEditor(fragmentSourceBuffer, window);
                ImGui.EndTabItem();
            }
            ImGui.EndTabBar();
            restoreShaderTabSelection = false;
        }
        ImGui.End();

        ImGui.SetNextWindowPos(currentLayout.SceneX, currentLayout.MainTop, 0);
        ImGui.SetNextWindowSize(currentLayout.SceneWidth, currentLayout.MainHeight, 0);
        ImGui.Begin("Scene", flags: MixerImGuiWindowFlags.NoBackground);
        if (ImGui.BeginTabBar("ScenePreviewTabs"))
        {
            uint sceneTabFlags = restoreSceneTabSelection && activeSceneTab == 0 ? TabItemSetSelected : 0u;
            if (ImGui.BeginTabItem(
                "Scene",
                flags: sceneTabFlags))
            {
                activeSceneTab = 0;
                ImGui.TextColored(230f / 255f, 172f / 255f, 0f, "BUILT-IN SHADERS");
                int result = window.SetActiveGraphicsPipeline(0);
                if (result == 0)
                    SetSceneViewport(window);
                else
                    SetStatus($"Could not select the built-in scene pipeline (error {result}).", LogLevel.Error);
                ImGui.EndTabItem();
            }

            uint previewTabFlags = restoreSceneTabSelection && activeSceneTab == 1 ? TabItemSetSelected : 0u;
            if (ImGui.BeginTabItem(
                "Preview",
                flags: previewTabFlags))
            {
                activeSceneTab = 1;
                ImGui.TextColored(230f / 255f, 172f / 255f, 0f, "CUSTOM SHADERS");
                if (!customPipelineReady)
                {
                    ImGui.Text("Render a custom pipeline to enable this preview.");
                    SetSceneViewport(window, 0f, 0f);
                }
                else
                {
                    int result = window.SetActiveGraphicsPipeline(customPipelineIndex);
                    if (result == 0)
                        SetSceneViewport(window);
                    else
                        SetStatus($"Could not select the custom preview pipeline (error {result}).", LogLevel.Error);
                }
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
            restoreSceneTabSelection = false;
        }
        if (ImGui.BeginPopupContextWindow("scene-add-object"))
        {
            RenderAddObjectMenuItems(window);
            ImGui.EndPopup();
        }
        ImGui.End();
        applyLayoutImmediately = false;
    }

    private static void RenderPipelineProperties(Engine engine, Window window)
    {
        ImGui.TextColored(151f / 255f, 142f / 255f, 194f / 255f, "Pipeline");
        ImGui.InputText("Name", pipelineNameBuffer, (uint)pipelineNameBuffer.Length, (MixerImGuiInputTextFlags)0);
        ImGui.Separator();
        ImGui.TextColored(151f / 255f, 142f / 255f, 194f / 255f, "Custom shaders");
        ImGui.InputText("Vertex path", vertexPathBuffer, (uint)vertexPathBuffer.Length, (MixerImGuiInputTextFlags)0);
        int attributeCount = vertexAsset.AttributeCount;
        if (ImGui.SliderInt("Vertex attributes", ref attributeCount, 1, 8))
            vertexAsset.AttributeCount = attributeCount;
        ImGui.InputText("Fragment path", fragmentPathBuffer, (uint)fragmentPathBuffer.Length, (MixerImGuiInputTextFlags)0);
        ImGui.Separator();
        ImGui.PushStyleColor(MixerImGuiCol.Button, 230, 172, 0, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ButtonHovered, 255, 188, 20, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ButtonActive, 196, 145, 0, 255);
        if (ImGui.Button("Render Custom Pipeline", Math.Max(0f, ImGui.GetContentRegionAvail().X), 30f))
            RenderShaders(engine, window);
        ImGui.PopStyleColor(3);
        ImGui.Text(statusMessage);
    }

    private static void RenderObjectProperties(SceneObjectEntry entry)
    {
        ImGui.TextColored(151f / 255f, 142f / 255f, 194f / 255f, "Object");
        ImGui.Text(entry.Name);
        Vector3 positionValue = entry.Model.position;
        Vector3 rotationDegrees = entry.Model.rotation * (180f / MathF.PI);
        Vector3 scaleValue = entry.Model.scale;
        float[] position = [positionValue.X, positionValue.Y, positionValue.Z];
        float[] rotation = [rotationDegrees.X, rotationDegrees.Y, rotationDegrees.Z];
        float[] scale = [scaleValue.X, scaleValue.Y, scaleValue.Z];
        bool transformChanged = ImGui.InputFloat3("Position", position, "%.3f", 0);
        transformChanged |= ImGui.InputFloat3("Rotation", rotation, "%.3f", 0);
        transformChanged |= ImGui.InputFloat3("Scale", scale, "%.3f", 0);
        if (!transformChanged)
            return;

        Vector3 newPosition = new(position[0], position[1], position[2]);
        Vector3 newRotation = new Vector3(rotation[0], rotation[1], rotation[2]) * (MathF.PI / 180f);
        Vector3 newScale = new(scale[0], scale[1], scale[2]);
        int result = entry.Model.SetTransform(newPosition, newRotation, newScale);
        if (result != 0)
            SetStatus($"Could not update object transform (error {result}).", LogLevel.Error);
    }

    private static void AddPrimitiveObject(Window window, string primitiveName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "test_models", primitiveName + ".obj");
        AddSceneObject(window, path, primitiveName);
    }

    private static void AddCustomObject(Window window, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            SetStatus("Enter the path to an OBJ file first.", LogLevel.Warning);
            return;
        }

        AddSceneObject(window, path);
    }

    private static void RenderAddObjectMenuItems(Window window)
    {
        if (ImGui.MenuItem("Add Quad"))
            AddPrimitiveObject(window, "quad");
        if (ImGui.MenuItem("Add Cube"))
            AddPrimitiveObject(window, "cube");
        ImGui.InputText("OBJ path", customObjectPathBuffer, (uint)customObjectPathBuffer.Length, (MixerImGuiInputTextFlags)0);
        if (ImGui.MenuItem("Import OBJ"))
            AddCustomObject(window, GetBufferText(customObjectPathBuffer));
    }

    private static void RemoveSceneObject(int objectIndex)
    {
        if (objectIndex < 0 || objectIndex >= sceneObjects.Count)
            return;

        string objectName = sceneObjects[objectIndex].Name;
        try
        {
            sceneObjects[objectIndex].Model.Dispose();
            sceneObjects.RemoveAt(objectIndex);
            selectedObject = sceneObjects.Count == 0 ? -1 : Math.Min(objectIndex, sceneObjects.Count - 1);
            if (sceneObjects.Count == 0)
            {
                pipelineSelected = true;
            }
            else
            {
                pipelineSelected = false;
            }
            SetStatus($"Removed {objectName} from the scene.", LogLevel.Info);
        }
        catch (InvalidOperationException exception)
        {
            SetStatus($"Could not remove {objectName}: {exception.Message}", LogLevel.Error);
        }
    }

    private static void AddSceneObject(Window window, string path, string? name = null)
    {
        try
        {
            string fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
            {
                SetStatus($"Object file not found: {fullPath}", LogLevel.Error);
                return;
            }

            var model = new MixerObject(window, fullPath);
            string objectName = string.IsNullOrWhiteSpace(name)
                ? Path.GetFileNameWithoutExtension(fullPath)
                : name;
            sceneObjects.Add(new SceneObjectEntry(model, objectName, fullPath));
            selectedObject = sceneObjects.Count - 1;
            pipelineSelected = false;
            SetStatus($"Added {objectName} to the scene.", LogLevel.Info);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException or System.Security.SecurityException)
        {
            SetStatus($"Could not add object: {exception.Message}", LogLevel.Error);
        }
    }

    private static void SetSceneViewport(Window window, float width = -1f, float height = -1f)
    {
        var viewportPosition = ImGui.GetCursorScreenPos();
        var viewportSize = ImGui.GetContentRegionAvail();
        float widthToRender = width < 0f ? viewportSize.X : width;
        float heightToRender = height < 0f ? viewportSize.Y : height;
        int result = window.SetSceneViewport(
            viewportPosition.X,
            viewportPosition.Y,
            widthToRender,
            heightToRender);
        if (result != 0)
            SetStatus($"Could not set scene viewport (error {result}).", LogLevel.Error);
        else
        {
            sceneViewportPosition = viewportPosition;
            sceneViewportSize = new Vector2(widthToRender, heightToRender);
        }
    }

    private static void RenderCodeEditor(byte[] sourceBuffer, Window window)
    {
        if (!ImGui.PushCodeFont(window))
            throw new InvalidOperationException("The shader editor font is not available.");

        try
        {
            ImGui.InputTextMultiline(
                "##ShaderCode",
                sourceBuffer,
                (uint)sourceBuffer.Length,
                Math.Max(0f, ImGui.GetWindowWidth() - 16f),
                Math.Max(240f, ImGui.GetWindowHeight() - 78f),
                (MixerImGuiInputTextFlags)0);
        }
        finally
        {
            ImGui.PopFont();
        }

        ImGui.PushStyleColor(MixerImGuiCol.Button, 77, 77, 77, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ButtonHovered, 151, 142, 194, 255);
        ImGui.PushStyleColor(MixerImGuiCol.ButtonActive, 230, 172, 0, 255);
        ShaderAsset activeAsset = activeShaderStage == 0 ? vertexAsset : fragmentAsset;
        byte[] activePathBuffer = activeShaderStage == 0 ? vertexPathBuffer : fragmentPathBuffer;
        if (ImGui.Button(activeShaderStage == 0 ? "Save Vertex" : "Save Fragment", 120f, 26f))
            SaveShaderAsset(activeAsset, activePathBuffer, sourceBuffer);
        ImGui.SameLine();
        if (ImGui.Button("Open File", 100f, 26f))
            OpenShaderAsset(activeAsset, activePathBuffer, sourceBuffer);
        ImGui.SameLine();
        if (ImGui.Button("Export SPIR-V", 120f, 26f))
            ExportShaderAsset(activeAsset, activePathBuffer, sourceBuffer);
        ImGui.PopStyleColor(3);
    }

    private static void ValidateProjectState(MixerShadeProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (project.VertexSource is null ||
            project.FragmentSource is null ||
            project.VertexPath is null ||
            project.FragmentPath is null ||
            project.CustomObjectPath is null ||
            project.PipelineName is null ||
            project.Layout is null ||
            project.SceneObjects is null)
        {
            throw new InvalidDataException("The project is missing required editor data.");
        }

        ValidateBufferText(vertexSourceBuffer, project.VertexSource, "Vertex shader");
        ValidateBufferText(fragmentSourceBuffer, project.FragmentSource, "Fragment shader");
        ValidateBufferText(vertexPathBuffer, project.VertexPath, "Vertex shader path");
        ValidateBufferText(fragmentPathBuffer, project.FragmentPath, "Fragment shader path");
        ValidateBufferText(customObjectPathBuffer, project.CustomObjectPath, "Object path");
        ValidateBufferText(pipelineNameBuffer, project.PipelineName, "Pipeline name");

        if (project.ActiveShaderStage is < 0 or > 1 ||
            project.ActiveSceneTab is < 0 or > 1 ||
            project.SelectedObject < -1 ||
            project.SelectedObject >= project.SceneObjects.Count ||
            !IsValidLayoutValue(project.Layout.PipelineWidth) ||
            !IsValidLayoutValue(project.Layout.PipelineHeight) ||
            !IsValidLayoutValue(project.Layout.CodeWidth))
        {
            throw new InvalidDataException("The project contains invalid editor settings.");
        }

        foreach (MixerShadeSceneObject? savedObject in project.SceneObjects)
        {
            if (savedObject is null ||
                string.IsNullOrWhiteSpace(savedObject.Name) ||
                string.IsNullOrWhiteSpace(savedObject.Path) ||
                !IsFinite(savedObject.Position) ||
                !IsFinite(savedObject.Rotation) ||
                !IsFinite(savedObject.Scale))
            {
                throw new InvalidDataException("The project contains an invalid scene object.");
            }

            string path = Path.GetFullPath(savedObject.Path);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Scene object file not found: {path}", path);
        }
    }

    private static bool IsValidLayoutValue(float value) => float.IsFinite(value) && value >= 0f;

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);

    private static void ValidateBufferText(byte[] buffer, string value, string label)
    {
        if (Encoding.UTF8.GetByteCount(value) >= buffer.Length)
            throw new InvalidDataException($"{label} exceeds the editor's size limit.");
    }

    private static void OpenShaderAsset(ShaderAsset asset, byte[] pathBuffer, byte[] sourceBuffer)
    {
        try
        {
            string path = GetShaderPath(pathBuffer, asset);
            ShaderAsset? stored = shaderRepository.GetAll().FirstOrDefault(candidate =>
                string.Equals(candidate.Kind, asset.Kind, StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(candidate.SourcePath) &&
                string.Equals(Path.GetFullPath(candidate.SourcePath), path, StringComparison.OrdinalIgnoreCase));

            string source = stored is not null ? stored.SourceCode : File.ReadAllText(path);
            SetBufferText(sourceBuffer, source);
            asset.SourcePath = path;
            asset.Name = stored?.Name ?? GetAssetNameFromPath(path, asset.Kind);
            asset.SourceCode = source;
            if (asset is VertexShader targetVertex && stored is VertexShader storedVertex)
                targetVertex.AttributeCount = storedVertex.AttributeCount;
            SetStatus($"Opened {path}", LogLevel.Info);
        }
        catch (Exception exception) when (IsFileOperationException(exception))
        {
            SetStatus($"Open failed: {exception.Message}", LogLevel.Error);
        }
    }

    private static bool SaveShaderAsset(ShaderAsset asset, byte[] pathBuffer, byte[] sourceBuffer)
    {
        try
        {
            SyncShaderAssetFromBuffers(asset, pathBuffer, sourceBuffer);
            IRepository<ShaderAsset> repository = shaderRepository;
            if (repository.GetById(asset.Id) is null)
                repository.Add(asset);
            else
                repository.Update(asset);

            SetStatus($"Saved {asset.Kind} shader '{asset.Name}' to {asset.SourcePath}", LogLevel.Info);
            return true;
        }
        catch (Exception exception) when (IsFileOperationException(exception) || exception is InvalidOperationException)
        {
            SetStatus($"Save failed: {exception.Message}", LogLevel.Error);
            return false;
        }
    }

    private static void ExportShaderAsset(ShaderAsset asset, byte[] pathBuffer, byte[] sourceBuffer)
    {
        try
        {
            SyncShaderAssetsFromBuffers();
            IExportable exportable = asset;
            string outputPath = Path.ChangeExtension(
                asset.SourcePath!,
                exportable.GetFileExtension(ExportTarget.SPIRV));
            string writtenPath = exportable.Export(ExportTarget.SPIRV, outputPath);
            SetStatus($"Exported {asset.Kind} SPIR-V to {writtenPath}", LogLevel.Info);
        }
        catch (Exception exception) when (exception is SlangCompilationException || exception is InvalidOperationException || IsFileOperationException(exception))
        {
            ReportShaderError($"SPIR-V export failed: {exception.Message}");
        }
    }

    private static void RenderShaders(Engine engine, Window window)
    {
        try
        {
            if (!SaveShaderAsset(vertexAsset, vertexPathBuffer, vertexSourceBuffer) ||
                !SaveShaderAsset(fragmentAsset, fragmentPathBuffer, fragmentSourceBuffer))
                return;

            ApplyCustomPipeline(engine, window);
        }
        catch (SlangCompilationException exception)
        {
            ReportShaderError($"Shader compilation failed: {exception.Message}");
        }
        catch (InvalidOperationException exception)
        {
            ReportShaderError($"Shader compilation failed: {exception.Message}");
        }
        catch (ArgumentException exception)
        {
            ReportShaderError($"Shader compilation failed: {exception.Message}");
        }
        catch (IOException exception)
        {
            SetStatus($"Shader file operation failed: {exception.Message}", LogLevel.Error);
        }
        catch (UnauthorizedAccessException exception)
        {
            SetStatus($"Shader file operation failed: {exception.Message}", LogLevel.Error);
        }
    }

    private static bool ApplyCustomPipeline(Engine engine, Window window)
    {
        try
        {
            SyncShaderAssetsFromBuffers();

            ShaderAsset[] stageAssets = [vertexAsset, fragmentAsset];
            byte[][] compiledStages = new byte[stageAssets.Length][];
            for (int i = 0; i < stageAssets.Length; i++)
            {
                ShaderAsset asset = stageAssets[i];
                compiledStages[i] = asset.Compile();
            }

            ShaderModule vertShaderModule = new(compiledStages[0], engine);
            ShaderModule fragShaderModule = new(compiledStages[1], engine);
            VkDynamicState[] dynamicStates = [VkDynamicState.Scissor, VkDynamicState.Viewport];
            int result = window.CreateOrReplaceGraphicsPipeline(
                true,
                dynamicStates,
                customPipelineIndex,
                out uint createdPipelineIndex,
                vertShaderModule,
                fragShaderModule);
            if (result != 0)
            {
                SetStatus($"Pipeline creation failed with error code {result}.", LogLevel.Error);
                return false;
            }

            customPipelineIndex = createdPipelineIndex;
            customPipelineReady = true;
            SetStatus("Custom pipeline is ready in the Preview tab.", LogLevel.Info);
            return true;
        }
        catch (SlangCompilationException exception)
        {
            ReportShaderError($"Shader compilation failed: {exception.Message}");
            return false;
        }
        catch (InvalidOperationException exception)
        {
            ReportShaderError($"Shader compilation failed: {exception.Message}");
            return false;
        }
        catch (ArgumentException exception)
        {
            ReportShaderError($"Shader compilation failed: {exception.Message}");
            return false;
        }
    }

    private static void SyncShaderAssetsFromBuffers()
    {
        SyncShaderAssetFromBuffers(vertexAsset, vertexPathBuffer, vertexSourceBuffer);
        SyncShaderAssetFromBuffers(fragmentAsset, fragmentPathBuffer, fragmentSourceBuffer);
        fragmentAsset.SharedSource = vertexAsset.SourceCode;
    }

    private static void SyncShaderAssetFromBuffers(ShaderAsset asset, byte[] pathBuffer, byte[] sourceBuffer)
    {
        string rawPath = GetBufferText(pathBuffer).Trim();
        if (!string.IsNullOrWhiteSpace(rawPath))
        {
            string fullPath = GetShaderPath(pathBuffer, asset);
            asset.SourcePath = fullPath;
            asset.Name = GetAssetNameFromPath(fullPath, asset.Kind);
        }

        asset.SourceCode = GetBufferText(sourceBuffer);
    }

    private static string GetAssetNameFromPath(string path, string fallback)
    {
        string fileName = Path.GetFileNameWithoutExtension(path);
        return string.IsNullOrWhiteSpace(fileName) ? fallback : fileName;
    }

    private static string GetShaderPath(byte[] pathBuffer, ShaderAsset asset)
    {
        string path = GetBufferText(pathBuffer).Trim();
        string expectedExtension = asset.GetSourceExtension();
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Enter a shader file path.");
        if (!string.Equals(Path.GetExtension(path), expectedExtension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Shader files must use the {expectedExtension} extension.");

        return Path.GetFullPath(path);
    }

    private static void SetBufferText(byte[] buffer, string value)
    {
        byte[] encoded = Encoding.UTF8.GetBytes(value);
        if (encoded.Length >= buffer.Length)
            throw new InvalidDataException("The shader file is larger than the editor buffer.");

        Array.Clear(buffer, 0, buffer.Length);
        Array.Copy(encoded, buffer, encoded.Length);
    }

    private static string GetBufferText(byte[] buffer)
    {
        int length = Array.IndexOf(buffer, (byte)0);
        if (length < 0)
            length = buffer.Length;

        return Encoding.UTF8.GetString(buffer, 0, length);
    }

    private static bool IsFileOperationException(Exception exception) =>
        exception is IOException
            or UnauthorizedAccessException
            or ArgumentException
            or NotSupportedException
            or System.Security.SecurityException;
}
