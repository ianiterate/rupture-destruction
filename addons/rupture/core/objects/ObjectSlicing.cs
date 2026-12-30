// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>An object is cut along a plane or with a shape while the game runs: the parts take its place, each a breakable object of its own.</summary>
    sealed class ObjectSlicing
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSolid solid;
        readonly ObjectFooting footing;
        readonly ObjectSources sources;
        readonly PieceLooks looks;
        readonly PieceMaker maker;
        readonly BreakingAgain again;
        readonly WholeObject whole;

        static readonly IReadOnlyList<BreakableObject> NoParts = System.Array.Empty<BreakableObject>();
        // The cut that is being worked out on another thread, if there is one.
        Coroutine soon;
        // A part that is not convex keeps the convex blocks it collides as, so its parts can be given theirs.
        List<MeshSlicer.Part> blocks;
        // What a slice is cut from, kept between slices, and the size it had.
        CutBody solidBody;
        Vector3 wholeScale;
        // A part a blade has just made is not cut again until the blade's cooldown has passed.
        float noCutUntil, cooldown;
        // The blade that made it, which does not cut it again as long as it stays in that cut.
        BladeSlot slot;
        // The one that is cutting it now. Its teeth take along what lies on the cut, so a straight cut through something that stands is seen.
        RuptureBlade drawn;
        const float Drag = 0.3f, MostDrag = 0.9f;     // of its speed, and m/s

        /// <summary>Initializes a new instance of the <see cref="ObjectSlicing"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectSlicing(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            solid = target.Solid;
            footing = target.Footing;
            sources = target.Sources;
            looks = target.Looks;
            maker = target.Maker;
            again = target.Again;
            whole = target.Whole;
        }

        /// <summary>A blade passes through it: whether it cuts it.</summary>
        internal bool CutBy(in BladeCut cut)
        {
            if (target.IsBroken || Time.time < noCutUntil) return false;
            var blade = cut.Blade;
            if (slot != null && slot.Holds(cut)) return false;
            // Too thin to be worth cutting: the plane runs within the thinnest of its edge.
            if (blade.thinnestPart > 0f && sources.shown)
            {
                Bounds b = sources.shown.bounds;
                Vector3 e = b.extents, n = cut.Plane.normal;
                float reach = Mathf.Abs(n.x) * e.x + Mathf.Abs(n.y) * e.y + Mathf.Abs(n.z) * e.z;
                if (reach - Mathf.Abs(cut.Plane.GetDistanceToPoint(b.center)) < blade.thinnestPart) return false;
            }
            // A blade that moves through it must not hold up the frame; a cut asked for from code is made at once.
            cooldown = blade.cooldown;
            slot = new BladeSlot(cut);
            drawn = cut.Soon ? blade : null;
            return cut.Soon ? SliceSoon(cut.Plane, blade.pushApart) : Slice(cut.Plane, blade.pushApart).Count > 0;
        }

        /// <summary>Cuts it along a plane now, and pushes its two sides apart that fast, m/s. The parts, or none.</summary>
        internal IReadOnlyList<BreakableObject> Slice(Plane plane, float apart)
        {
            var local = Local(plane);
            var parts = ToSlice()?.Along(local);
            return parts != null ? Parted(parts, local, apart) : NoParts;
        }

        /// <summary>The same on another thread: the parts take its place a frame or two later. Returns whether the cut was started.</summary>
        internal bool SliceSoon(Plane plane, float apart)
        {
            if (soon != null || !target.isActiveAndEnabled) return false;
            var work = ToSlice();
            if (work == null) return false;
            var local = Local(plane);
            soon = target.StartCoroutine(PartWhenDone(() => work.Along(local), local, apart));
            return true;
        }

        /// <summary>Cuts it with a shape now. The parts that stay, or none.</summary>
        internal IReadOnlyList<BreakableObject> Cut(Mesh shape, Matrix4x4 shapeToWorld, ShapeCut mode)
        {
            var parts = ToSlice()?.With(Local(shape, shapeToWorld), mode);
            return parts != null ? Parted(parts, null, 0f) : NoParts;
        }

        /// <summary>The same on another thread.</summary>
        internal bool CutSoon(Mesh shape, Matrix4x4 shapeToWorld, ShapeCut mode)
        {
            if (soon != null || !target.isActiveAndEnabled) return false;
            var work = ToSlice();
            var planes = Local(shape, shapeToWorld);
            if (work == null || planes.Count == 0) return false;
            soon = target.StartCoroutine(PartWhenDone(() => work.With(planes, mode), null, 0f));
            return true;
        }

        // (along: in its own space, for it turns meanwhile, and the cut is worked out in that space.)
        IEnumerator PartWhenDone(System.Func<List<SlicedPart>> cut, Plane? along, float apart)
        {
            var work = Work.Run(cut);
            do yield return null; while (!work.IsCompleted);
            soon = null;
            if (work.IsFaulted) Debug.LogException(work.Exception, target);
            var parts = work.IsFaulted || target.IsBroken ? null : work.Result;
            if (parts != null) Parted(parts, along, apart);
            else target.TellSliced(NoParts);
        }

        /// <summary>A cut that is still being worked out never lands: the object is switched off, or put back.</summary>
        internal void CallOff()
        {
            if (soon != null) target.StopCoroutine(soon);
            soon = null;
        }

        // What a cut of it is worked out from. Null: it is broken, or its mesh cannot be read.
        SliceWork ToSlice()
        {
            if (target.IsBroken || (solid.slicedSolid == null && (!solid.Source || !solid.Source.isReadable))) return null;
            // (A skinned mesh is sliced in the pose it holds, whichever way it is cut for breaking.)
            if (solid.skinned && !solid.posed) solid.Pose();
            var from = solid.slicedSolid ?? (solid.skinned ? solid.Of(solid.Source, solid.Scale, out _) : solid.Shared());
            return new SliceWork(from, blocks, Body(), looks.Look, target.Volume);
        }

        // What it is cut from when it keeps its surface or is several solids, or null when a plain solid will do.
        CutBody Body()
        {
            if (sources.inherited != null) return sources.inherited;
            if (solidBody != null && wholeScale == solid.Scale && !solid.skinned) return solidBody;
            solidBody = null;
            if (!sources.KeepsSurface && (solid.skinned || !target.GetComponentInChildren<BreakableDecoration>())) return null;
            wholeScale = solid.Scale;
            var cut = sources.Body(solid.Source, solid.Scale);
            return solidBody = cut.Layered ? cut : null;
        }

        // A plane in that space.
        Plane Local(Plane plane)
        {
            var t = transform;
            Quaternion back = Quaternion.Inverse(t.rotation);
            return new Plane(back * plane.normal, back * (plane.ClosestPointOnPlane(t.position) - t.position));
        }

        // The planes round a shape in that space.
        List<Plane> Local(Mesh shape, Matrix4x4 shapeToWorld) => MeshSlicer.HullPlanes(shape, solid.Frame().inverse * shapeToWorld);

        // The parts take the object's place; a shape may leave none of it. (along: the plane that parts them, null for a shape. What
        // a plane parts still rests on its other side, unless it hangs. What a shape cuts free may hang in the air, so it is left awake to fall.)
        List<BreakableObject> Parted(List<SlicedPart> cut, Plane? along, float apart)
        {
            var parts = new List<BreakableObject>();
            Vector3 normal = along is { } plane ? transform.rotation * plane.normal : Vector3.zero;
            Vector3 drags = drawn ? Vector3.ClampMagnitude(Vector3.ProjectOnPlane(drawn.Moves, normal) * Drag, MostDrag) : Vector3.zero;
            looks.Forget();
            RuptureManager.BeginBreak();
            try
            {
                bool loose = target.body && !target.body.isKinematic;
                var held = loose ? new List<SlicedPart>() : cut.FindAll(c => footing.Holds(c, along));
                bool rests = !loose && apart <= 0f && along != null && held.Count == 0;
                foreach (var c in cut)
                {
                    var part = MakePart(c, $"{target.name} part {parts.Count + 1}");
                    var rb = SetOff(part, transform.TransformDirection(c.arrays.Centre), loose, (normal * ((c.side == 0 ? apart : -apart) * 0.5f)) + (!loose && (c.side == 0) == (normal.y > 0f) ? drags : Vector3.zero));
                    if (held.Contains(c)) rb.isKinematic = true;
                    else if (rests) rb.Sleep();
                    part.Dents.Inherit(target.Dents);
                    parts.Add(part);
                }

                target.IsBroken = true;
                whole.Hide();
            }
            finally { RuptureManager.EndBreak(); }
            drawn = null;
            target.TellSliced(parts);
            RuptureMarks.HandOver(target);
            again.HandOver();
            return parts;
        }

        // One part: a breakable object of its own, with this one's settings.
        BreakableObject MakePart(SlicedPart c, string called)
        {
            var a = c.arrays;
            var mesh = a.ToMesh(called);
            // (A part that is not convex collides as the blocks it is made of, and not as the hull round all of it.)
            var hulls = c.hulls.Count < 2 ? new List<Vector3[]> { c.hull } : c.hulls;
            var hull = MeshSlicer.Part.Arrays.HullMesh(mesh.name, hulls[0]);
            var go = new PieceMould(transform, sources.shown, transform.parent, 1, false).Next(mesh, hull, looks.Wear(a));
            maker.made.Add(go);
            go.SetActive(true);
            var meshes = MadeMeshes.On(go, mesh, hull);
            for (int i = 1; i < hulls.Count; i++) meshes.Use(AddHull(go, hulls[i]));
            var part = again.AddCopy(go, a.volume);
            again.HandDown(part, a, c.body);
            // It breaks as the whole of it would have there: along the same planes and points, into pieces of the same size.
            float share = a.volume / Mathf.Max(1e-9f, target.Volume);
            part.pieces = Mathf.Max(2, Mathf.RoundToInt(target.pieces * share));
            if (target.clusters > 0) part.clusters = Mathf.Max(1, Mathf.RoundToInt(target.clusters * share));
            part.dropInside = target.dropInside;
            part.points = target.points.ConvertAll(p => Vector3.Scale(p, solid.Scale));
            part.slices = target.slices.ConvertAll(p => new Pose(Vector3.Scale(p.position, solid.Scale), p.rotation));
            part.quietUntil = 0f;
            part.Solid.slicedSolid = c.solid;
            part.Slicing.blocks = c.blocks.Count > 1 ? c.blocks : null;
            part.Slicing.noCutUntil = Time.time + cooldown;
            part.Slicing.slot = slot?.Again();
            return part;
        }

        // One more convex collider. Returns the mesh made for it.
        static Mesh AddHull(GameObject go, Vector3[] corners)
        {
            var hull = MeshSlicer.Part.Arrays.HullMesh(go.name, corners);
            var collider = go.AddComponent<MeshCollider>();
            collider.cookingOptions = HullBaker.Cooking;
            // (Convex before the mesh, or the mesh is cooked twice: once as it is, once as a hull.)
            collider.convex = true;
            collider.sharedMesh = hull;
            return hull;
        }

        // It goes on as the object moved. A part of something that stood still is given a body too: it may hang in the air now, and
        // falls or rests. (from: its middle, seen from the object's place.)
        Rigidbody SetOff(BreakableObject part, Vector3 from, bool loose, Vector3 away)
        {
            var rb = PieceMaker.AddBody(part.gameObject, part.Solid.presetVolume * target.Material.density);
            part.gameObject.SetActive(true);
            Vector3 spin = loose ? target.body.angularVelocity : Vector3.zero;
            rb.linearVelocity = (loose ? target.body.linearVelocity : Vector3.zero) + Vector3.Cross(spin, from) + away;
            rb.angularVelocity = spin;
            maker.spawned.Add(rb);
            RuptureRecorder.Made(part.gameObject);
            return rb;
        }
    }
}
