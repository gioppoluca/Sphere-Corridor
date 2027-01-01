Shader "Sphere Corridor/Vent smoke"
{
    Properties
    {
        _BaseColor("Smoke density", Color) = (.28,.33,.41,.58)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 local : TEXCOORD2;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.local = positionOS;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half face = saturate(dot(n, GetWorldSpaceNormalizeViewDir(input.positionWS)));
                float3 p = input.local * 10 + float3(0, -_Time.y * 1.4, _Time.y);
                half flow = sin(p.x + sin(p.y)) * sin(p.z + cos(p.x)) * .2h;
                half alpha = smoothstep(.08h, .94h, face + flow) * _BaseColor.a;
                return half4(_BaseColor.rgb * (.88h + n.y * .23h + flow), alpha);
            }
            ENDHLSL
        }
    }
}
