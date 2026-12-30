Shader "Rupture Showcase/Deep"
{
    // Universal Render Pipeline/Lit with real depth in its surface: mortar lies behind the bricks, and hides behind them from aside.
    // Instead of the one step of Lit the look goes down through the height map until it meets the surface.
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Smoothness("Smoothness", Range(0, 1)) = 0.1
        _Metallic("Metallic", Range(0, 1)) = 0
        _BumpScale("Bumps", Float) = 1
        [Normal] _BumpMap("Bumps", 2D) = "bump" {}
        _Parallax("Depth, as a part of the picture", Range(0, 0.1)) = 0.01
        // One picture in all three: red metal, green open to the light, blue height, alpha smooth.
        [NoScaleOffset] _ParallaxMap("Height (blue): white is the surface", 2D) = "white" {}
        [NoScaleOffset] _MetallicGlossMap("Metal (red) and smooth (alpha)", 2D) = "white" {}
        [NoScaleOffset] _OcclusionMap("Open to the light (green)", 2D) = "white" {}

        // What Lit's own passes ask for, and nothing here changes.
        [HideInInspector] _Cutoff("", Float) = 0.5
        [HideInInspector] _SmoothnessTextureChannel("", Float) = 0
        [HideInInspector] _SpecColor("", Color) = (0.2, 0.2, 0.2, 1)
        [HideInInspector] _EmissionColor("", Color) = (0, 0, 0, 1)
        [HideInInspector] _OcclusionStrength("", Float) = 1
        [HideInInspector] _DetailAlbedoMapScale("", Float) = 1
        [HideInInspector] _DetailNormalMapScale("", Float) = 1
        [HideInInspector] _ClearCoatMask("", Float) = 0
        [HideInInspector] _ClearCoatSmoothness("", Float) = 0
        [HideInInspector] _Surface("", Float) = 0
        [HideInInspector] _Blend("", Float) = 0
        [HideInInspector] _Cull("", Float) = 2
        [HideInInspector] _SrcBlend("", Float) = 1
        [HideInInspector] _DstBlend("", Float) = 0
        [HideInInspector] _SrcBlendAlpha("", Float) = 1
        [HideInInspector] _DstBlendAlpha("", Float) = 0
        [HideInInspector] _ZWrite("", Float) = 1
        [HideInInspector] _AlphaToMask("", Float) = 0
        [HideInInspector] _AddPrecomputedVelocity("", Float) = 0
    }

    HLSLINCLUDE
    #pragma target 3.0
    #define _PARALLAXMAP 1
    #define _METALLICSPECGLOSSMAP 1
    #define _OCCLUSIONMAP 1
    // This stands in for Lit's own file of the same mark.
    #define UNIVERSAL_PARALLAXMAP_INCLUDED
    #define FEATURES_PARALLAXMAP 1
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ParallaxMapping.hlsl"

    bool UseParallaxMap() { return true; }
    void ApplyPerPixelDisplacement(half3 toEye, inout float2 uv);
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _VOLUMETRIC_FOG
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "Deep.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            #include "Deep.hlsl"
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/META"
        UsePass "Universal Render Pipeline/Lit/MOTIONVECTORS"
    }

    FallBack "Universal Render Pipeline/Lit"
}
