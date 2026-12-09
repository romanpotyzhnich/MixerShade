Sampler2D texture;

[shader("fragment")]
float4 fragMain(VSOutput vertIn) : SV_TARGET {
    float4 fragCoord = vertIn.pos;
    // Available push constants: pc.mousePos, pc.time, pc.deltaTime, pc.resolution
    return texture.Sample(vertIn.fragTexCoord);
}
