// Cracks, over whatever a thing is drawn with: ribbons along the lines it will break on. The two corners of each step lie on the
// line itself and are drawn apart here, so that a hairline stays a line on the screen and fades with distance instead of
// flickering. On what is solid (_Glass 0) the crack darkens what is there; in glass (_Glass 1) it catches the light.
Shader "Rupture/Cracks"
{
    Properties
    {
        _Dark ("How dark a crack is", Range(0, 1)) = 0.85
        _Ragged ("How ragged its edges are", Range(0, 1)) = 0.6
        [HideInInspector] _From ("", Float) = 2
        [HideInInspector] _To ("", Float) = 3
        [HideInInspector] _Cull ("", Float) = 0
        [HideInInspector] _Glass ("", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-41" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Cracks"
            Blend [_From] [_To], Zero One
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull [_Cull]

            CGPROGRAM
            #pragma vertex Place
            #pragma fragment Shade
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Dark, _Ragged, _Glass;
            float4 _RuptureSun, _RuptureLight;      // where the light comes from, and its share; how bright white is

            struct Corner { float4 at : POSITION; float3 normal : NORMAL; float4 across : TANGENT; float2 wide : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Placed
            {
                float4 at : SV_POSITION;
                float4 crack : TEXCOORD0;       // how far to the side, m; half its width, m; how far along, m; the size of a pixel, m
                float3 normal : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Placed Place(Corner c)
            {
                Placed o;
                UNITY_SETUP_INSTANCE_ID(c);
                UNITY_INITIALIZE_OUTPUT(Placed, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = mul(unity_ObjectToWorld, float4(c.at.xyz, 1)).xyz;
                float3 normal = UnityObjectToWorldNormal(c.normal), to = _WorldSpaceCameraPos - world;
                // How large a pixel is there. (With a camera without perspective, w is 1.)
                float pixel = 2 * abs(mul(UNITY_MATRIX_VP, float4(world, 1)).w / (UNITY_MATRIX_P[1][1] * _ScreenParams.y));
                // Never narrower than a pixel or so, and a pixel more on each side for a soft edge.
                // (One on the far side of a plate has no width at all: a hair nearer to the eye it could show through a thin one.)
                float drawn = _Glass < 0.5 && unity_OrthoParams.w < 0.5 && dot(normal, to) < -0.2 * length(to) ? 0 : max(c.wide.x, pixel * 0.6) + pixel;
                world += UnityObjectToWorldDir(c.across.xyz) * (c.across.w * drawn);
                // (A hair nearer to the eye than the surface it lies on.)
                world += to * 0.0012;
                o.at = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.crack = float4(c.across.w * drawn, c.wide.x, c.wide.y, pixel);
                o.normal = normal;
                UNITY_TRANSFER_FOG(o, o.at);
                return o;
            }

            float Any(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

            // A line that goes up and down at random, from 0 to 1.
            float Rough(float x) { float i = floor(x), t = frac(x); return lerp(Any(i), Any(i + 1), t * t * (3 - 2 * t)); }

            half4 Shade(Placed p) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(p);
                float side = p.crack.x, pixel = max(p.crack.w, 1e-5);
                // Each edge has its own notches; from afar they are too small to see.
                float near = saturate(0.01 / pixel);
                float edge = Rough(p.crack.z * 90 + (side > 0 ? 0 : 57.3)) * 0.6 + Rough(p.crack.z * 260 + (side > 0 ? 31.7 : 0)) * 0.4;
                float half_ = p.crack.y * lerp(1, 0.35 + 0.95 * edge, _Ragged * near);
                float shown = max(half_, pixel * 0.6);
                float covers = saturate((shown - abs(side)) / pixel + 0.5) * sqrt(saturate(half_ / shown));
                half4 c;
                if (_Glass > 0.5)
                {
                    float glint = 0.55 + 0.9 * Rough(p.crack.z * 35) * (0.4 + 0.6 * _RuptureSun.w);
                    float3 seen = _RuptureLight.rgb * glint;
                    #ifdef UNITY_COLORSPACE_GAMMA
                    seen = LinearToGammaSpace(seen);
                    #endif
                    c = half4(seen, covers * 0.85);
                    UNITY_APPLY_FOG(p.fogCoord, c);
                    return c;
                }
                float by = 1 - covers * _Dark;
                #ifdef UNITY_COLORSPACE_GAMMA
                by = pow(max(by, 0), 1 / 2.2);
                #endif
                c = half4(by * 0.5, by * 0.5, by * 0.5, 1);
                UNITY_APPLY_FOG_COLOR(p.fogCoord, c, half4(0.5, 0.5, 0.5, 1));
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
