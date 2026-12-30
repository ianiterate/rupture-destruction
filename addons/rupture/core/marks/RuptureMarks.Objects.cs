// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Marks on objects that are not a baked building, and on their pieces when they break.
    public partial class RuptureMarks
    {
        /// <summary>How much deeper than what was struck, its collider, that what is drawn may lie, m.</summary>
        internal const float Recess = 0.2f;

        readonly Dictionary<(Transform frame, Renderer shown), ObjectMarks> objects = new();
        readonly List<(Transform, Renderer)> gone = new();
        readonly List<MeshFilter> made = new();
        readonly List<Renderer> drawnBy = new();

        /// <summary>What bears marks and is no building (for the tests).</summary>
        internal IReadOnlyCollection<ObjectMarks> Bearers => objects.Values;

        bool PutOnObject(Collider on, in MarkOrder order)
        {
            MarkedMesh.Shown(on, order.point, drawnBy);
            if (drawnBy.Count == 0) return false;
            var look = LookOn(on, order, out var breakable);
            if (look == MarkLook.None) return false;
            var mark = PutOnAny(order, look, 0f) ?? PutOnAny(order, look, Recess);
            if (mark == null) return false;
            if (breakable) breakable.Cracks.Shot(order.point, order.calibre);
            all.AddLast(mark);
            KeepToMost();
            return true;
        }

        // On the first of them that is where it goes. Null: none is.
        Mark PutOnAny(in MarkOrder order, MarkLook look, float deeper)
        {
            foreach (var shown in drawnBy)
            {
                var mark = order.Make(look, GrainOf(shown), dice, out var stamp);
                if (deeper > 0f) stamp = stamp.Deeper(deeper);
                var frame = shown.transform;
                bool taken;
                if (!MarkedMesh.Read(shown, out var points, out var triangles)) taken = Bearer(frame, shown).TakeFlat(mark, stamp);
                else
                {
                    if (shown is SkinnedMeshRenderer skin) frame = MarkedMesh.BoneAt(skin, points, frame.InverseTransformPoint(order.point));
                    taken = Bearer(frame, shown).Take(mark, stamp, points, triangles);
                }

                if (taken) return mark;
            }

            return null;
        }

        ObjectMarks Bearer(Transform frame, Renderer shown)
        {
            if (!objects.TryGetValue((frame, shown), out var bearer)) objects[(frame, shown)] = bearer = new ObjectMarks(frame, shown);
            return bearer;
        }

        // What something is made of, as far as Rupture knows, and the object it is or is a piece of.
        static RuptureMaterial MatterOf(Collider on, out BreakableObject breakable)
        {
            breakable = on.TryGetComponent<RupturePiece>(out var piece) && piece.owner ? piece.owner : on.GetComponentInParent<BreakableObject>();
            if (breakable) return breakable.Material;
            var meltable = on.GetComponentInParent<MeltableObject>();
            if (meltable) return meltable.Matter;
            var dentable = on.GetComponentInParent<DentableObject>();
            return dentable ? dentable.material : null;
        }

        // (What only dents is metal, also when nobody says which.)
        static bool IsMetal(Collider on) => on.GetComponentInParent<DentableObject>();

        static MarkLook LookOn(Collider on, in MarkOrder order, out BreakableObject breakable)
        {
            var matter = MatterOf(on, out breakable);
            return !matter && order.look == MarkLook.Usual && IsMetal(on) ? MarkLook.Pierced : order.On(matter);
        }

        // The way its longest side runs, in the world: timber is cut along the grain.
        static Vector3 GrainOf(Renderer shown)
        {
            Vector3 size = Vector3.Scale(shown.localBounds.size, Geometry.Abs(shown.transform.lossyScale)), along = Vector3.zero;
            along[Geometry.Longest(size)] = 1f;
            return shown.transform.rotation * along;
        }

        void DrawObjects()
        {
            if (objects.Count == 0) return;
            using var perf = RupturePerf.Measure("Marks.Draw");
            foreach (var (key, one) in objects)
            {
                if (one.Lives) one.Draw();
                else gone.Add(key);
            }

            foreach (var key in gone) Forget(key);
            gone.Clear();
        }

        void Forget((Transform, Renderer) key)
        {
            if (!objects.Remove(key, out var one)) return;
            foreach (var (mark, _) in one.All) all.Remove(mark);
            one.Dispose();
        }

        // The keys of what bears marks and is drawn by a breakable object: its own mesh, and all that breaks along with it.
        bool FindBearers(BreakableObject target)
        {
            gone.Clear();
            if (objects.Count == 0) return false;
            var along = target.Sources.Along();
            foreach (var (key, one) in objects)
                if (one.Lives && (one.Shown == target.Sources.shown || along.Contains(one.Shown))) gone.Add(key);
            return gone.Count > 0;
        }

        /// <summary>What an object is drawn from has another shape, as when it is dented: the marks on it go along.</summary>
        /// <param name="filter">What holds its mesh.</param>
        internal static void Reshaped(MeshFilter filter)
        {
            if (!instance || instance.objects.Count == 0 || !filter.TryGetComponent<MeshRenderer>(out var shown) || !instance.objects.TryGetValue((shown.transform, shown), out var bearer)) return;
            MarkedMesh.Forget();
            if (MarkedMesh.Read(shown, out var points, out var triangles)) bearer.PressAnew(points, triangles, Recess);
        }

        /// <summary>A breakable object is put back whole: the marks on it are gone.</summary>
        /// <param name="target">The object.</param>
        internal static void Forget(BreakableObject target)
        {
            if (!instance || !instance.FindBearers(target)) return;
            foreach (var key in instance.gone) instance.Forget(key);
            instance.gone.Clear();
        }

        /// <summary>A breakable object leaves the scene to its pieces: each takes over its share of the marks on it.</summary>
        /// <param name="target">The object. All its pieces have been made.</param>
        internal static void HandOver(BreakableObject target)
        {
            if (!instance || !instance.FindBearers(target)) return;
            using var perf = RupturePerf.Measure("Marks.HandOver");
            var marks = instance;
            marks.made.Clear();
            foreach (var go in target.Maker.made) if (go) marks.made.AddRange(go.GetComponentsInChildren<MeshFilter>());
            foreach (var key in marks.gone)
            {
                var from = marks.objects[key];
                foreach (var (mark, _) in from.All) marks.HandOver(mark, mark.stamp.In(from.Frame), target.Dents.Shape != null);
                marks.Forget(key);
            }

            marks.gone.Clear();
            marks.made.Clear();
            marks.KeepToMost();
        }

        // (One that lies over a crack is on both sides of it from now on. Its parts are as old as it was.)
        // (bent: its surface may lie away from where it was struck.)
        void HandOver(Mark mark, MarkStamp inWorld, bool bent)
        {
            if (!HandOver(mark, inWorld) && bent) HandOver(mark, inWorld.Deeper(Recess));
        }

        // Whether anything bears it now.
        bool HandOver(Mark mark, MarkStamp inWorld)
        {
            bool taken = false;
            var place = all.Find(mark);
            var round = inWorld.Round;
            foreach (var filter in made)
            {
                if (!filter.TryGetComponent<MeshRenderer>(out var shown) || !shown.bounds.Intersects(round) || !MarkedMesh.Read(shown, out var points, out var triangles)) continue;
                var part = new Mark { look = mark.look, picture = mark.picture, born = mark.born };
                if (!Bearer(filter.transform, shown).Take(part, inWorld, points, triangles)) continue;
                if (place != null) all.AddBefore(place, part);
                else all.AddLast(part);
                taken = true;
            }

            return taken;
        }
    }
}
