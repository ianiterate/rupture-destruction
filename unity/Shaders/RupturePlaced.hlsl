// For a shader of your own in a browser game: lets the graphics card put Rupture's loose pieces in their places, so that only where they are is sent in a frame and not their shapes.
// Without these lines a shader works as well, and Rupture sends the shapes of what moves in every frame.
//
//   Properties { [HideInInspector] [NoScaleOffset] _RupturePlaces ("", 2D) = "black" {} }
//   #include "Packages/com.ianiterate.rupture/Shaders/RupturePlaced.hlsl"        after the pipeline's own Core.hlsl
//   struct In { ... RUPTURE_PIECE };                                             in what the vertex stage is given, as the last line
//   RUPTURE_PLACE(i, i.at, i.normal, i.tangent)                                  first in the vertex stage, before anything reads those three
//
// In every pass: one that is left out draws the pieces where the building's origin is. A pass that has no tangent, or no normal either, takes RUPTURE_PLACE_NORMAL(i, i.at, i.normal) or
// RUPTURE_PLACE_POSITION(i, i.at). What is not a loose piece of Rupture's is left as it is. How: the manual, "Performance".
#ifndef RUPTURE_PLACED_INCLUDED
#define RUPTURE_PLACED_INCLUDED

TEXTURE2D_FLOAT(_RupturePlaces);   // three texels a piece: the rows of its matrix. 64 pieces in a row
float _RupturePlacing;             // 1 in Rupture's own draws: another mesh may have numbers of its own where the piece's is

// Puts a corner where its piece is. piece: its number, counted from 1.
void RupturePlace(float piece, inout float3 at, inout float3 normal, inout float4 tangent)
{
    if (_RupturePlacing < 0.5 || piece < 0.5) return;
    int n = (int)(piece - 0.5);
    int2 texel = int2((n & 63) * 3, n >> 6);
    float4 a = LOAD_TEXTURE2D_LOD(_RupturePlaces, texel, 0);
    float4 b = LOAD_TEXTURE2D_LOD(_RupturePlaces, texel + int2(1, 0), 0);
    float4 c = LOAD_TEXTURE2D_LOD(_RupturePlaces, texel + int2(2, 0), 0);
    at = float3(dot(a.xyz, at) + a.w, dot(b.xyz, at) + b.w, dot(c.xyz, at) + c.w);
    // A normal turns with the inverse transpose: these three, but for a length that is made 1 anyway and the sign.
    float3 na = cross(b.xyz, c.xyz), nb = cross(c.xyz, a.xyz), nc = cross(a.xyz, b.xyz);
    float side = dot(a.xyz, na) < 0 ? -1 : 1;
    normal = float3(dot(na, normal), dot(nb, normal), dot(nc, normal)) * side;
    normal /= max(1e-6, length(normal));
    float3 along = float3(dot(a.xyz, tangent.xyz), dot(b.xyz, tangent.xyz), dot(c.xyz, tangent.xyz));
    tangent = float4(along / max(1e-6, length(along)), tangent.w * side);
}

#define RUPTURE_PIECE float rupturePiece : TEXCOORD7;

#define RUPTURE_PLACE(input, at, normal, tangent) \
    { \
        float3 ruptureAt = at, ruptureNormal = normal; \
        float4 ruptureTangent = tangent; \
        RupturePlace(input.rupturePiece, ruptureAt, ruptureNormal, ruptureTangent); \
        at = ruptureAt; \
        normal = ruptureNormal; \
        tangent = ruptureTangent; \
    }

#define RUPTURE_PLACE_NORMAL(input, at, normal) \
    { \
        float3 ruptureAt = at, ruptureNormal = normal; \
        float4 ruptureTangent = float4(1, 0, 0, 1); \
        RupturePlace(input.rupturePiece, ruptureAt, ruptureNormal, ruptureTangent); \
        at = ruptureAt; \
        normal = ruptureNormal; \
    }

#define RUPTURE_PLACE_POSITION(input, at) \
    { \
        float3 ruptureAt = at, ruptureNormal = float3(0, 1, 0); \
        float4 ruptureTangent = float4(1, 0, 0, 1); \
        RupturePlace(input.rupturePiece, ruptureAt, ruptureNormal, ruptureTangent); \
        at = ruptureAt; \
    }

#endif
