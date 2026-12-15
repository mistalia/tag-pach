Shader "UI/Ready Go Composite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Packed Video", 2D) = "black" {}
        _TextLayer ("Text Layer", Float) = 0
        _Destination ("Destination Blend", Float) = 3
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One [_Destination], One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _TextLayer;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 inset = abs(_MainTex_TexelSize.xy);
                float2 uv = lerp(inset, 0.5 - inset, input.uv);
                if (_TextLayer < 0.5)
                    return fixed4(tex2D(_MainTex, uv).rgb, 0);

                fixed3 rgb = tex2D(_MainTex, uv + float2(0, 0.5)).rgb;
                fixed alpha = tex2D(_MainTex, uv + float2(0.5, 0.5)).r;
                #ifndef UNITY_COLORSPACE_GAMMA
                alpha = LinearToGammaSpaceExact(alpha);
                #endif
                return fixed4(rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
