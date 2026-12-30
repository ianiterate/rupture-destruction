// What stands so far off that it is a picture: as bright as it was taken, whatever the lamps do.
Shader "Rupture Showcase/Backdrop"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        _Bright("How bright", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-200" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Paint
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Bright;
            CBUFFER_END

            struct Corner
            {
                float4 at : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Dot
            {
                float4 at : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Dot Place(Corner from)
            {
                Dot to;
                to.at = TransformObjectToHClip(from.at.xyz);
                to.uv = from.uv;
                return to;
            }

            half4 Paint(Dot from) : SV_Target
            {
                half4 seen = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, from.uv);
                return half4(seen.rgb * _Bright, seen.a);
            }
            ENDHLSL
        }
    }
}
