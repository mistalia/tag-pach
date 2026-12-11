Shader "BindScene/UI Icon"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Reveal ("Reveal", Range(0, 1)) = 1
        _RevealFromRight ("Reveal From Right", Float) = 0
        _BlueFrame ("Blue Frame", Range(0, 1)) = 0
        _Portrait ("Portrait", Float) = 0
        _PortraitOffset ("Portrait Offset", Float) = 0
        _Tag ("Player Tag", Float) = 0
        _GlowColor ("Glow Color", Color) = (1, 1, 1, 1)
        _OutlineColor ("Outline Color", Color) = (0.137, 0.137, 0.137, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Reveal;
            float _RevealFromRight;
            float _BlueFrame;
            float _Portrait;
            float _PortraitOffset;
            float _Tag;
            float4 _GlowColor;
            float4 _OutlineColor;

            struct Vertex
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Fragment
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Fragment vert(Vertex vertex)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(vertex.position);
                output.color = vertex.color;
                output.uv = vertex.uv;
                return output;
            }

            float4 SampleShape(float2 uv)
            {
                float4 pixel = tex2D(_MainTex, uv);
                float2 inside = step(0, uv) * step(uv, 1);
                pixel.a *= inside.x * inside.y;
                return pixel;
            }

            float SpreadAlpha(float2 uv, float radius)
            {
                float2 delta = _MainTex_TexelSize.xy * radius;
                float a = SampleShape(uv + float2(delta.x, 0)).a;
                a = max(a, SampleShape(uv - float2(delta.x, 0)).a);
                a = max(a, SampleShape(uv + float2(0, delta.y)).a);
                a = max(a, SampleShape(uv - float2(0, delta.y)).a);
                delta *= 0.7071;
                a = max(a, SampleShape(uv + delta).a);
                a = max(a, SampleShape(uv - delta).a);
                delta.y = -delta.y;
                a = max(a, SampleShape(uv + delta).a);
                return max(a, SampleShape(uv - delta).a);
            }

            float4 frag(Fragment input) : SV_Target
            {
                if (_Tag > 0.5)
                {
                    float4 face = SampleShape(input.uv);
                    float outline = SpreadAlpha(input.uv, 3.5) * (1 - face.a);
                    float halo = (SpreadAlpha(input.uv, 7) * 0.29 + SpreadAlpha(input.uv, 11) * 0.15)
                        * (1 - face.a - outline);
                    float alpha = face.a + outline + halo;
                    float3 rgb = (face.rgb * face.a + _OutlineColor.rgb * outline
                        + _GlowColor.rgb * halo) / max(alpha, 0.0001);
                    return float4(rgb, alpha) * input.color;
                }

                float4 color = SampleShape(input.uv - float2(_PortraitOffset, 0));
                float clipRadius = length(input.uv - 0.5);
                color.a *= lerp(1, 1 - smoothstep(0.49, 0.52, clipRadius), _Portrait);
                float luminance = dot(color.rgb, float3(0.299, 0.587, 0.114));
                float3 blue = lerp(float3(0.016, 0.037, 0.064), float3(0.29, 0.85, 1), luminance);
                color.rgb = lerp(color.rgb, blue, _BlueFrame);

                // Reveal horizontally from the edge facing the other portrait slot.
                float revealDistance = lerp(input.uv.x, 1 - input.uv.x, _RevealFromRight);
                color.a *= smoothstep(-0.25, 0.0, _Reveal * 1.25 - revealDistance - 0.25);
                return color * input.color;
            }
            ENDCG
        }
    }
}
