using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// The Breakable Object inspector: what it is made of and how it breaks, with a preview. <b>Break preview</b>
    /// shows in the scene view how it will break, from whole to cracked to torn apart, and a handle
    /// in the scene view moves the point the cracks gather around.
    /// </summary>
    [CustomEditor(typeof(BreakableObject))]
    [CanEditMultipleObjects]
    public partial class BreakableObjectEditor : UnityEditor.Editor
    {
        // One slider: 0 whole, up to a quarter the cracks open, beyond that it tears apart.
        static float tear = 0.15f;
        // The Break preview slider is being dragged. The cut does not change with it, so a cut that is still
        // to be made is made at once and the pieces follow the slider, instead of waiting for the drag to end.
        static bool tearing;

        // One for each object selected.
        readonly Dictionary<BreakableObject, BrokenPreview> previews = new();

        // How big the pieces are. (The volume is measured once for each mesh and scale.)
        Mesh measured;
        Vector3 measuredScale;
        float measuredVolume;

        BreakableObject Breakable => (BreakableObject)target;

        void OnEnable() => Undo.undoRedoPerformed += MarkStale;

        void OnDisable()
        {
            Undo.undoRedoPerformed -= MarkStale;
            foreach (var preview in previews.Values) preview.Drop();
            previews.Clear();
        }

        void MarkStale()
        {
            foreach (var preview in previews.Values) preview.IsStale = true;
            SceneView.RepaintAll();
        }

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            RuptureProblems.Draw(targets);
            serializedObject.Update();
            var pattern = CommonPattern();
            DrawFields(pattern);
            if (serializedObject.ApplyModifiedProperties()) MarkStale();
            BakedSection();
            PlaySection();
            PreviewSection(pattern);
        }

        void PreviewSection(FracturePattern? pattern)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
            bool one = !serializedObject.isEditingMultipleObjects;
            if (one)
            {
                var mesh = ShownMesh.Of(Breakable.gameObject);
                if (!mesh)
                {
                    EditorGUILayout.HelpBox("The preview needs a Mesh Filter. A skinned mesh has none: it is cut in its rest pose or in the pose it holds, as Skinned Cut says.", MessageType.None);
                    return;
                }

                if (!mesh.isReadable)
                {
                    EditorGUILayout.HelpBox($"Its mesh {mesh.name} is not readable, so it cannot be cut. Tick Read/Write in the mesh's import settings.", MessageType.Warning);
                    return;
                }

                EditorGUILayout.LabelField(Describe(mesh, pattern));
            }

            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                PreviewSlider();
                LinksToggle();
                if (one && GUILayout.Button(new GUIContent("Save pieces as prefab", "The pieces as they are cut now, saved as a prefab with their meshes, materials and colliders.")))
                    SavePrefab(Breakable);
                AnotherPatternButton();
            }
        }

        static void PreviewSlider()
        {
            EditorGUI.BeginChangeCheck();
            tear = EditorGUILayout.Slider(new GUIContent("Break preview", "Shows in the scene view how it will break: 0 whole, then the cracks open, then the pieces tear apart."), tear, 0f, 1f);
            if (!EditorGUI.EndChangeCheck()) return;
            tearing = true;
            SceneView.RepaintAll();
        }

        // A new seed for every object selected.
        void AnotherPatternButton()
        {
            if (!GUILayout.Button(new GUIContent("Try another pattern", "A new seed: the same settings, cut another way."))) return;
            Undo.RecordObjects(targets, "Try another pattern");
            foreach (var one in targets)
            {
                ((BreakableObject)one).seed++;
                EditorUtility.SetDirty(one);
            }

            MarkStale();
        }

        // How many pieces, and about how big, for a quick sense of scale.
        string Describe(Mesh mesh, FracturePattern? pattern)
        {
            if (pattern.HasValue && !PatternRules.UsesCount(pattern.Value)) return $"{pattern.Value}: the pattern places its own cuts";
            if (Breakable.Pattern.StyleInUse.SizedByCell) return DescribeCells(mesh);
            Vector3 scale = Breakable.transform.lossyScale;
            if (measured != mesh || measuredScale != scale)
            {
                measured = mesh;
                measuredScale = scale;
                measuredVolume = MeshSlicer.Volume(mesh) * Mathf.Abs(scale.x * scale.y * scale.z);
            }

            string count = $"{Breakable.pieces} pieces";
            if (measuredVolume <= 0f) return count;
            float size = Mathf.Pow(measuredVolume / Mathf.Max(1, Breakable.pieces), 1f / 3f);
            return size >= 1f ? $"{count}, about {size:0.0} m across" : $"{count}, about {size * 100f:0} cm across";
        }

        void OnSceneGUI()
        {
            var one = Breakable;
            if (!one) return;
            HandlesOf(one);
            if (!previews.TryGetValue(one, out var preview)) previews[one] = preview = new BrokenPreview(one);
            if (tear <= 0f || Application.isPlaying)
            {
                preview.ShowObject();
                return;
            }

            // A cut of many pieces takes a moment: while a handle or a slider is being dragged the last
            // preview stays, and the new one is cut when the drag ends.
            bool dragging = GUIUtility.hotControl != 0;
            tearing &= dragging;
            if (preview.IsStale && (one.Pattern.PiecesToCome <= 60 || !dragging || tearing)) preview.Rebuild();
            if (preview.IsEmpty)
            {
                preview.ShowObject();
                return;
            }

            preview.HideObject();
            if (Event.current.type != EventType.Repaint) return;
            if (PreviewDraw.SceneCamera) preview.Draw(tear, PreviewDraw.SceneCamera);
            if (ShowLinks && one.holdTogether) preview.DrawLinks();
        }

        void HandlesOf(BreakableObject one)
        {
            if (Uses(one, FracturePattern.Custom)) PointHandles(one);
            if (Uses(one, FracturePattern.Slices)) SliceHandles(one);
            if (one.useBreakRegion) RegionHandle(one);
            if (one.ownStyle && one.Pattern.StyleInUse.SizedByCell) CellHandle(one);
            // The point the cracks gather round; for a web, its centre (in play, glass centres where struck).
            bool web = one.ownStyle && Uses(one, FracturePattern.Radial);
            if (web || (one.focusStrength > 0f && one.cutAhead)) FocusHandle(one);
        }

        // The point the cracks gather around: moved with a handle, its reach drawn round it.
        void FocusHandle(BreakableObject one)
        {
            var t = one.transform;
            var mesh = ShownMesh.Of(one.gameObject);
            Vector3 at = t.TransformPoint(one.focus);
            float reach = mesh ? Vector3.Scale(mesh.bounds.extents, t.lossyScale).magnitude * one.focusSize : 1f;
            var camera = PreviewDraw.SceneCamera;
            Handles.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            Handles.DrawWireDisc(at, camera ? camera.transform.forward : Vector3.up, reach);
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(at, Tools.pivotRotation == PivotRotation.Local ? t.rotation : Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(one, "Move where it breaks");
                one.focus = t.InverseTransformPoint(moved);
                MarkStale();
            }

            Handles.Label(at, "  breaks here", EditorStyles.whiteBoldLabel);
        }
    }
}
