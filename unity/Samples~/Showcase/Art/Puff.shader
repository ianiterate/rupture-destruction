// Light and smoke: a round soft spot in the particle's own colour. It adds light, covers what is behind it, or anything between the two.
Shader "Rupture Showcase/Puff"
{
    Properties
    {
        [HDR] _Tint("Its light, where what it is drawn on has no colours", Color) = (1, 1, 1, 1)
        _Strength("How bright", Float) = 1
        _Covers("How much it covers: 0 it only adds light", Range(0, 1)) = 0
        _Round("Round and soft; 0: the same all over", Range(0, 1)) = 1
        _Lit("How much the lamps of the hall light it", Range(0, 1)) = 0
        _Near("How near to things it fades, m", Float) = 0.4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Place
            #pragma fragment Draw
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Strength, _Covers, _Round, _Lit, _Near;
            CBUFFER_END

            float4 _ShowcaseLamps;

            struct Corner
            {
                float4 at : POSITION;
                half4 colour : COLOR;
                float2 place : TEXCOORD0;
            };

            struct Point
            {
                float4 seen : SV_POSITION;
                half4 colour : COLOR;
                float2 place : TEXCOORD0;
                float off : TEXCOORD1;
            };

            Point Place(Corner corner)
            {
                Point made;
                float3 at = TransformObjectToWorld(corner.at.xyz);
                made.seen = TransformWorldToHClip(at);
                made.off = -TransformWorldToView(at).z;
                made.colour = corner.colour * _Tint;
                made.place = corner.place * 2 - 1;
                return made;
            }

            half4 Draw(Point here) : SV_Target
            {
                // White in the middle, less than half as much half way out, nothing at the rim.
                float out_ = length(here.place);
                float spot = out_ < 0.55 ? lerp(1, 0.45, out_ / 0.55) : lerp(0.45, 0, saturate((out_ - 0.55) / 0.45));
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(here.seen)), _ZBufferParams);
                float cover = here.colour.a * lerp(1, spot, _Round) * saturate((behind - here.off) / max(_Near, 1e-3));
                float3 light = here.colour.rgb * _Strength * lerp(1, _ShowcaseLamps.rgb, _Lit);
                return half4(light * cover, cover * _Covers);
            }
            ENDHLSL
        }
    }
}
