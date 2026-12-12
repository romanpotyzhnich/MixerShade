using System.Diagnostics;
using System.Numerics;
using mixer;
using MixerGLDotNet.lib;
using MixerGLDotNet.lib.mixer;
public class Program
{
    private const float CameraMoveSpeed = 4f;
    private const float OrbitSensitivity = 0.005f;
    private const float PanSensitivity = 0.0015f;
    private const float ZoomSensitivity = 0.12f;
    private static readonly Stopwatch CameraClock = Stopwatch.StartNew();
    private static bool middleMouseDown;
    private static bool cameraOrbitActive;
    private static bool hasPreviousCursorPosition;
    private static Vector2 previousCursorPosition;
    private static double lastCameraInputTime;

    static int OnFrame(nint engine, nint nativeWindow, Window window, Engine renderEngine)
    {
        if (window.IsClosed || !window.IsSameNativeWindow(nativeWindow))
            return 0;

        EditorUI.PushTheme();
        if(EditorUI.Active == true)
            EditorUI.renderEditorUI(renderEngine, window);

        if(MainMenuBarUI.Active == true)
            MainMenuBarUI.render(renderEngine, window);
        AppLogger.RenderPanel();
        HandleCameraInput(window);
        EditorUI.PopTheme();


        return 0;
    }

    private static void HandleCameraInput(Window window)
    {
        double currentTime = CameraClock.Elapsed.TotalSeconds;
        float deltaTime = (float)Math.Clamp(currentTime - lastCameraInputTime, 0.0, 0.1);
        lastCameraInputTime = currentTime;

        if (middleMouseDown && cameraOrbitActive)
        {
            Vector2 cursorPosition = window.GetCursorPos();
            if (hasPreviousCursorPosition)
            {
                Vector2 mouseDelta = cursorPosition - previousCursorPosition;
                if (mouseDelta != Vector2.Zero)
                {
                    if (window.IsKeyDown(MixerGLKey.MIXERGL_KEY_LEFT_SHIFT) ||
                        window.IsKeyDown(MixerGLKey.MIXERGL_KEY_RIGHT_SHIFT))
                        PanCamera(window, mouseDelta);
                    else
                        OrbitCamera(window, mouseDelta);
                }
            }

            previousCursorPosition = cursorPosition;
            hasPreviousCursorPosition = true;
        }
        else
        {
            hasPreviousCursorPosition = false;
        }

        if (window.IsImGuiInitialized && ImGui.WantCaptureKeyboard())
            return;

        Vector3 movement = Vector3.Zero;
        if (window.IsKeyDown(MixerGLKey.MIXERGL_KEY_W))
            movement += GetCameraForward(window);
        if (window.IsKeyDown(MixerGLKey.MIXERGL_KEY_S))
            movement -= GetCameraForward(window);
        if (window.IsKeyDown(MixerGLKey.MIXERGL_KEY_D))
            movement += GetCameraRight(window);
        if (window.IsKeyDown(MixerGLKey.MIXERGL_KEY_A))
            movement -= GetCameraRight(window);

        if (movement.LengthSquared() > 0f && deltaTime > 0f)
        {
            movement = Vector3.Normalize(movement) * (CameraMoveSpeed * deltaTime);
            window.GetCamera(out Vector3 position, out Vector3 target, out _);
            SetCamera(window, position + movement, target + movement);
        }
    }

    private static void MouseButtonEvent(MixerGLMouseButton button, int action, Window window)
    {
        if (button != MixerGLMouseButton.MIXERGL_MOUSE_BUTTON_MIDDLE)
            return;

        middleMouseDown = action == (int)MixerGLKeyAction.MIXERGL_PRESS;
        cameraOrbitActive = middleMouseDown &&
                            EditorUI.IsPointerOverSceneViewport(window.GetCursorPos());
        hasPreviousCursorPosition = cameraOrbitActive;
        if (cameraOrbitActive)
            previousCursorPosition = window.GetCursorPos();
    }

