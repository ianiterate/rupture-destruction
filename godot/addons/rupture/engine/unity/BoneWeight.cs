namespace UnityEngine;

/// <summary>Which bones move a point of a mesh with a skeleton, and how much: the one that moves it most comes first.</summary>
public struct BoneWeight
{
    public int boneIndex0, boneIndex1, boneIndex2, boneIndex3;
    public float weight0, weight1, weight2, weight3;
}
