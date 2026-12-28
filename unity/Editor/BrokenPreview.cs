using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    /// <summary>The pieces of one <see cref="BreakableObject"/>, drawn in the scene view in the object's place: whole, cracked or torn apart, and what touches what.</summary>
    sealed class BrokenPreview
    {
        const float Cracked = 0.25f;          // of the slider: up to here the cracks open, beyond it the pieces tear apart

        static readonly Color Stone = new(0.86f, 0.83f, 0.76f), Cut = new(0.95f, 0.55f, 0.12f);
        static readonly Color LinkColour = new(0.3f, 1f, 0.45f, 0.9f), FixedColour = new(1f, 0.6f, 0.15f, 1f);

        readonly BreakableObject one;
        readonly HiddenRenderers standIn = new();
        readonly List<(Mesh mesh, MeshSlicer.Part.Arrays cut)> pieces = new();
        Vector3 middle;
        List<int>[] neighbours;
        bool[] anchored;

        /// <summary>Initializes a new instance of the <see cref="BrokenPreview"/> class. Nothing is cut yet.</summary>
        /// <param name="one">The object.</param>
        internal BrokenPreview(BreakableObject one) => this.one = one;

        /// <summary>Whether the pieces are not those of the object as it is set now.</summary>
        internal bool IsStale { get; set; } = true;

        /// <summary>Whether there is nothing to draw: a mesh that cannot be read, a skinned one, or a cut that failed.</summary>
        internal bool IsEmpty => pieces.Count == 0;

        /// <summary>Cuts the object as it is set now.</summary>
        internal void Rebuild()
        {
            Clear();
            IsStale = false;
            var cut = one.Cutting.CutToSave();
            neighbours = cut?.neighbours;
            anchored = cut != null ? one.Footing.Anchors(cut.arrays.Count, i => cut.arrays[i].vertices, i => cut.arrays[i].Centre) : null;
            if (cut == null || cut.arrays.Count == 0) return;
            foreach (var piece in cut.arrays)
            {
                var mesh = piece.ToMesh($"Preview piece {pieces.Count}");
                mesh.hideFlags = HideFlags.HideAndDontSave;
                pieces.Add((mesh, piece));
            }

            var all = pieces[0].mesh.bounds;
            foreach (var (mesh, _) in pieces) all.Encapsulate(mesh.bounds);
            middle = all.center;
        }

        /// <summary>Drops the pieces and draws the object itself again.</summary>
        internal void Drop()
        {
            ShowObject();
            Clear();
        }

        void Clear()
        {
            foreach (var (mesh, _) in pieces) if (mesh) Object.DestroyImmediate(mesh);
            pieces.Clear();
        }

        /// <summary>Draws the object itself.</summary>
        internal void ShowObject() => standIn.Show();

        /// <summary>No longer draws the object itself: its pieces stand in its place.</summary>
        internal void HideObject()
        {
            if (standIn.Any) return;
            var renderers = one.Sources.Along();
            if (one.TryGetComponent<Renderer>(out var own)) renderers.Add(own);
            standIn.Hide(renderers);
        }

        /// <summary>Draws the pieces.</summary>
        /// <param name="tear">0 whole, up to a quarter the cracks open, to 1 torn apart.</param>
        /// <param name="camera">The camera that sees them.</param>
        internal void Draw(float tear, Camera camera)
        {
            // The pieces are cut at their real size: placed without the object's scale.
            var root = Matrix4x4.TRS(one.transform.position, one.transform.rotation, Vector3.one);
            var size = Vector3.one * (1f - 0.07f * Mathf.Clamp01(tear / Cracked));
            float apart = Mathf.Clamp01((tear - Cracked) / (1f - Cracked));
            for (int i = 0; i < pieces.Count; i++)
            {
                var (mesh, cut) = pieces[i];
                Vector3 centre = mesh.bounds.center;
                var place = root * Matrix4x4.TRS(centre + (centre - middle) * (apart * 1.2f), Quaternion.AngleAxis(apart * 50f, Spin(i)), size) * Matrix4x4.Translate(-centre);
                // The cut faces in orange, so where it breaks reads at a glance.
                for (int part = 0; part < mesh.subMeshCount; part++)
                    PreviewDraw.Draw(mesh, part, place, PreviewDraw.Shade(cut.IsInside(part) ? Cut : Stone, i), camera);
            }
        }

        // A fixed tumbling axis for each piece, so the torn-apart view holds still.
        static Vector3 Spin(int i)
        {
            const float GoldenAngle = 2.399963f, GoldenShare = 0.618034f;
            float a = i * GoldenAngle, z = i * GoldenShare % 1f * 2f - 1f, r = Mathf.Sqrt(1f - z * z);
            return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a));
        }

        /// <summary>Draws a line between the pieces that touch (green) and a ball on those that are fixed (orange).</summary>
        internal void DrawLinks()
        {
            if (neighbours == null || neighbours.Length != pieces.Count) return;
            var t = one.transform;
            Vector3 World(int i) => t.position + t.rotation * pieces[i].mesh.bounds.center;
            var was = Handles.zTest;
            Handles.zTest = CompareFunction.Always;
            Handles.color = LinkColour;
            for (int i = 0; i < neighbours.Length; i++)
                foreach (int j in neighbours[i])
                    if (j > i) Handles.DrawLine(World(i), World(j));
            Handles.color = FixedColour;
            for (int i = 0; i < anchored.Length; i++)
            {
                if (!anchored[i]) continue;
                Vector3 at = World(i);
                Handles.SphereHandleCap(0, at, Quaternion.identity, HandleUtility.GetHandleSize(at) * 0.08f, EventType.Repaint);
            }

            Handles.zTest = was;
        }
    }
}
