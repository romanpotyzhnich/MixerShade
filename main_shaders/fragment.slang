struct PushConstants {
    float2 mousePos;
    float time;
    float deltaTime;
    float2 resolution;
    float2 viewportOrigin;
};

[[vk::push_constant]]
PushConstants pc;

struct VSOutput {
    float4 pos : SV_Position;
    float3 fragColor;
    float2 fragTexCoord;
};

[[vk::binding(1, 0)]]
Sampler2D texture;

[shader("fragment")]
float4 fragMain(VSOutput vertIn) : SV_TARGET {
    // Available push constants: pc.mousePos, pc.time, pc.deltaTime, pc.resolution
    return texture.Sample(vertIn.fragTexCoord);
}
