// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// The bullet marks on a baked building. Each is cut up along the pieces it lies on when it is made, whether the element has
    /// broken into them yet or not, so whatever breaks off takes its share along and nothing has to be worked out in a collapse.
    /// </summary>
    sealed class BuildingMarks : IMarked, System.IDisposable
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly BuildingDebris debris;
        readonly PieceCracks cracked;
        readonly BuildingBends bendLook;

        const float Recess = RuptureMarks.Recess;

        // What of a mark is on one piece, in the building's own space.
        sealed class Share
        {
            public Mark mark;
            public int piece, ride;     // ride: what the piece goes with (Standing, or the number of a body), or Gone
            public MarkCorner[] corners;
            public int bent;            // how often what it is on was bent, as it is drawn now
        }

        readonly List<Share> shares = new();
        readonly Dictionary<int, MarkMesh> meshes = new();      // by what they go with
        readonly HashSet<int> stale = new();                    // those that are to be made anew
        static readonly MarkPress press = new();

        /// <summary>Initializes a new instance of the <see cref="BuildingMarks"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingMarks(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            bodies = building.bodies;
            debris = building.debris;
            cracked = building.cracked;
            bendLook = building.bendLook;
        }

        /// <summary>How many pieces bear part of a mark (for the tests).</summary>
        internal int Shares => shares.Count;

        /// <summary>What the pieces that bear marks go with: standing, a body's number, or gone (for the tests).</summary>
        internal IEnumerable<int> Rides { get { foreach (var share in shares) yield return RideNow(share); } }

        /// <summary>Leaves a mark on it.</summary>
        /// <param name="on">The collider that was struck: of what stands, or of a part that came loose.</param>
        /// <param name="order">The mark that is asked for.</param>
        /// <param name="dice">For how it falls out.</param>
        /// <returns>The mark, or null if nothing there takes one.</returns>
        internal Mark Take(Collider on, in MarkOrder order, Dice dice)
        {
            if (building.replay != null) return null;
            int struck = StruckBy(on, order.point, out int ride, out var frame, out var back);
            if (struck < 0) return null;
            var look = order.On(pieces.MatterOf(struck));
            if (look == MarkLook.None) return null;
            var mark = order.Make(look, frame.MultiplyVector(GrainOf(struck)), dice, out var stamp);
            mark.stamp = stamp.In(back);
            mark.under = Under(mark.stamp, ride);
            if (!Press(mark, order, mark.stamp, ride) && !Press(mark, order, stamp.Deeper(Recess).In(back), ride)) return null;
            mark.on = this;
            stale.Add(ride);
            Vector3 at = back.MultiplyPoint3x4(order.point);
            int piece = PieceUnder(mark, at);
            if (ride == Standing && piece >= 0) cracked.Shot(piece, order.calibre, at);
            return mark;
        }

        /// <summary>What it is made of at a point of one of its colliders. Null: there is nothing of it there.</summary>
        internal RuptureMaterial MatterAt(Collider on, Vector3 point)
        {
            int struck = building.replay != null ? -1 : StruckBy(on, point, out _, out _, out _);
            return struck < 0 ? null : pieces.MatterOf(struck);
        }

        // The piece that was struck, what it goes with, and where that is.
        int StruckBy(Collider on, Vector3 point, out int ride, out Matrix4x4 frame, out Matrix4x4 back)
        {
            var body = on.GetComponentInParent<BakedBody>();
            ride = body && body.active && body.building == building ? body.id : Standing;
            frame = ride == Standing ? building.transform.localToWorldMatrix : body.Frame;
            back = frame.inverse;
            return Nearest(back.MultiplyPoint3x4(point), ride);
        }

        // On how many of the others that go with the same thing a new one lies. (The shares of one follow each other.)
        int Under(in MarkStamp stamp, int ride)
        {
            int under = 0;
            Mark last = null;
            foreach (var share in shares)
            {
                if (share.ride != ride || share.mark == last) continue;
                last = share.mark;
                if (stamp.LiesOn(last.stamp)) under++;
            }

            return under;
        }

        // The piece in the middle of a mark that was just made.
        int PieceUnder(Mark mark, Vector3 at)
        {
            int found = -1;
            float best = float.PositiveInfinity;
            for (int i = shares.Count - 1; i >= 0 && shares[i].mark == mark; i--)
            {
                float far = (pieces.centre[shares[i].piece] - at).sqrMagnitude;
                if (far >= best) continue;
                best = far;
                found = shares[i].piece;
            }

            return found;
        }

        // The element at a point, among those that go with something. (Of a wall and the pane in it, the pane: the smaller of the two.)
        int Nearest(Vector3 at, int ride)
        {
            int found = -1;
            float best = Recess * Recess, size = float.PositiveInfinity;
            for (int m = 0; m < structure.elements.Length; m++)
            {
                if (pieces.elementState[m] != ride && pieces.elementState[m] != ElementBroken) continue;
                var box = structure.elements[m].bounds;
                float far = Mathf.Max(1e-4f, box.SqrDistance(at));      // (a centimetre is as good as touching)
                if (far > best) continue;
                float volume = Geometry.Volume(box);
                if (far >= best && volume >= size) continue;
                if (!GoesWith(m, ride)) continue;
                best = far; size = volume; found = m;
            }

            return found;
        }

        bool GoesWith(int m, int ride)
        {
            if (pieces.elementState[m] == ride) return true;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] == ride) return true;
            return false;
        }

        // The way its longest side runs, in the building's space: timber is cut along the grain.
        Vector3 GrainOf(int m)
        {
            var to = structure.elements[m].toStructure;
            Vector3 size = Vector3.Scale(structure.shapes[structure.elements[m].shape].bounds.size, to.lossyScale), along = Vector3.zero;
            along[Geometry.Longest(size)] = 1f;
            return to.MultiplyVector(along);
        }

        // Onto every piece it reaches that goes with what was struck, as long as it looks the same on it: a star in a pane does not run on over the wall.
        bool Press(Mark mark, in MarkOrder order, MarkStamp stamp, int ride)
        {
            int had = shares.Count;
            var round = stamp.Round;
            press.Begin(stamp, mark.Laid);
            for (int m = 0; m < structure.elements.Length; m++)
            {
                bool whole = pieces.elementState[m] == ride;
                if ((!whole && pieces.elementState[m] != ElementBroken) || !structure.elements[m].bounds.Intersects(round) || order.On(pieces.MatterOf(m)) != mark.look) continue;
                PressOnto(m, whole, mark, round, ride);
            }

            return shares.Count > had;
        }

        void PressOnto(int m, bool whole, Mark mark, Bounds round, int ride)
        {
            var e = structure.elements[m];
            var shape = structure.shapes[e.shape];
            var decoration = debris.DecorationOf(e.decoration);
            if (!RubbleGeometry.TryGet(shape.pieceMesh, out var drawn)) return;
            for (int k = 0; k < shape.pieces.Length; k++)
            {
                int g = e.firstPiece + k;
                var p = shape.pieces[k];
                if ((!whole && pieces.state[g] != ride) || (decoration == null && !Geometry.Across(p.bounds, e.toStructure).Intersects(round))) continue;
                if (p.subMeshSurface >= 0) press.Onto(drawn.points, drawn.triangles[p.subMeshSurface], e.toStructure);
                if (!whole && p.subMeshInside >= 0) press.Onto(drawn.points, drawn.triangles[p.subMeshInside], e.toStructure);
                if (decoration != null && RubbleGeometry.TryGet(decoration.mesh, out var trim))
                    for (int i = decoration.firstPart[k]; i < decoration.firstPart[k + 1]; i++) press.Onto(trim.points, trim.triangles[decoration.materials.Length + i], e.toStructure);
                if (press.Empty) continue;
                shares.Add(new Share { mark = mark, piece = g, ride = ride, corners = press.Take() });
                mark.shares++;
            }
        }

        /// <inheritdoc />
        public void Drop(Mark mark)
        {
            for (int i = shares.Count - 1; i >= 0; i--)
            {
                if (shares[i].mark != mark) continue;
                stale.Add(shares[i].ride);
                shares.RemoveAt(i);
            }
        }

        /// <summary>Every frame: each mark is drawn where the piece it is on is now.</summary>
        internal void Draw(Matrix4x4 root)
        {
            if (shares.Count == 0 && meshes.Count == 0) return;
            using var perf = RupturePerf.Measure("Marks.Draw");
            Follow();
            foreach (var (ride, mesh) in meshes)
                if (FrameOf(ride, root, out var frame)) mesh.Draw(frame, building.layer);
        }

        bool FrameOf(int ride, Matrix4x4 root, out Matrix4x4 frame)
        {
            if (building.replay != null) return building.replay.FrameOf(ride, root, out frame);
            frame = ride == Standing ? root : bodies.all[ride].Frame;
            return true;
        }

        /// <summary>What lies still for good becomes part of the rubble, with the marks on it.</summary>
        /// <param name="body">The part that is merged.</param>
        /// <param name="batch">What it is merged into.</param>
        /// <param name="frame">Where it lies.</param>
        internal void Hand(BakedBody body, RubbleField.Batch batch, Matrix4x4 frame)
        {
            if (shares.Count == 0) return;
            Follow();
            if (meshes.TryGetValue(body.id, out var mesh)) mesh.Hand(batch, frame);
        }

        // Finds what has come loose or gone since, and makes the meshes of those marks anew.
        void Follow()
        {
            for (int i = shares.Count - 1; i >= 0; i--)
            {
                var share = shares[i];
                int now = RideNow(share);
                if (now != share.ride)
                {
                    stale.Add(share.ride);
                    stale.Add(now);
                    share.ride = now;
                }

                int bent = bendLook.ChangesOf(pieces.elementOf[share.piece]);
                if (bent != share.bent) { share.bent = bent; stale.Add(now); }

                // (What is on a recording can be seen again, and what lies in rubble that can break again can come back.)
                if (now != Gone || building.tapes > 0 || pieces.MayComeBack(share.piece)) continue;
                shares.RemoveAt(i);
                if (--share.mark.shares == 0) RuptureMarks.Lost(share.mark);
            }

            foreach (int ride in stale) Make(ride);
            stale.Clear();
        }

        int RideNow(Share share)
        {
            int m = pieces.elementOf[share.piece];
            if (building.replay != null) return building.replay.Shows(share.mark.born) ? building.replay.RideOf(m, share.piece) : Gone;
            int with = pieces.elementState[m];
            return with == ElementBroken ? pieces.state[share.piece] : with;
        }

        void Make(int ride)
        {
            MarkMesh.Begin();
            if (ride != Gone) foreach (var share in shares) if (share.ride == ride) MarkMesh.Add(bendLook.Along(pieces.elementOf[share.piece], share.corners), share.mark.InGlass);
            bool had = meshes.TryGetValue(ride, out var mesh);
            if (MarkMesh.Nothing)
            {
                if (had) mesh.Dispose();
                meshes.Remove(ride);
                return;
            }

            if (!had) meshes[ride] = mesh = new MarkMesh();
            mesh.End();
        }

        /// <summary>None of them are left: the building is put back whole.</summary>
        internal void Forget()
        {
            foreach (var share in shares) if (--share.mark.shares == 0) RuptureMarks.Lost(share.mark);
            shares.Clear();
            Dispose();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var mesh in meshes.Values) mesh.Dispose();
            meshes.Clear();
            stale.Clear();
        }
    }
}
