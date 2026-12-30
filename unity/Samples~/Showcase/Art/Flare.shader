// The fire at a muzzle: a white-hot middle, ragged tongues round it that are never twice the same, and a glow. It only adds light.
Shader "Rupture Showcase/Flare"
{
    Properties
    {
        _Strength("How bright", Float) = 1
        _Seed("Which of them", Float) = 0
        _Age("How much of its life is over", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Place
            #pragma fragment Draw
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength, _Seed, _Age;
            CBUFFER_END

            struct Corner
            {
                float4 at : POSITION;
                float2 place : TEXCOORD0;
            };

            struct Point
            {
                float4 seen : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            // It always faces the camera, whichever way the gun points.
            Point Place(Corner corner)
            {
                Point made;
                float size = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 middle = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                made.seen = TransformWViewToHClip(middle + float3(corner.at.xy * size, 0));
                made.place = corner.place * 2 - 1;
                return made;
            }

            float Any(float2 at)
            {
                return frac(sin(dot(at, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 at)
            {
                float2 cell = floor(at), in_ = frac(at);
                in_ = in_ * in_ * (3 - 2 * in_);
                return lerp(lerp(Any(cell), Any(cell + float2(1, 0)), in_.x), lerp(Any(cell + float2(0, 1)), Any(cell + 1), in_.x), in_.y);
            }

            half4 Draw(Point here) : SV_Target
            {
                float out_ = length(here.place);
                float2 way = here.place / max(out_, 1e-4);
                // Four or five long tongues, torn along their edges, and the smoke of them between.
                float long_ = Noise(way * 1.7 + _Seed * 7.3) * 0.75 + Noise(way * 4.5 + _Seed * 3.1) * 0.35;
                float reach = lerp(0.16, 0.95, saturate(long_ * long_ * 1.25));
                float torn = Noise(here.place * 6 + _Seed * 11) * 0.6 + Noise(here.place * 15 - _Seed * 5) * 0.4;
                float tongue = saturate(1 - out_ / reach);
                tongue = tongue * tongue * lerp(0.35, 1.5, torn);
                float middle = exp(-out_ * out_ * 34), glow = exp(-out_ * out_ * 6) * saturate(1 - out_);
                float fades = (1 - _Age) * (1 - _Age);
                float3 light = tongue * float3(5, 2.1, 0.55) + middle * float3(7, 5.2, 3) + glow * float3(0.5, 0.17, 0.04);
                return half4(light * (_Strength * fades), 0);
            }
            ENDHLSL
        }
    }
}
