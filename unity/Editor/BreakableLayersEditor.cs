using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    /// <summary>The Inspector of a <see cref="BreakableLayers"/>. In the scene view an arrow stands on its front, with the name of the layer that goes there, and lines show where each layer ends.</summary>
    [CustomEditor(typeof(BreakableLayers))]
    [CanEditMultipleObjects]
    public sealed class BreakableLayersEditor : RuptureComponentEditor
    {
        static readonly Color Ink = new(1f, 0.45f, 0.05f);

        void OnSceneGUI()
        {
            var wall = (BreakableLayers)target;
            var mesh = wall.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying || Event.current.type != EventType.Repaint || !mesh || wall.layers.Count == 0) return;
            var front = wall.Front(mesh, out var box);
            float thick = Vector3.Dot(box.size, Geometry.Abs(front));
            var face = box.center + front * (thick * 0.5f);
            using var _ = new Handles.DrawingScope(Ink, Matrix4x4.TRS(wall.transform.position, wall.transform.rotation, Vector3.one));
            var before = Handles.zTest;
            Handles.zTest = CompareFunction.LessEqual;
            // (From in front of the face towards it: this is where the first layer goes.)
            float reach = Mathf.Max(HandleUtility.GetHandleSize(face), thick);
            var from = face + front * reach;
            float head = reach * 0.25f;
            Handles.DrawLine(from, face + front * head, 4f);
            Handles.ConeHandleCap(0, face + front * (head * 0.5f), Quaternion.LookRotation(-front), head, EventType.Repaint);
            Handles.zTest = before;
            Handles.Label(from, $"Front: {wall.layers[0].name}", EditorStyles.whiteBoldLabel);
            Ends(wall, face, front, thick, box);
        }

        // Where each layer ends.
        static void Ends(BreakableLayers wall, Vector3 face, Vector3 front, float thick, Bounds box)
        {
            float sides = 0f, at = 0f;
            for (int i = 0; i < wall.layers.Count; i++) if (i != wall.Core) sides += wall.layers[i].thickness;
            for (int i = 0; i < wall.layers.Count - 1; i++)
            {
                at += i == wall.Core ? Mathf.Max(0f, thick - sides) : wall.layers[i].thickness;
                Handles.DrawWireCube(face - front * at, Vector3.Scale(box.size, Vector3.one - Geometry.Abs(front)));
            }
        }
    }
}