    private static void ScrollEvent(double yOffset, Window window)
    {
        if (!EditorUI.IsPointerOverSceneViewport(window.GetCursorPos()) || yOffset == 0.0)
            return;

        window.GetCamera(out Vector3 position, out Vector3 target, out _);
        Vector3 offset = position - target;
        float distance = offset.Length();
        if (distance <= 0f)
            return;

        float newDistance = Math.Clamp(distance * MathF.Exp((float)-yOffset * ZoomSensitivity), 0.1f, 10000f);
        SetCamera(window, target + (offset / distance * newDistance), target);
    }

    private static void OrbitCamera(Window window, Vector2 mouseDelta)
    {
        window.GetCamera(out Vector3 position, out Vector3 target, out _);
        Vector3 offset = position - target;
        float distance = offset.Length();
        if (distance <= 0f)
            return;

        float yaw = MathF.Atan2(offset.Y, offset.X) - mouseDelta.X * OrbitSensitivity;
        float pitch = MathF.Asin(Math.Clamp(offset.Z / distance, -1f, 1f)) -
                      mouseDelta.Y * OrbitSensitivity;
        pitch = Math.Clamp(pitch, -MathF.PI / 2f + 0.01f, MathF.PI / 2f - 0.01f);
        float planarDistance = distance * MathF.Cos(pitch);
        Vector3 newPosition = target + new Vector3(
            planarDistance * MathF.Cos(yaw),
            planarDistance * MathF.Sin(yaw),
            distance * MathF.Sin(pitch));
        SetCamera(window, newPosition, target);
    }

    private static void PanCamera(Window window, Vector2 mouseDelta)
    {
        window.GetCamera(out Vector3 position, out Vector3 target, out Vector3 up);
        Vector3 offset = target - position;
        float distance = offset.Length();
        if (distance <= 0f)
            return;

        Vector3 forward = offset / distance;
        Vector3 right = Vector3.Cross(forward, up);
        if (right.LengthSquared() <= 0.000001f)
            return;

        right = Vector3.Normalize(right);
        Vector3 cameraUp = Vector3.Normalize(Vector3.Cross(right, forward));
        Vector3 translation = (-right * mouseDelta.X + cameraUp * mouseDelta.Y) *
                              (distance * PanSensitivity);
        SetCamera(window, position + translation, target + translation);
    }

    private static Vector3 GetCameraForward(Window window)
    {
        window.GetCamera(out Vector3 position, out Vector3 target, out _);
        Vector3 forward = target - position;
        forward.Z = 0f;
        return forward.LengthSquared() > 0.000001f
            ? Vector3.Normalize(forward)
            : new Vector3(-1f, 0f, 0f);
    }

    private static Vector3 GetCameraRight(Window window)
    {
        Vector3 right = Vector3.Cross(GetCameraForward(window), Vector3.UnitZ);
        return right.LengthSquared() > 0.000001f
            ? Vector3.Normalize(right)
            : Vector3.UnitY;
    }

    private static void SetCamera(Window window, Vector3 position, Vector3 target)
    {
        int positionResult = window.SetCameraPosition(position);
        int targetResult = window.SetCameraTarget(target);
        if (positionResult != 0 || targetResult != 0)
        {
            AppLogger.Error(
                $"Could not update camera (position error {positionResult}, target error {targetResult}).");
        }
    }

