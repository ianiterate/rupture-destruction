using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The Hexagon pattern with cells of a set size: how many there are, and a handle that moves the honeycomb.
    public partial class BreakableObjectEditor
    {
        // Not the orange of the cracks it lies among.
        static readonly Color CellColour = new(0.15f, 0.65f, 1f, 1f);

        // Whether the number of pieces does nothing for any of the selected objects.
        bool AllSizedByCell() => System.Array.TrueForAll(targets, t => ((BreakableObject)t).Pattern.StyleInUse.SizedByCell);

        static (Bounds bounds, FractureSettings settings) CellsOf(BreakableObject b, Mesh mesh)
        {
            Vector3 s = b.transform.lossyScale;
            var bounds = new Bounds(Vector3.Scale(mesh.bounds.center, s), Vector3.Scale(mesh.bounds.size, Geometry.Abs(s)));
            return (bounds, b.Pattern.StyleInUse.ToSettings(bounds));
        }

        string DescribeCells(Mesh mesh)
        {
            var (bounds, settings) = CellsOf(Breakable, mesh);
            float side = Fracture.HexagonSide(bounds, settings);
            string size = side >= 1f ? $"{side:0.00} m" : $"{side * 100f:0.#} cm";
            return $"About {Fracture.HexagonCount(bounds, settings)} cells, {size} a side" + (side > settings.cellSize * 1.0001f ? " (as small as they can be)" : "");
        }

        // The cell the honeycomb is counted from: drawn on the object, and moved with a handle.
        void CellHandle(BreakableObject b)
        {
            if (!b.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return;
            var (bounds, settings) = CellsOf(b, filter.sharedMesh);
            var t = b.transform;
            var place = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
            Vector3 axis = settings.AxisVector;
            // On the side that faces the camera.
            var camera = SceneView.currentDrawingSceneView ? SceneView.currentDrawingSceneView.camera : null;
            float face = camera && Vector3.Dot(place.inverse.MultiplyPoint3x4(camera.transform.position) - bounds.center, axis) < 0f ? -1f : 1f;
            Vector3 middle = b.style.offset;
            middle += axis * (Vector3.Dot(bounds.center + bounds.extents * face, axis) - Vector3.Dot(middle, axis));
            var corners = Fracture.HexagonAt(middle, Fracture.HexagonSide(bounds, settings), settings);
            Handles.color = CellColour;
            for (int i = 0; i < corners.Length; i++)
                Handles.DrawAAPolyLine(6f, place.MultiplyPoint3x4(corners[i]), place.MultiplyPoint3x4(corners[(i + 1) % corners.Length]));
            // The grip is on a corner, clear of the object's own Move arrows, and slides over the face.
            Vector3 corner = corners[1], grip = place.MultiplyPoint3x4(corner);
            float size = HandleUtility.GetHandleSize(grip) * 0.1f;
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.Slider2D(grip, t.rotation * (axis * face), t.rotation * (corners[2] - corners[5]).normalized,
                t.rotation * Vector3.Cross(axis, corners[2] - corners[5]).normalized, size, Handles.SphereHandleCap, 0f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(b, "Move the cells");
                Vector3 by = place.inverse.MultiplyPoint3x4(moved) - corner;
                b.style.offset += by - axis * Vector3.Dot(by, axis);
                EditorUtility.SetDirty(b);
                MarkStale();
            }
        }
    }
}
