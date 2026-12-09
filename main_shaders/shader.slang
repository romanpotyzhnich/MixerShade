struct VSInput {
    float3 inPosition;
    float3 inColor;
    float2 inTexCoord;
};

struct UniformBuffer {
    float4x4 model;
    float4x4 view;
    float4x4 proj;
};
ConstantBuffer<UniformBuffer> ubo;

struct PushConstants {
    float2 mousePos;
    float time;
    float deltaTime;
    float2 resolution;
    float2 viewportOrigin;
};

[[vk::push_constant]]
PushConstants pc;


struct VSOutput
{
    float4 pos : SV_Position;
    float3 fragColor;
    float2 fragTexCoord;
};

[shader("vertex")]
VSOutput vertMain(VSInput input) {
    VSOutput output;
    output.pos = mul(mul(mul(float4(input.inPosition, 1.0), ubo.model), ubo.view), ubo.proj);
    output.fragColor = input.inColor;
    output.fragTexCoord = input.inTexCoord;
    return output;
}

Sampler2D texture;

[shader("fragment")]
float4 fragMain(VSOutput vertIn) : SV_TARGET {
    float4 fragCoord = vertIn.pos;
    return texture.Sample(vertIn.fragTexCoord);
}