// A funnel of dust: streaks that climb as they go round, thin at its edges and at both ends.
Shader "Rupture Showcase/Twister"
{
    Properties
    {
        _Share("How much of it there is", Range(0, 1)) = 0
        _Spin("How fast it turns", Float) = 1
        _Tint("Its dust", Color) = (0.72, 0.66, 0.58, 1)
        [NoScaleOffset] _Noise("Its streaks", 2D) = "grey" {}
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

            CBUFFER_START(UnityPerMaterial)
                float _Share, _Spin;
                half4 _Tint;
            CBUFFER_END

            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            float4 _ShowcaseLamps;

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
                float3 way : TEXCOORD1;
                float3 to : TEXCOORD2;
            };

            Point Place(Corner corner)
            {
                Point made;
                float up = corner.place.y;
                // (Narrow at the foot, and it sways.)
                float3 at = corner.at.xyz;
                at.xz *= lerp(0.16, 1, pow(max(up, 0), 1.6));
                at.x += sin(_Time.y * 1.7 + up * 5) * 0.07 * up;
                at.z += cos(_Time.y * 1.3 + up * 4) * 0.07 * up;
                float3 there = TransformObjectToWorld(at);
                made.seen = TransformWorldToHClip(there);
                made.place = float2(corner.place.x / TWO_PI, up);
                made.way = TransformObjectToWorldNormal(corner.way);
                made.to = GetWorldSpaceNormalizeViewDir(there);
                return made;
            }

            half4 Draw(Point here) : SV_Target
            {
                float up = here.place.y, around = here.place.x - _Time.y * 0.55 * _Spin;
                float streaks = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(around * 2 + up * 0.9, up * 0.45 - _Time.y * 0.12)).r;
                float fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(around * 5 + up * 2, up * 1.6 - _Time.y * 0.3)).r;
                float dust = smoothstep(0.34, 0.82, streaks * 0.7 + fine * 0.42);
                float side = abs(dot(normalize(here.way), normalize(here.to)));
                float cover = dust * smoothstep(0, 0.55, side) * smoothstep(0, 0.08, up) * smoothstep(1, 0.6, up) * 0.75 * _Share;
                return half4(_Tint.rgb * (0.35 + 0.65 * fine) * _ShowcaseLamps.rgb, cover);
            }
            ENDHLSL
        }
    }
}
