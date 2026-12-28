using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The Slices pattern's cutting planes: drawn across the object in the scene view. Click a plane's dot to move and turn it.
    public partial class BreakableObjectEditor
    {
        int pickedSlice = -1;

        void SliceButtons(BreakableObject b)
        {
            EditorGUILayout.LabelField("Slices", $"{b.slices.Count}: each cuts right through");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Add slice", "A new cutting plane through the middle, picked so you can move it at once. The rotate tool (E) turns it; Delete removes it.")))
                {
                    Undo.RecordObject(b, "Add slice");
                    var mesh = ShownMesh.Of(b.gameObject);
                    Vector3 middle = mesh ? mesh.bounds.center : Vector3.zero;
                    Vector3 reach = mesh ? mesh.bounds.extents * 0.4f : Vector3.one * 0.2f;
                    var turn = Quaternion.Euler(Random.Range(-35f, 35f), Random.Range(0f, 180f), Random.Range(-35f, 35f));
                    b.slices.Add(new Pose(middle + Vector3.Scale(Random.insideUnitSphere, reach), turn));
                    pickedSlice = b.slices.Count - 1;
                    MarkStale();
                }
                using (new EditorGUI.DisabledScope(pickedSlice < 0 || pickedSlice >= b.slices.Count))
                    if (GUILayout.Button(new GUIContent("Remove slice", "Removes the slice picked in the scene view."))) RemovePickedSlice(b);
            }
        }

        void RemovePickedSlice(BreakableObject b)
        {
            Undo.RecordObject(b, "Remove slice");
            b.slices.RemoveAt(pickedSlice);
            pickedSlice = -1;
            MarkStale();
        }

        // Delete or Backspace with the scene view in focus removes what is picked.
        static bool DeletePressed()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || (e.keyCode != KeyCode.Delete && e.keyCode != KeyCode.Backspace)) return false;
            e.Use();
            return true;
        }

        void SliceHandles(BreakableObject b)
        {
            var t = b.transform;
            var mesh = ShownMesh.Of(b.gameObject);
            float reach = mesh ? Vector3.Scale(mesh.bounds.size, t.lossyScale).magnitude * 0.55f : 1f;
            for (int i = 0; i < b.slices.Count; i++) SliceHandle(b, i, t.TransformPoint(b.slices[i].position), t.rotation * b.slices[i].rotation, reach);
            if (pickedSlice >= 0 && pickedSlice < b.slices.Count && DeletePressed()) RemovePickedSlice(b);
        }

        void SliceHandle(BreakableObject b, int i, Vector3 at, Quaternion turn, float reach)
        {
            bool picked = i == pickedSlice;
            Vector3 u = turn * Vector3.right * reach, v = turn * Vector3.forward * reach;
            var corners = new[] { at - u - v, at + u - v, at + u + v, at - u + v };
            Handles.DrawSolidRectangleWithOutline(corners, new Color(1f, 0.55f, 0.12f, picked ? 0.18f : 0.08f), new Color(1f, 0.55f, 0.12f, picked ? 1f : 0.6f));
            float size = HandleUtility.GetHandleSize(at) * 0.08f;
            Handles.color = picked ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.55f, 0.12f);
            if (Handles.Button(at, Quaternion.identity, size, size * 1.2f, Handles.SphereHandleCap)) { pickedSlice = i; pickedPoint = -1; Repaint(); }
            if (picked) MoveSlice(b, i, at, turn);
        }

        // As Unity's own tools: the rotate tool turns it, any other moves it.
        void MoveSlice(BreakableObject b, int i, Vector3 at, Quaternion turn)
        {
            EditorGUI.BeginChangeCheck();
            Vector3 moved = at;
            Quaternion turned = turn;
            if (Tools.current == Tool.Rotate) turned = Handles.RotationHandle(turn, at);
            else moved = Handles.PositionHandle(at, Tools.pivotRotation == PivotRotation.Local ? turn : Quaternion.identity);
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(b, "Move slice");
            b.slices[i] = new Pose(b.transform.InverseTransformPoint(moved), Quaternion.Inverse(b.transform.rotation) * turned);
            MarkStale();
        }
    }
}
