Shader "Peter28/Fishing/Cartoon VFX"
{
    Properties
    {
        _Shape ("Bubble 0 / Spark 1", Range(0, 1)) = 0
        _OutlineColor ("Outline", Color) = (0.06, 0.22, 0.3, 1)
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            float _Shape;
            fixed4 _OutlineColor;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float circle = length(input.uv);
                float star = sqrt(abs(input.uv.x)) + sqrt(abs(input.uv.y));
                float distance = lerp(circle, star * 0.75, _Shape);
                float edge = max(fwidth(distance), 0.025);
                float outer = 1.0 - smoothstep(0.84 - edge, 0.84 + edge, distance);
                float inner = 1.0 - smoothstep(0.68 - edge, 0.68 + edge, distance);
                float center = 1.0 - smoothstep(0.51, 0.58, distance);
                float glint = 1.0 - smoothstep(0.12, 0.19, length(input.uv - float2(-0.26, 0.3)));
                fixed3 color = lerp(_OutlineColor.rgb, input.color.rgb, inner);
                color = lerp(color, fixed3(1.0, 0.97, 0.86), glint * (1.0 - _Shape));
                float alpha = outer * lerp(1.0 - center * 0.86, 1.0, _Shape);
                return fixed4(color, alpha * input.color.a);
            }
            ENDCG
        }
    }
}
