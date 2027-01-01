Shader "Sphere Corridor/VFX/Pulse Ribbon"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Output
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Output Vert(Input v)
            {
                Output o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                half d = abs(i.uv.y * 2.0h - 1.0h);
                half aa = min(0.35h, fwidth(d) * 0.5h);
                half core = 1.0h - smoothstep(0.06h, 0.27h + aa, d);
                half halo = 1.0h - smoothstep(0.0h, 1.0h, d);
                return half4(i.color.rgb * (0.65h + core) + core * 0.4h,
                    i.color.a * (0.48h * halo + 0.52h * core));
            }
            ENDHLSL
        }
    }
}
