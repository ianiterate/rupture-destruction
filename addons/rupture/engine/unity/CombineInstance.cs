namespace UnityEngine;

/// <summary>One sub-mesh to be welded into another mesh, and where it goes.</summary>
public struct CombineInstance { public Mesh mesh; public int subMeshIndex; public Matrix4x4 transform; }
