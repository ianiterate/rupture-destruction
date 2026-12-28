// Rupture visual debris, drawn in one call: every piece takes its place, its shape and its patch of the debris
// atlas from two buffers, by instance number. Included after the pipeline's own input file in each pass.
#ifndef RUPTURE_DEBRIS_INCLUDED
#define RUPTURE_DEBRIS_INCLUDED

#ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
StructuredBuffer<float4x4> _RuptureDebrisMatrix;
StructuredBuffer<float4> _RuptureDebrisData;   // xy: corner of its atlas patch, z: size of the patch, w: shape (0 chunk, 1 brick, 2 shard)
int _RuptureDebrisBase;                        // where this draw's pieces start in the buffers

void RuptureDebrisSetup()
{
    #define unity_ObjectToWorld unity_ObjectToWorld
    #define unity_WorldToObject unity_WorldToObject
    float4x4 m = _RuptureDebrisMatrix[unity_InstanceID + _RuptureDebrisBase];
    unity_ObjectToWorld = m;
    // The inverse of a placement that turns, scales along its own axes and moves: no general inverse needed.
    float3 c0 = m._m00_m10_m20, c1 = m._m01_m11_m21, c2 = m._m02_m12_m22, t = m._m03_m13_m23;
    float3 r0 = c0 / max(dot(c0, c0), 1e-12), r1 = c1 / max(dot(c1, c1), 1e-12), r2 = c2 / max(dot(c2, c2), 1e-12);
    float4x4 inv;
    inv._m00_m01_m02_m03 = float4(r0, -dot(r0, t));
    inv._m10_m11_m12_m13 = float4(r1, -dot(r1, t));
    inv._m20_m21_m22_m23 = float4(r2, -dot(r2, t));
    inv._m30_m31_m32_m33 = float4(0, 0, 0, 1);
    unity_WorldToObject = inv;
}

float4 RuptureDebrisOf() { return _RuptureDebrisData[unity_InstanceID + _RuptureDebrisBase]; }
#else
void RuptureDebrisSetup() {}
float4 RuptureDebrisOf() { return float4(0, 0, 1, 0); }
#endif

// The one mesh holds all three shapes; the whole part of a vertex's u says which shape it belongs to. A piece
// keeps the vertices of its own shape and folds the others away to a point.
#define RUPTURE_DEBRIS_VERTEX(input, pos) \
    UNITY_SETUP_INSTANCE_ID(input); \
    float4 ruptureDebris = RuptureDebrisOf(); \
    float ruptureShape = floor(input.texcoord.x + 0.001); \
    input.texcoord.x -= ruptureShape; \
    if (abs(ruptureShape - ruptureDebris.w) > 0.5) pos.xyz = 0; \
    input.texcoord = ruptureDebris.xy + input.texcoord * ruptureDebris.z;

#endif