    static void Main(string[] Args)
    {
        AppLogger.Initialize(AppContext.BaseDirectory);
        AppLogger.Info("MixerShade starting.");
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
            AppLogger.Error($"Unhandled exception: {eventArgs.ExceptionObject}");

        EditorUI.Active = true;
        MainMenuBarUI.Active = true;
        Engine engine = new Engine("MixerShade", EngineFlags.EnableIMGUI | EngineFlags.EnableValidationLayers | EngineFlags.EnableDebugUtils);
        Window window = new Window(engine, 1920, 1080);

        string fontsDirectory = Path.Combine(AppContext.BaseDirectory, "Fonts");
        int imguiResult = engine.InitVulkanIMGUI(
            window,
            Path.Combine(fontsDirectory, "Inter-Variable.ttf"),
            18f,
            Path.Combine(fontsDirectory, "JetBrainsMono-Regular.ttf"),
            16f);
        if (imguiResult != 0)
            throw new InvalidOperationException($"Failed to initialize ImGui fonts (error {imguiResult}).");

        window.CreateCamera(new Vector3(1.0f, 0.0f, 0.0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 1f));

        string mainShaderDirectory = Path.Combine(AppContext.BaseDirectory, "main_shaders");
        string vertexShaderPath = Path.Combine(mainShaderDirectory, "vertex.slang");
        string fragmentShaderPath = Path.Combine(mainShaderDirectory, "fragment.slang");
        string vertexShaderSource = File.ReadAllText(vertexShaderPath);
        string fragmentShaderSource = File.ReadAllText(fragmentShaderPath);

        VertexShader startupVertexShader = new(0, "default_vertex", attributeCount: 3)
        {
            SourcePath = vertexShaderPath,
            SourceCode = vertexShaderSource
        };
        FragmentShader startupFragmentShader = new(0, "default_fragment")
        {
            SourcePath = fragmentShaderPath,
            SourceCode = fragmentShaderSource
        };

        byte[][]? startupStageSpirv = null;
        try
        {
            ShaderAsset[] startupStages = [startupVertexShader, startupFragmentShader];
            byte[][] compiledStages = new byte[startupStages.Length][];
            for (int i = 0; i < startupStages.Length; i++)
                compiledStages[i] = startupStages[i].Compile();

            startupStageSpirv = compiledStages;
        }
        catch (SlangCompilationException exception)
        {
            EditorUI.ReportShaderError($"Startup shader compilation failed: {exception.Message}");
        }
        catch (ArgumentException exception)
        {
            EditorUI.ReportShaderError($"Startup shader compilation failed: {exception.Message}");
        }
        catch (InvalidOperationException exception)
        {
            EditorUI.ReportShaderError($"Startup shader compilation failed: {exception.Message}");
        }

        bool defaultPipelineReady = false;
        if (startupStageSpirv is not null)
        {
            VkDynamicState[] dynamicStates = [VkDynamicState.Scissor, VkDynamicState.Viewport];
            ShaderModule vertShaderModule = new(startupStageSpirv[0], engine);
            ShaderModule fragShaderModule = new(startupStageSpirv[1], engine);
            int result = window.CreateGraphicsPipeline(true, dynamicStates, vertShaderModule, fragShaderModule);
            if (result != 0)
                EditorUI.ReportShaderError($"Startup pipeline creation failed with error code {result}.");
            else
                defaultPipelineReady = true;
        }

        string modelPath = Path.Combine(AppContext.BaseDirectory, "viking_room.obj");
        MixerObject mixerObject = new MixerObject(window, modelPath);
        mixerObject.SetTransform(new Vector3(0.0f), new Vector3(0.0f), new Vector3(1.0f));

        VertexShader editorVertexShader = new(1, "vertex", attributeCount: 3)
        {
            SourceCode = vertexShaderSource
        };
        FragmentShader editorFragmentShader = new(2, "fragment")
        {
            SourceCode = fragmentShaderSource
        };

        EditorUI.Initialize(
            editorVertexShader,
            editorFragmentShader,
            mixerObject,
            Path.GetFileName(modelPath),
            modelPath);

        if (defaultPipelineReady)
            EditorUI.InitializeCustomPipeline(engine, window);

        int mouseCallbackResult = window.SetMouseButtonCallback(
            (nativeWindow, button, action, mods, userData) => MouseButtonEvent(button, action, window),
            IntPtr.Zero);
        if (mouseCallbackResult != 0)
            throw new InvalidOperationException($"Failed to set mouse callback (error {mouseCallbackResult}).");

        int scrollCallbackResult = window.SetScrollCallback(
            (nativeWindow, xOffset, yOffset, userData) => ScrollEvent(yOffset, window),
            IntPtr.Zero);
        if (scrollCallbackResult != 0)
            throw new InvalidOperationException($"Failed to set scroll callback (error {scrollCallbackResult}).");

        engine.callback += (nativeEngine, nativeWindow, userData) =>
            OnFrame(nativeEngine, nativeWindow, window, engine);

        engine.Run(IntPtr.Zero);
        AppLogger.Info("MixerShade stopped.");
    }
}