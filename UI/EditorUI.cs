using MixerGLDotNet.lib.mixer;
public static class EditorUI
{
    public static bool Active {get; set;}

    public static void renderEditorUI()
    {
        if(Active == false)
            return;
        
        ImGui.Begin("Shader Editor");

        if(ImGui.BeginTabBar("ShaderEditorTabs"))
        {
            if(ImGui.BeginTabItem("Vertex Shader"))
            {
                ImGui.Text("Vertex shader editor");
                ImGui.EndTabItem();
            }

            if(ImGui.BeginTabItem("Fragment Shader"))
            {
                ImGui.Text("Fragment shader editor");
                ImGui.EndTabItem();
            }

            if(ImGui.BeginTabItem("Console"))
            {
                ImGui.Text("Build output and messages");
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
        }

        ImGui.End();
    }

}