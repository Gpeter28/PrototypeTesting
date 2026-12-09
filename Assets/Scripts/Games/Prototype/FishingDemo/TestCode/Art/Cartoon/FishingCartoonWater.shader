Shader "Peter28/Fishing/Cartoon Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bay Illustration", 2D) = "white"
        {
        }
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _WaveAmplitude ("Wave Amplitude", Range(0, 0.006)) = 0.002
        _FlowSpeed ("Flow Speed", Range(0, 2)) = 0.65
        _HighlightStrength ("Highlight Strength", Range(0, 0.5)) = 0.12
        _HighlightColor ("Highlight Color", Color) = (0.72, 1, 0.96, 1)
        [HideInInspector] _SurfaceY ("Surface Texture Y", Float) = 0.766206
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white"
        {
        }
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "False"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment WaterFragment
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float _WaveAmplitude;
            float _FlowSpeed;
            float _HighlightStrength;
            float _SurfaceY;
            fixed4 _HighlightColor;

            fixed4 WaterFragment(v2f input) : SV_Target
            {
                // Both background sprites sample the same full illustration UVs.
                // Do not clamp to a sprite rectangle: that would reveal their seam.
                float2 uv = input.texcoord;
                float time = _Time.y * _FlowSpeed;
                float depth = _SurfaceY - uv.y;
                float nearSurface = 1.0 - smoothstep(0.02, 0.19, abs(depth));
                float skyFade = 1.0 - smoothstep(_SurfaceY + 0.004, _SurfaceY + 0.035, uv.y);
                float edgeFade = smoothstep(0.0, 0.025, uv.x) * (1.0 - smoothstep(0.975, 1.0, uv.x));
                // Keep the painted dock and fisherman still, while water below it moves.
                float dockMask = max(smoothstep(0.33, 0.42, uv.x), smoothstep(0.025, 0.065, depth));
                float waterMask = nearSurface * skyFade * edgeFade * dockMask;
                float wave = sin(uv.x * 28.0 + time * 1.7) * 0.65;
                wave += sin(uv.x * 53.0 - time * 1.1) * 0.35;
                float2 offset = float2(sin(uv.y * 45.0 + time) * 0.45, wave);
                fixed4 color = SampleSpriteTexture(uv + offset * _WaveAmplitude * waterMask) * input.color;

                // Sparse, soft horizontal glints. Fade out before the fishing space.
                float ripple = sin(depth * 220.0 + sin(uv.x * 23.0 - time) * 1.8 + time * 1.4);
                float ribbon = smoothstep(0.88, 1.0, ripple);
                float broken = smoothstep(0.3, 0.85, sin(uv.x * 61.0 + depth * 34.0 - time * 1.3));
                float glintBand = smoothstep(0.012, 0.025, depth) * (1.0 - smoothstep(0.045, 0.11, depth));
                float glint = ribbon * broken * glintBand * waterMask * _HighlightStrength;
                color.rgb = lerp(color.rgb, _HighlightColor.rgb * input.color.rgb, glint);
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
