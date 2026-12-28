// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A cutter with a shape of its own: put it where the cut should be and call <see cref="Cut()"/> (or tick
    /// Cut At Start). Every <see cref="BreakableObject"/> its shape reaches is cut with it: a hole carved out,
    /// both sides kept as parts, or only the inside kept. The shape is any convex mesh (a box, a cylinder, a
    /// wedge), by default the mesh of its own Mesh Filter, placed, turned and scaled as this object is. A baked
    /// building loses the pieces in the shape's box. The same as <see cref="BreakableObject.Cut(Mesh, Matrix4x4, ShapeCut)"/>, as a
    /// component drawn in the scene view.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Cutter")]
    [HelpURL(Manual.Components + "RuptureCutter.md")]
    public class RuptureCutter : RuptureComponent
    {
        /// <inheritdoc />
        public override string Hint => "Cuts every Breakable Object its shape reaches when Cut is called, or by itself with Cut At Start. The orange shape in the scene view is what is cut out.";

        /// <inheritdoc />
        public override string Status => $"{Cuts} cuts made";

        /// <summary>The shape that cuts: a convex, readable mesh. Empty: the mesh of this object's own Mesh Filter.</summary>
        [Tooltip("The shape that cuts: a convex, readable mesh. Empty: the mesh of this object's own Mesh Filter.")]
        public Mesh shape;
        /// <summary>What the cut leaves: both sides as parts, a hole where the shape was, or only what was inside it.</summary>
        [Tooltip("What the cut leaves. Split: both sides as parts. Carve: a hole where the shape was. Keep: only what was inside it.")]
        public ShapeCut mode = ShapeCut.Carve;
        /// <summary>Cut as the scene starts.</summary>
        [Tooltip("Cut as the scene starts.")]
        public bool cutAtStart;
        /// <summary>Work the cuts out on another thread, so a large one does not hold up the frame: the parts appear a frame or two later.</summary>
        [Tooltip("Work the cuts out on another thread, so a large one does not hold up the frame: the parts appear a frame or two later.")]
        public bool offTheFrame;
        /// <summary>Take the pieces in the shape's box out of baked buildings too (not with Keep).</summary>
        [Tooltip("Take the pieces in the shape's box out of baked buildings too (not with Keep).")]
        public bool cutBuildings = true;
        /// <summary>The cutter cuts only things on these layers.</summary>
        [Tooltip("The cutter cuts only things on these layers.")]
        public LayerMask cutLayers = ~0;
        /// <summary>Stop drawing this object's own mesh in play: the shape is a tool, not scenery.</summary>
        [Tooltip("Stop drawing this object's own mesh in play: the shape is a tool, not scenery.")]
        public bool hideInPlay = true;

        /// <summary>Raised after <see cref="Cut()"/>: the cutter, and how many things it cut.</summary>
        public event System.Action<RuptureCutter, int> CutMade;

        /// <summary>How many things the cutter has cut.</summary>
        public int Cuts { get; private set; }

        /// <summary>The mesh that cuts: <see cref="shape"/>, or this object's own.</summary>
        public Mesh Shape => shape ? shape : ShownMesh.Of(gameObject);

        readonly List<BreakableObject> reached = new();

        void Start()
        {
            if (hideInPlay && TryGetComponent<MeshRenderer>(out var drawn)) drawn.enabled = false;
            if (cutAtStart) Cut();
        }

        /// <summary>Cut everything the shape reaches, now, wherever the cutter is.</summary>
        /// <returns>How many things were cut.</returns>
        public int Cut()
        {
            var mesh = Shape;
            if (!CanCut(mesh)) return 0;
            int cut = CutObjects(mesh);
            if (cutBuildings && mode != ShapeCut.Keep) cut += CutBuildings(mesh);
            Cuts += cut;
            CutMade?.Invoke(this, cut);
            return cut;
        }

        /// <summary>Cut one object with the shape, now, wherever the cutter is.</summary>
        /// <param name="target">The object to cut.</param>
        /// <returns>The parts that stay, or an empty list if nothing was cut.</returns>
        public IReadOnlyList<BreakableObject> Cut(BreakableObject target)
        {
            var mesh = Shape;
            if (!target || !CanCut(mesh)) return System.Array.Empty<BreakableObject>();
            var parts = target.Cut(mesh, transform.localToWorldMatrix, mode);
            if (target.IsBroken) Cuts++;
            return parts;
        }

        // Whether it has a shape that cuts. Says why not.
        bool CanCut(Mesh mesh)
        {
            if (mesh && mesh.isReadable) return true;
            Debug.LogWarning($"{name}: " + (mesh ? $"its shape {mesh.name} is not readable, so it cuts nothing. Tick Read/Write in the mesh's import settings." : "it has no shape to cut with: give it one, or a Mesh Filter."), this);
            return false;
        }

        int CutObjects(Mesh mesh)
        {
            Matrix4x4 at = transform.localToWorldMatrix;
            Bounds box = Geometry.Seen(mesh.bounds, at);
            // (Listed first: a cut makes new Breakable Objects, which this cut must not meet.)
            reached.Clear();
            foreach (var one in BreakableObject.Everything)
                if (one && !one.IsBroken && Takes(one.gameObject) && one.TryGetComponent<Renderer>(out var drawn) && drawn.bounds.Intersects(box)) reached.Add(one);
            int cut = 0;
            foreach (var one in reached)
                if (offTheFrame ? one.CutSoon(mesh, at, mode) : one.Cut(mesh, at, mode).Count > 0 || one.IsBroken) cut++;
            return cut;
        }

        int CutBuildings(Mesh mesh)
        {
            var t = transform;
            Vector3 middle = t.TransformPoint(mesh.bounds.center), half = Vector3.Scale(mesh.bounds.extents, Geometry.Abs(t.lossyScale));
            int cut = 0;
            foreach (var building in BakedBuilding.All)
                if (building && Takes(building.gameObject) && building.RemoveBox(middle, t.rotation, half) > 0f) cut++;
            return cut;
        }

        bool Takes(GameObject go) => (cutLayers.value & (1 << go.layer)) != 0;

        void OnDrawGizmos()
        {
            var mesh = Shape;
            if (!mesh) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            Gizmos.DrawWireMesh(mesh);
        }
    }
}
