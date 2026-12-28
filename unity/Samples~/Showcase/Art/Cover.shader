Shader "Rupture Showcase/Cover"
{
    // A colour over something, a hair before its surface.
    Properties
    {
        _BaseColor("Colour", Color) = (1, 1, 1, 0.5)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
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

            struct Attributes
            {
                float3 at : POSITION;
                float3 side : NORMAL;
            };

            float4 Vert(Attributes from) : SV_POSITION
            {
                return TransformWorldToHClip(TransformObjectToWorld(from.at) + TransformObjectToWorldNormal(from.side) * 0.01);
            }

            half4 Frag() : SV_Target
            {
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}
