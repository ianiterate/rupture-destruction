// A shader of a game's own, as the manual says to write it (Performance, In a browser): PlacedPictureTests compares what it draws with what each piece drawn by itself looks like.
// What it draws depends on the place, the normal and the tangent, so that an error in any of them is seen.
Shader "Hidden/Rupture/Tests/Placed Pieces"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [HideInInspector] [NoScaleOffset] _RupturePlaces ("", 2D) = "black" {}
    }
    SubShader
    {
        PackageRequirements { "com.unity.render-pipelines.universal" }
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.ianiterate.rupture/Shaders/RupturePlaced.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct In { float3 at : POSITION; half3 normal : NORMAL; half4 tangent : TANGENT; UNITY_VERTEX_INPUT_INSTANCE_ID RUPTURE_PIECE };
            struct Out { float4 position : SV_POSITION; float3 at : TEXCOORD0; half3 normal : TEXCOORD1; half4 tangent : TEXCOORD2; };

            Out Vert(In i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                RUPTURE_PLACE(i, i.at, i.normal, i.tangent)
                Out o;
                o.at = TransformObjectToWorld(i.at);
                o.position = TransformWorldToHClip(o.at);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.tangent = half4(TransformObjectToWorldDir(i.tangent.xyz), i.tangent.w * GetOddNegativeScale());
                return o;
            }

            half4 Frag(Out i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.at));
                half lit = saturate(dot(normalize(i.normal), sun.direction)) * sun.shadowAttenuation;
                half3 across = cross(i.normal, i.tangent.xyz) * i.tangent.w;
                return half4(_BaseColor.rgb * (0.2 + 0.5 * lit) + 0.1 * (i.tangent.xyz + 1) + 0.05 * (across + 1), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            struct In { float3 at : POSITION; half3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID RUPTURE_PIECE };

            float4 Vert(In i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                RUPTURE_PLACE_NORMAL(i, i.at, i.normal)
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.at), TransformObjectToWorldNormal(i.normal), _LightDirection)));
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct In { float3 at : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID RUPTURE_PIECE };

            float4 Vert(In i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                RUPTURE_PLACE_POSITION(i, i.at)
                return TransformObjectToHClip(i.at);
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
