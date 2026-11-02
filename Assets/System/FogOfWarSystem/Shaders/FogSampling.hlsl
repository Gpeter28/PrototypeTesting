#ifndef PETER_FOG_SAMPLING_INCLUDED
#define PETER_FOG_SAMPLING_INCLUDED

TEXTURE2D(_PeterFogMask);
SAMPLER(sampler_PeterFogMask);
float4 _PeterFogBounds;
float _PeterFogEnabled;

half3 ApplyPeterFog(half3 color, float3 positionWS)
{
    float2 uv = (positionWS.xz - _PeterFogBounds.xy) * _PeterFogBounds.zw;
    half2 mask = SAMPLE_TEXTURE2D(_PeterFogMask, sampler_PeterFogMask, saturate(uv)).rg;
    float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
    mask *= inside;
    half3 unknown = half3(0.012, 0.021, 0.035);
    half3 memory = color * 0.23 + half3(0.012, 0.02, 0.027);
    half3 obscured = lerp(unknown, memory, mask.g);
    half3 fogged = lerp(obscured, color, smoothstep(0.0, 0.92, mask.r));
    return lerp(color, fogged, saturate(_PeterFogEnabled));
}

#endif
