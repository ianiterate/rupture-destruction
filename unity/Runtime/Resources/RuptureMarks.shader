// Bullet marks, over whatever a thing is drawn with. On what is solid (_Glass 0) the picture says by how much the surface
// gets darker or brighter, and the hollows in it catch the light: what is under it is multiplied, so its own colour, light,
// shadow and fog stay in it under every render pipeline. In glass (_Glass 1) the cracks are a picture of their own.
Shader "Rupture/Marks"
{
    Properties
    {
        _MainTex ("Colour (half is unchanged), and how much of it in alpha", 2D) = "grey" {}
        [Normal] _BumpMap ("Hollows (a normal map)", 2D) = "bump" {}
        _Depth ("How deep the hollows look", Range(0, 2)) = 1
        [HideInInspector] _From ("", Float) = 2
        [HideInInspector] _To ("", Float) = 3
        [HideInInspector] _Cull ("", Float) = 2
        [HideInInspector] _Glass ("", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Marks"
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

            sampler2D _MainTex, _BumpMap;
            float _Depth, _Glass;
            float4 _RuptureSun, _RuptureLight;      // where the light comes from, and its share; how bright white is

            struct Corner { float4 at : POSITION; float3 normal : NORMAL; float4 across : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Placed
            {
                float4 at : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 across : TEXCOORD2;
                UNITY_FOG_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Placed Place(Corner c)
            {
                Placed o;
                UNITY_SETUP_INSTANCE_ID(c);
                UNITY_INITIALIZE_OUTPUT(Placed, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = mul(unity_ObjectToWorld, float4(c.at.xyz, 1)).xyz;
                // (A hair nearer to the eye than the surface it lies on, which is cut into other triangles.)
                world += (_WorldSpaceCameraPos - world) * 0.0012;
                o.at = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.uv = c.uv;
                o.normal = UnityObjectToWorldNormal(c.normal);
                o.across = float4(UnityObjectToWorldDir(c.across.xyz), c.across.w);
                UNITY_TRANSFER_FOG(o, o.at);
                return o;
            }

            // How much light a surface gets that faces this way: some from all round, more from above, the rest from the sun.
            float Lit(float3 way) { return 0.30 + 0.12 * way.y + _RuptureSun.w * saturate(dot(way, _RuptureSun.xyz)); }

            half4 Shade(Placed p) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(p);
                // (A whole number added to its place in the sheet says on how many other marks it lies.)
                float under = max(ceil(p.uv.x) - 1, 0);
                float2 place = float2(p.uv.x - under, p.uv.y), wide = ddx(p.uv), high = ddy(p.uv);
                half4 mark = tex2Dgrad(_MainTex, place, wide, high);
                float3 slope = UnpackNormal(tex2Dgrad(_BumpMap, place, wide, high));
                slope.xy *= _Depth;
                float3 level = normalize(p.normal), across = normalize(p.across.xyz), up = cross(level, across) * p.across.w;
                float3 way = normalize(across * slope.x + up * slope.y + level * slope.z);
                half4 c;
                if (_Glass > 0.5)
                {
                    float3 seen = mark.rgb * _RuptureLight.rgb * (0.75 + 0.5 * saturate(dot(way, _RuptureSun.xyz)));
                    #ifdef UNITY_COLORSPACE_GAMMA
                    seen = LinearToGammaSpace(seen);
                    #endif
                    c = half4(seen, mark.a);
                    UNITY_APPLY_FOG(p.fogCoord, c);
                    return c;
                }
                float light = clamp(Lit(way) / max(Lit(level), 0.2), 0.35, 1.8);
                // (What is under it may be a mark that caught the light too: without this a dozen on one spot would glow, with a black edge.)
                float less = pow(0.25, under);
                float3 by = mark.rgb * 2 * (1 + (light - 1) * less);
                by = min(by, 1 + (by - 1) * less);
                #ifdef UNITY_COLORSPACE_GAMMA
                by = pow(max(by, 0), 1 / 2.2);
                #endif
                c = half4(by * 0.5, 1);
                UNITY_APPLY_FOG_COLOR(p.fogCoord, c, half4(0.5, 0.5, 0.5, 1));
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
