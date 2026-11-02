Shader "Peter28/FogOfWar/Surface"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.25, 0.5, 0.45, 1)
        _GridAmount("Ground Grid", Range(0, 1)) = 0
        _Emission("Emission", Range(0, 1)) = 0
        _FogResponse("Fog Response", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }
        Pass
        {
            Name "FogSurface"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FogSampling.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _GridAmount;
                float _Emission;
                float _FogResponse;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                Light light = GetMainLight();
                half lighting = 0.42 + 0.58 * saturate(dot(normalize(input.normalWS), light.direction));
                float2 gridDistance = abs(frac(input.positionWS.xz) - 0.5);
                float2 gridLine = smoothstep(0.465 - fwidth(input.positionWS.xz), 0.495, gridDistance);
                half grid = 1.0 - max(gridLine.x, gridLine.y) * 0.16 * _GridAmount;
                half3 color = _BaseColor.rgb * lerp(lighting, 1.25, _Emission) * grid;
                half3 fogged = ApplyPeterFog(color, input.positionWS);
                return half4(lerp(color, fogged, _FogResponse), 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 DepthFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
