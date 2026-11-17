using System;
using mixer;
using MixerGLDotNet.lib;
using MixerGLDotNet.lib.mixer;

static public class MainMenuBarUI
{
    static public bool Active { get; set; }

    static private float windowHeight;
    static private float windowWidth;

    static private float getNormalizedScale()
    {
        return Math.Min(windowWidth / 1080f, windowHeight / 1920f);
    }

    static private float getNormalizedValue(float value)
    {
        return value * getNormalizedScale();
    }

    static public void render()
    {
        if(!ImGui.BeginMainMenuBar())
            return;

        windowHeight = ImGui.GetWindowHeight();
        windowWidth = ImGui.GetWindowWidth();

        if(ImGui.BeginMenu("File"))
        {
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
            ImGui.EndMenu();
        }

        if(ImGui.BeginMenu("Help"))
        {
            ImGui.EndMenu();
        }

        ImGui.EndMainMenuBar();
    }
}