namespace UnityEngine.Rendering;

public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
public enum LightProbeUsage { Off, BlendProbes }
public enum RenderQueue { Geometry = 2000, AlphaTest = 2450, GeometryLast = 2500, Transparent = 3000 }
public enum IndexFormat { UInt16, UInt32 }
[System.Flags]
public enum MeshUpdateFlags { None = 0, DontValidateIndices = 1, DontResetBoneBounds = 2, DontNotifyMeshUsers = 4, DontRecalculateBounds = 8 }
public enum VertexAttribute { Position, Normal, Tangent, Color, TexCoord0, TexCoord1, TexCoord2, TexCoord3 }
