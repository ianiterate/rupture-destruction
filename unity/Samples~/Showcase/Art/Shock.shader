// The front of a shockwave: air so dense that what is behind it is bent, seen only where one looks along it.
Shader "Rupture Showcase/Shock"
{
    Properties
    {
        _Share("How much of it is left", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Place
            #pragma fragment Draw
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Share;
            CBUFFER_END

            struct Corner
            {
                float4 at : POSITION;
                float3 way : NORMAL;
            };

            struct Point
            {
                float4 seen : SV_POSITION;
                float3 way : TEXCOORD0;
                float3 to : TEXCOORD1;
            };

            Point Place(Corner corner)
            {
                Point made;
                float3 at = TransformObjectToWorld(corner.at.xyz);
                made.seen = TransformWorldToHClip(at);
                made.way = TransformWorldToViewDir(TransformObjectToWorldNormal(corner.way));
                made.to = TransformWorldToViewDir(GetWorldSpaceNormalizeViewDir(at));
                return made;
            }

            half4 Draw(Point here) : SV_Target
            {
                float3 way = normalize(here.way);
                float rim = pow(saturate(1 - abs(dot(way, normalize(here.to)))), 3);
                float edge = smoothstep(0, 0.25, rim) * smoothstep(1, 0.9, rim);
                float2 bent = GetNormalizedScreenSpaceUV(here.seen) - way.xy * edge * 0.035 * _Share;
                return half4(SampleSceneColor(bent) + float3(0.09, 0.085, 0.08) * rim * _Share, saturate(edge * 2) * _Share);
            }
            ENDHLSL
        }
    }
}
