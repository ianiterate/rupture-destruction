// What hot things give off, over whatever they are drawn with. How hot each point is comes with the mesh (its eighth set
// of texture coordinates, with the place where the point lay before it moved) or, for a piece that is equally hot all
// over, from _Heat. What has melted also gets the dark crust that forms on it as it cools, with the glow in its cracks.
Shader "Hidden/Rupture/Glow"
{
    Properties
    {
        _Heat("Degrees C", Float) = 0
        _Strength("Strength", Float) = 1
        _Crust("Crust", Float) = 0
        _Grain("Size of the crust's plates, m", Float) = 0.1
        _Melts("Melts at, degrees C", Float) = 1400
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull Back

            CGPROGRAM
            #pragma vertex Place
            #pragma fragment Glow
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Heat, _Strength, _Crust, _Grain, _Melts;

            struct Point { float4 at : POSITION; float3 normal : NORMAL; float4 heat : TEXCOORD7; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Placed { float4 at : SV_POSITION; float4 heat : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Placed Place(Point p)
            {
                Placed o;
                UNITY_SETUP_INSTANCE_ID(p);
                UNITY_INITIALIZE_OUTPUT(Placed, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = UnityObjectToClipPos(p.at.xyz);
                o.heat = float4(max(_Heat, p.heat.x), p.heat.yzw);
                o.normal = UnityObjectToWorldNormal(p.normal);
                o.world = mul(unity_ObjectToWorld, float4(p.at.xyz, 1)).xyz;
                return o;
            }

            float Any(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Any(i), Any(i + float3(1, 0, 0)), f.x), lerp(Any(i + float3(0, 1, 0)), Any(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Any(i + float3(0, 0, 1)), Any(i + float3(1, 0, 1)), f.x), lerp(Any(i + float3(0, 1, 1)), Any(i + 1), f.x), f.y), f.z);
            }

            float3 Any3(float3 p) { return float3(Any(p), Any(p + 31.7), Any(p + 71.3)); }

            // The plates a crust breaks into: how far a place is from the seam round its plate, and a number of that plate's own.
            float2 Plate(float3 p)
            {
                float3 i = floor(p), f = p - i;
                float near = 9, next = 9, own = 0;
                for (uint k = 0; k < 27; k++)
                {
                    float3 cell = float3(k % 3, (k / 3) % 3, k / 9) - 1;
                    float3 to = cell + Any3(i + cell) - f;
                    float far = dot(to, to);
                    if (far < near) { next = near; near = far; own = Any(i + cell + 13.1); }
                    else next = min(next, far);
                }
                return float2(sqrt(next) - sqrt(near), own);
            }

            // What steel gives off: black to 480 degrees C, dull red at 600, cherry at 800, orange at 930, yellow from 1200, paler still as it melts.
            float3 Colour(float t)
            {
                float k = max(0, t - 480) * 0.001;
                return float3(1.9 * k * smoothstep(0, 0.6, k), 0.74 * k * k * k, 0.2 * k * k * k * k * k);
            }

            half4 Glow(Placed p) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(p);
                // (What glows brightly shows little of the light that falls on it.)
                float t = p.heat.x, dark = saturate((t - 700) / 500) * 0.8, warm = saturate((t - 200) / 300);
                float facing = saturate(dot(normalize(p.normal), normalize(_WorldSpaceCameraPos - p.world)));
                if (_Crust > 0)
                {
                    float3 at = p.heat.yzw / _Grain;
                    float n = Noise(at * 1.3) * 0.6 + Noise(at * 3.1 + 7) * 0.4;
                    float cooled = 1 - saturate((t - _Melts + 550) / 420);
                    t += (n - 0.5) * 220 * _Crust;
                    float plate = 0;
                    if (cooled > 0)
                    {
                        // Each plate begins in its middle, some sooner than others, and grows until only the seams are open.
                        float2 one = Plate(at + (n - 0.5) * 0.9);
                        float open = 0.55 * one.y + 0.5 * (1 - saturate(one.x * 2.2)) + 0.25 * (n - 0.5);
                        plate = smoothstep(0, 0.34, cooled * 1.45 - open) * _Crust;
                    }
                    t -= plate * 330;
                    dark = max(dark * (1 - plate), saturate(plate * 1.3) * lerp(0.82, 0.88, warm));
                }
                float3 colour = Colour(t) * lerp(0.36, 1, facing) * _Strength;
                #ifdef UNITY_COLORSPACE_GAMMA
                colour = LinearToGammaSpace(colour);
                #endif
                return half4(colour + float3(0.012, 0.011, 0.010) * dark, dark);
            }
            ENDCG
        }
    }
    Fallback Off
}
