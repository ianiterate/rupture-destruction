// Words painted on a wall or a floor, lit as what is under them. The letters come as distances to their edge, so they are sharp from near and far.
Shader "Rupture Showcase/Words"
{
    Properties
    {
        [MainColor] _BaseColor("Paint", Color) = (1, 1, 1, 1)
        _Letters("Letters", 2D) = "black" {}
        _Smoothness("Smoothness", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-200" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Place
            #pragma fragment Draw
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Letters_TexelSize;
                half4 _BaseColor;
                half _Smoothness;
            CBUFFER_END

            TEXTURE2D(_Letters);
            SAMPLER(sampler_Letters);

            struct Corner
            {
                float4 at : POSITION;
                float3 way : NORMAL;
                float2 place : TEXCOORD0;
            };

            struct Point
            {
                float4 seen : SV_POSITION;
                float2 place : TEXCOORD0;
                float3 at : TEXCOORD1;
                half3 way : TEXCOORD2;
                half haze : TEXCOORD3;
            };

            Point Place(Corner corner)
            {
                Point made;
                made.at = TransformObjectToWorld(corner.at.xyz);
                made.way = TransformObjectToWorldNormal(corner.way);
                made.seen = TransformWorldToHClip(made.at);
                made.place = corner.place;
                made.haze = ComputeFogFactor(made.seen.z);
                return made;
            }

            half4 Draw(Point here) : SV_Target
            {
                // How many of the picture's own points a point of the screen covers: that is how soft the edge has to be.
                float2 across = fwidth(here.place) * _Letters_TexelSize.zw;
                float soft = max(0.5 * (across.x + across.y) / 18.0, 1e-4);
                half cover = saturate((SAMPLE_TEXTURE2D(_Letters, sampler_Letters, here.place).a - 0.5) / soft + 0.5);
                clip(cover - 0.004);

                InputData seen = (InputData)0;
                seen.positionWS = here.at;
                seen.normalWS = normalize(here.way);
                seen.viewDirectionWS = GetWorldSpaceNormalizeViewDir(here.at);
                seen.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(here.seen);
                seen.bakedGI = SampleSH(seen.normalWS);
                seen.shadowMask = half4(1, 1, 1, 1);
                SurfaceData paint = (SurfaceData)0;
                paint.albedo = _BaseColor.rgb;
                paint.smoothness = _Smoothness;
                paint.occlusion = 1;
                paint.alpha = cover;
                half4 lit = UniversalFragmentPBR(seen, paint);
                return half4(MixFog(lit.rgb, here.haze), cover * _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
