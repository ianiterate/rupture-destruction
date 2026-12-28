namespace UnityEngine;

/// <summary>What Unity draws in its scene view. Godot's editor has its own way (editor/).</summary>
static class Gizmos
{
    internal static Color color;
    internal static Matrix4x4 matrix;
    internal static void DrawLine(Vector3 a, Vector3 b) { }
    internal static void DrawRay(Vector3 a, Vector3 b) { }
    internal static void DrawWireSphere(Vector3 a, float r) { }
    internal static void DrawWireMesh(Mesh mesh) { }
    internal static void DrawWireCube(Vector3 a, Vector3 b) { }
    internal static void DrawCube(Vector3 a, Vector3 b) { }
}
