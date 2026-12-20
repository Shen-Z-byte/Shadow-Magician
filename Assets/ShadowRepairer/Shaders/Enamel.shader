Shader "ShadowRepairer/Enamel"
{
    Properties
    {
        _BaseColor ("Enamel", Color) = (0.1, 0.4, 0.5, 1)
        _Cylinder ("Round section", Float) = 0
        _Feather ("Fluted enamel", Float) = 0
        _Selected ("Selected", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Cylinder;
                float _Feather;
                float _Selected;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionOS = positionOS;
                o.positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionOS;
                float3 d = 0.5 - abs(p);
                // Second-smallest distance is the distance to a box edge on the current face.
                float edge = max(min(d.x, d.y), min(max(d.x, d.y), d.z));
                if (_Cylinder > 0.5)
                    edge = max(0.5 - length(p.xz), (1.0 - abs(p.y)) * 0.24);
                if (_Feather > 0.5)
                {
                    float2 border = 0.5 - abs(i.uv - 0.5);
                    edge = min(border.x * 0.5, border.y);
                }

                float aa = max(0.001, fwidth(edge));
                float rim = 1 - smoothstep(0.02, 0.02 + aa, edge);
                float inlay = 1 - smoothstep(0.005, 0.005 + aa, abs(edge - 0.062));
                if (_Feather > 0.5)
                    inlay = 1 - smoothstep(0.006, 0.006 + fwidth(i.uv.x), abs(i.uv.x - 0.5));
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 reflection = reflect(-v, n);
                float diffuse = saturate(dot(n, normalize(float3(0.48, 0.79, -0.53))));
                float streak = pow(saturate(1 - abs(reflection.y - 0.29)), 12);
                float fresnel = pow(1 - saturate(dot(n, v)), 3);
                half3 brass = half3(1.0, 0.60, 0.19);
                half3 enamel = _BaseColor.rgb * (0.48 + 0.72 * diffuse);
                enamel += half3(0.25, 0.52, 0.65) * (streak + 0.4 * fresnel);
                enamel = lerp(enamel, brass, inlay * 0.60);
                half3 trim = brass * (0.50 + 0.62 * diffuse + _Selected * 1.5);
                half3 color = lerp(enamel, trim, rim);
                color += _Selected * half3(0.18, 0.115, 0.035) * (1 + sin(_Time.y * 3) * 0.28);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
