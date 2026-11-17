using System.Numerics;
using System.Runtime.InteropServices;
using mixer;
using MixerGLDotNet.lib;
using MixerGLDotNet.lib.mixer;
public class Program
{

    static int OnFrame(nint engine, nint _window, Window window)
    {
        ImGui.PushStyleColor(MixerImGuiCol.MenuBarBg, 61f / 256f, 49f / 256f, 91f / 256f, 1f);
        window.GetCamera(out var position, out var target, out var up);    
        if(EditorUI.Active == true)
            EditorUI.renderEditorUI();

        if(MainMenuBarUI.Active == true)
            MainMenuBarUI.render();
            
        
        if(window.IsKeyDown(MixerGLKey.MIXERGL_KEY_W))
        {
            position.X += 0.01f;
            target.X += 0.01f;
            window.SetCameraPosition(position);
            window.SetCameraTarget(target);
        }

        if(window.IsKeyDown(MixerGLKey.MIXERGL_KEY_S))
        {
            position.X -= 0.01f;
            target.X -= 0.01f;
            window.SetCameraPosition(position);
            window.SetCameraTarget(target);
        }

        if(window.IsKeyDown(MixerGLKey.MIXERGL_KEY_A))
        {
            position.Y -= 0.01f;
            target.Y -= 0.01f;
            window.SetCameraPosition(position);
            window.SetCameraTarget(target);
        }

        if(window.IsKeyDown(MixerGLKey.MIXERGL_KEY_D))
        {
            position.Y += 0.01f;
            target.Y += 0.01f;
            window.SetCameraPosition(position);
            window.SetCameraTarget(target);
        }
        ImGui.PopStyleColor();

        return 0;
    }

    static void KeyPressedEvent(MixerGLKey key, int scancode, int action, MixerGLModifier mods, Window window)
    {
                
    }

    static void Main(string[] Args)
    {
        EditorUI.Active = true;
        MainMenuBarUI.Active = true;
        Engine engine = new Engine("MixerShade", EngineFlags.EnableIMGUI | EngineFlags.EnableValidationLayers | EngineFlags.EnableDebugUtils);
        Window window = new Window(engine, 1920, 1080);

        string modelPath = Path.Combine(AppContext.BaseDirectory, "viking_room.obj");
        MixerObject mixerObject = new MixerObject(window, modelPath);
        mixerObject.SetTransform(new Vector3(0.0f), new Vector3(0.0f), new Vector3(1.0f));

        engine.InitVulkanIMGUI(window);

        window.CreateCamera(new Vector3(2.0f, 2.0f, 0.0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 1f));
        

        
        var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "main_shaders", "shader.slang"));
        var spirv = new SlangShaderProgram(source, new ShaderEntryPoint("vertMain", ShaderStage.Vertex), 
        new ShaderEntryPoint("fragMain", ShaderStage.Fragment)).Compile();
        

        // var spirv = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "shaders", "slang.spv"));
        VkDynamicState[] dynamicStates = {VkDynamicState.Scissor, VkDynamicState.Viewport};

        
        ShaderModule shaderModule = new ShaderModule(spirv, engine);
        window.CreateGraphicsPipeline(true, dynamicStates, shaderModule, shaderModule);

        window.SetKeyCallback((nativeWindow, key, scancode, action, mods, userData) =>
            KeyPressedEvent(key, scancode, action, mods, window), IntPtr.Zero);
        engine.callback += (nativeEngine, nativeWindow, userData) => OnFrame(nativeEngine, nativeWindow, window);

        engine.Run(IntPtr.Zero);

    }
}