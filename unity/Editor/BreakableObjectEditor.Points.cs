using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The Custom pattern's points: red dots in the scene view, one piece round each. Click a dot to move it.
    public partial class BreakableObjectEditor
    {
        int pickedPoint = -1;

        void PointButtons(BreakableObject b)
        {
            EditorGUILayout.LabelField("Points", $"{b.points.Count}: one piece round each");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Add point", "A new point near the middle, picked so you can move it at once.")))
                {
                    Undo.RecordObject(b, "Add point");
                    var mesh = ShownMesh.Of(b.gameObject);
                    Vector3 middle = mesh ? mesh.bounds.center : Vector3.zero;
                    Vector3 reach = mesh ? mesh.bounds.extents * 0.5f : Vector3.one * 0.25f;
                    b.points.Add(middle + Vector3.Scale(Random.insideUnitSphere, reach));
                    pickedPoint = b.points.Count - 1;
                    MarkStale();
                }
                using (new EditorGUI.DisabledScope(pickedPoint < 0 || pickedPoint >= b.points.Count))
                    if (GUILayout.Button(new GUIContent("Remove point", "Removes the point picked in the scene view."))) RemovePickedPoint(b);
            }
        }

        void RemovePickedPoint(BreakableObject b)
        {
            Undo.RecordObject(b, "Remove point");
            b.points.RemoveAt(pickedPoint);
            pickedPoint = -1;
            MarkStale();
        }

        void PointHandles(BreakableObject b)
        {
            var t = b.transform;
            for (int i = 0; i < b.points.Count; i++)
            {
                Vector3 world = t.TransformPoint(b.points[i]);
                float size = HandleUtility.GetHandleSize(world) * 0.08f;
                Handles.color = i == pickedPoint ? new Color(1f, 0.85f, 0.2f) : new Color(0.9f, 0.15f, 0.1f);
                if (Handles.Button(world, Quaternion.identity, size, size * 1.2f, Handles.SphereHandleCap)) { pickedPoint = i; pickedSlice = -1; Repaint(); }
                if (i != pickedPoint) continue;
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.PositionHandle(world, Tools.pivotRotation == PivotRotation.Local ? t.rotation : Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(b, "Move point");
                    b.points[i] = t.InverseTransformPoint(moved);
                    MarkStale();
                }
            }
            if (pickedPoint >= 0 && pickedPoint < b.points.Count && DeletePressed()) RemovePickedPoint(b);
        }
    }
}
