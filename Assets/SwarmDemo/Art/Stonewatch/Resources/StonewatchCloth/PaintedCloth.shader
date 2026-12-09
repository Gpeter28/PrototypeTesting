Shader "Stonewatch/Painted Cloth"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustration", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _ClothTime ("Wind time", Float) = 0
        [HideInInspector] _Interior ("Interior map", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "False"
        }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex ClothVertex
            #pragma fragment ClothFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _ClothTime;
                float _Interior;
            CBUFFER_END

            Varyings ClothVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            // Coordinates use the same 1000-by-563 survey of each painted map, with the origin at its top left.
            // xy is the inverse sampling displacement, z is the small lighting change across a fold.
            float3 Pennant(float2 p, float2 pole, float length, float halfHeight, float tipDrop, float phase)
            {
                float along = (p.x - pole.x) / length;
                float edge = saturate(along);
                float across = abs(p.y - pole.y - tipDrop * edge);
                float scale = length / 35.0;
                float hem = lerp(halfHeight, 2.4 * scale, edge);
                float cloth = smoothstep(0.0, 0.85, along) * (1.0 - smoothstep(1.0, 1.18, along));
                cloth *= 1.0 - smoothstep(hem + scale, hem + 7.0 * scale, across);
                float wind = _ClothTime * 3.7 - edge * 4.9 + phase;
                float gust = 0.81 + 0.19 * sin(_ClothTime * 1.3 + phase);
                float lift = (3.9 * sin(wind) + 0.9 * sin(wind * 2.0 + 0.6)) * gust;
                return cloth * float3(1.6 * scale * cos(wind), scale * lift, 0.085 * cos(wind + 0.7));
            }

            float3 DropBanner(float2 p, float2 rail, float width, float height, float phase)
            {
                float drop = (p.y - rail.y) / height;
                float edge = saturate(drop);
                float fromCenter = abs(p.x - rail.x);
                float cloth = smoothstep(0.0, 0.85, drop) * (1.0 - smoothstep(1.0, 1.11, drop));
                cloth *= 1.0 - smoothstep(width * 0.5, width * 0.5 + 4.5, fromCenter);
                float wind = _ClothTime * 2.8 - edge * 3.8 + phase;
                float fold = wind + (p.x - rail.x) / width * 3.0;
                return cloth * float3(3.1 * sin(wind) + 0.65 * sin(fold * 2.0), 1.1 * cos(fold), 0.10 * sin(fold));
            }

            float3 Canopy(float2 p, float2 backLeft, float2 ridge, float2 side, float phase)
            {
                float2 d = p - backLeft;
                float area = ridge.x * side.y - side.x * ridge.y;
                float across = (d.x * side.y - d.y * side.x) / area;
                float depth = (ridge.x * d.y - ridge.y * d.x) / area;
                float corners = smoothstep(0.0, 0.23, across) * (1.0 - smoothstep(0.8, 1.0, across));
                float cloth = corners * smoothstep(0.0, 0.8, depth) * (1.0 - smoothstep(1.0, 1.2, depth));
                float wind = _ClothTime * 2.4 - across * 5.0 - depth * 1.7 + phase;
                return cloth * float3(1.0 * cos(wind), 3.2 * sin(wind), 0.085 * cos(wind + depth));
            }

            float3 GateCloth(float2 p)
            {
                if (p.x > 132.0)
                {
                    return 0;
                }
                if (p.y < 27.0)
                {
                    return Pennant(p, float2(78.9, 15.4), 12.8, 3.5, 1.1, 2.1);
                }
                if (p.y > 118.0 && p.y < 144.0)
                {
                    return Pennant(p, float2(104.8, 129.2), 22.3, 5.8, 1.3, 0.9);
                }
                if (p.y > 150.0 && p.y < 181.0)
                {
                    return Pennant(p, float2(35.9, 163.4), 23.9, 6.4, 1.8, 0.2);
                }
                if (p.y > 216.0 && p.y < 268.0)
                {
                    float3 fold = DropBanner((p - float2(91.5, 225.8)) / 0.62, float2(0.0, 0.0), 21.4, 55.2, 1.9);
                    return float3(fold.xy * 0.62, fold.z);
                }
                if (p.y > 323.0 && p.y < 354.0)
                {
                    return Pennant(p, float2(33.5, 337.2), 22.5, 5.8, 2.4, 1.3);
                }
                if (p.y > 398.0 && p.y < 429.0)
                {
                    return Pennant(p, float2(59.2, 411.8), 20.8, 5.8, 1.7, 2.6);
                }
                return 0;
            }

            float3 TownCloth(float2 p)
            {
                if (p.y > 154.0 && p.y < 199.0 && p.x > 219.0 && p.x < 254.0)
                {
                    return DropBanner(p, float2(236.8, 162.0), 14.0, 29.0, 1.7);
                }
                if (p.y > 183.0 && p.y < 239.0 && p.x > 825.0 && p.x < 863.0)
                {
                    return DropBanner(p, float2(844.0, 188.5), 19.0, 41.0, 0.2);
                }
                if (p.y > 299.0 && p.y < 363.0 && p.x > 371.0 && p.x < 533.0)
                {
                    if (p.x < 455.0)
                    {
                        return Canopy(p, float2(375.0, 322.0), float2(54.5, -16.3), float2(18.4, 28.3), 0.5);
                    }
                    return Canopy(p, float2(459.0, 330.0), float2(23.5, -13.6), float2(44.2, 25.6), 2.1);
                }
                return 0;
            }

            half4 ClothFragment(Varyings input) : SV_Target
            {
                float2 p = float2(input.uv.x * 1000.0, (1.0 - input.uv.y) * 563.0);
                float3 wind = _Interior > 0.5 ? TownCloth(p) : GateCloth(p);
                input.uv += wind.xy * float2(1.0 / 1000.0, -1.0 / 563.0);
                half4 color = CommonUnlitFragment(input, input.color);
                color.rgb *= 1.0 + wind.z;
                return color;
            }
            ENDHLSL
        }
    }
}
