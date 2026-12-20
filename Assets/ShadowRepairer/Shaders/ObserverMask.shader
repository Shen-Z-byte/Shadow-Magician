Shader "ShadowRepairer/ObserverMask"
{
    Properties
    {
        _LampMask ("Rear projection", 2D) = "black" {}
        _Channel ("Cutout channels", Vector) = (1,0,0,1)
        _Paper ("Receive projection", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
            TEXTURE2D(_LampMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _Channel;
                float _Paper;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(float3 positionOS:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(positionOS);
                o.uv=uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                // R is the binary union. G identifies the whale; B identifies the stars.
                if (_Paper > .5)
                    return SAMPLE_TEXTURE2D(_LampMask,sampler_PointClamp,i.uv);
                return _Channel;
            }
            ENDHLSL
        }
    }
}
