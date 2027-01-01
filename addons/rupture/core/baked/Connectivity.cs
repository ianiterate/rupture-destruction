// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What hangs together in a baked building: what nothing holds up any more falls as a part of its own, and a part that lost
    /// pieces may be several.
    /// </summary>
    sealed class Connectivity
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingSections sections;
        readonly BuildingBodies bodies;
        readonly PartShapes partShapes;
        readonly BuildingDebris debris;

        readonly Dictionary<int, int> partCount = new();
        /// <summary>Which way the next part to come off goes over, in the world, and how fast it starts to, rad/s.</summary>
        internal Vector3 pendingLean;
        /// <summary>The height at which that part comes off, m, in the world.</summary>
        internal float pendingLeanHeight;
        /// <summary>From the edge it goes over to the middle of what goes, m, or zero.</summary>
        internal Vector3 pendingArm;
        const float KeepsItsFoot = 0.85f;       // of its mass: a part that loses more at once has snapped

        /// <summary>Initializes a new instance of the <see cref="Connectivity"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal Connectivity(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            sections = building.sections;
            bodies = building.bodies;
            partShapes = building.partShapes;
            debris = building.debris;
        }

        /// <summary>Whatever is no longer joined to the ground, through standing pieces, falls: one body per connected part.</summary>
        internal void Solve()
        {
            using var perf = RupturePerf.Measure("Baked.SolveSupport");
            int held = links.MarkHeld();
            building.brickRest.Unmark(held);
            using var kept = ListPool<int>.Get(out var island);
            for (int g = 0; g < links.mark.Length; g++)
            {
                if (pieces.state[g] != Standing || links.mark[g] == held) continue;
                island.Clear();
                links.Follow(g, held, island);
                Detach(island);
            }
        }

        // Standing pieces leave the building as one falling body; past the limit on bodies, as debris.
        void Detach(List<int> island)
        {
            using var perf = RupturePerf.Measure("Baked.Detach");
            BreakThoseLeft(island);
            var body = bodies.Spawn(transform.position, transform.rotation, island.Count > BakedBody.SmallPart);
            foreach (int g in island)
            {
                pieces.StandingCount--;
                pieces.standingMass -= pieces.mass[g];
                if (body != null) GoWith(body, g);
                else Crumble(g);
            }

            if (body == null) return;
            bodies.Rebuild(body);
            building.fieldDrive.ComesOff(body, island, building.damage);
            StandsOnItsFoot(body);
            if (BakedBuilding.FrozenBodies > 0) BakedBuilding.WakeAbove(body.Centre, body.radius);   // settled rubble lying on what has just let go
            if (pendingLean != Vector3.zero && island.Count > 20 && body.Centre.y > pendingLeanHeight) StartTurning(body);
        }

        /// <summary>
        /// Whole elements go on as one body of their own, out of what stands or of the part they all ride (which has to be split up
        /// after that). Null: there is no body left for them.
        /// </summary>
        internal BakedBody LeaveWhole(List<int> elements)
        {
            int from = pieces.elementState[elements[0]], count = 0;
            foreach (int m in elements) count += structure.PieceCountOf(m);
            var at = from >= 0 ? bodies.all[from].transform : transform;
            var body = bodies.Spawn(at.position, at.rotation, count > BakedBody.SmallPart);
            if (body == null) return null;
            if (from >= 0) bodies.Unfreeze(bodies.all[from]);
            else pieces.supportDirty = true;
            foreach (int m in elements)
            {
                if (from >= 0) bodies.all[from].elements.Remove(m);
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++)
                {
                    if (from >= 0) { MoveTo(body, g, true); continue; }
                    pieces.StandingCount--;
                    pieces.standingMass -= pieces.mass[g];
                    GoWith(body, g);
                }
            }

            bodies.Rebuild(body);
            return body;
        }

        // A whole element of which only some pieces are leaving is in pieces from now on.
        void BreakThoseLeft(List<int> island)
        {
            partCount.Clear();
            foreach (int g in island)
            {
                partCount.TryGetValue(pieces.elementOf[g], out int count);
                partCount[pieces.elementOf[g]] = count + 1;
            }

            foreach (var (m, count) in partCount)
                if (pieces.elementState[m] == ElementStanding && count < structure.PieceCountOf(m)) BreakElement(m);
        }

        // A standing piece is part of a falling body from now on. (Of a whole element all pieces are here, for they hold each other: it rides whole.)
        void GoWith(BakedBody body, int g)
        {
            int m = pieces.elementOf[g];
            pieces.Put(g, body.id);
            if (pieces.elementState[m] == ElementStanding)
            {
                pieces.PutElement(m, body.id);
                body.elements.Add(m);
                sections.Vacate(m);
            }
            else if (pieces.elementState[m] == ElementBroken)
            {
                body.pieces.Add(g);
                sections.ReleaseCollider(g);
            }
        }

        // There is no body for a standing piece: it comes down as debris.
        void Crumble(int g)
        {
            int m = pieces.elementOf[g];
            debris.AsDebris(g, Standing, Vector3.zero, transform.TransformPoint(pieces.centre[g]) + Vector3.up);
            sections.ReleaseCollider(g);
            sections.Vacate(m);
            if (pieces.elementState[m] == ElementStanding) pieces.PutElement(m, ElementBroken);
            pieces.Put(g, Gone);
        }

        // Come off a storey that gave way on one side, it starts turning over that side: about the level it left, not about its own middle.
        void StartTurning(BakedBody body)
        {
            Vector3 arm = pendingArm != Vector3.zero ? pendingArm : new Vector3(0f, body.Centre.y - pendingLeanHeight, 0f);
            body.rb.angularVelocity = Vector3.Cross(Vector3.up, pendingLean.normalized) * pendingLean.magnitude;
            body.rb.linearVelocity = Vector3.Cross(body.rb.angularVelocity, arm);
            pendingLean = pendingArm = Vector3.zero;
        }

        /// <summary>The next part to come off just falls.</summary>
        internal void ForgetTurning()
        {
            pendingLean = pendingArm = Vector3.zero;
            pendingLeanHeight = 0f;
        }

        /// <summary>A body that lost pieces may be in several parts now: the largest stays, the others become bodies of their own.</summary>
        internal void Resplit(BakedBody body)
        {
            using var perf = RupturePerf.Measure("Baked.Resplit");
            if (!body.active) return;
            if (body.elements.Count == 0 && body.pieces.Count == 0) { bodies.Release(body); return; }
            using (ListPool<List<int>>.Get(out var islands))
            {
                FindIslands(body, islands);
                if (islands.Count > 1)
                {
                    islands.Sort((x, y) => y.Count.CompareTo(x.Count));
                    BodyBudget.ComingApart = body;
                    for (int i = 1; i < islands.Count; i++) PartFrom(body, islands[i]);
                    BodyBudget.ComingApart = null;
                }

                foreach (var island in islands) ListPool<int>.Release(island);
            }

            Vector3 v = body.rb.linearVelocity, w = body.rb.angularVelocity;
            float whole = body.rb.mass;
            bodies.Rebuild(body);
            body.firm = false;
            if (body.rb.mass < KeepsItsFoot * whole) body.onFoot = false;   // (it has snapped)
            body.rb.linearVelocity = v; body.rb.angularVelocity = w;
        }

        // The parts a body is in now: what still hangs together in it. (From the pool of lists, for the caller to give back.)
        void FindIslands(BakedBody body, List<List<int>> islands)
        {
            int stamp = links.NewMark();
            using var kept = ListPool<int>.Get(out var content);
            bodies.AddPieces(body, content);
            foreach (int start in content)
            {
                if (links.mark[start] == stamp) continue;
                var island = ListPool<int>.Get();
                links.Follow(start, stamp, island);
                islands.Add(island);
            }
        }

        // A part of a loose body goes on as a body of its own, as it was moving; past the limit on bodies, as debris.
        void PartFrom(BakedBody body, List<int> island)
        {
            var part = bodies.Spawn(body.transform.position, body.transform.rotation, island.Count > BakedBody.SmallPart);
            foreach (int g in island)
            {
                int m = pieces.elementOf[g];
                bool whole = pieces.elementState[m] == body.id;
                if (whole) body.elements.Remove(m);
                else body.pieces.Remove(g);
                if (part != null) { MoveTo(part, g, whole); continue; }
                if (whole) pieces.PutElement(m, ElementBroken);
                debris.AsDebris(g, body.id, body.rb.linearVelocity, body.rb.worldCenterOfMass);
                pieces.Put(g, Gone);
            }

            if (part == null) return;
            bodies.Rebuild(part);
            part.rb.linearVelocity = body.rb.GetPointVelocity(part.Centre);
            part.rb.angularVelocity = body.rb.angularVelocity;
        }

        // A piece rides another body from now on, and if its element is still whole all of that.
        void MoveTo(BakedBody part, int g, bool whole)
        {
            int m = pieces.elementOf[g];
            if (whole) { pieces.PutElement(m, part.id); part.elements.Add(m); }
            if (pieces.elementState[m] != part.id) part.pieces.Add(g);
            pieces.Put(g, part.id);
        }

        /// <summary>A whole element becomes its pieces, where it is (standing or riding a body).</summary>
        internal void BreakElement(int m)
        {
            using var perf = RupturePerf.Measure("Baked.BreakElement");
            var s = structure;
            var mod = s.elements[m];
            int state = pieces.elementState[m];
            pieces.PutElement(m, ElementBroken);
            pieces.changes++;
            var shape = s.shapes[mod.shape];
            if (state == ElementStanding)
            {
                if (sections.elementBox[m]) sections.elementBox[m].enabled = false;
                sections.Open(mod.section);
                for (int k = 0; k < shape.pieces.Length; k++)
                {
                    int g = mod.firstPiece + k;
                    if (pieces.state[g] == Standing) sections.pieceCollider[g] = sections.AddCollider(sections.sectionColliders[mod.section], m, k);
                }
            }
            else if (state >= 0)
            {
                var body = bodies.all[state];
                bodies.Unfreeze(body);
                body.elements.Remove(m);
                for (int k = 0; k < shape.pieces.Length; k++) body.pieces.Add(mod.firstPiece + k);
            }
        }

        /// <summary>
        /// Breaks a joint of what stands. An element that has it inside is in pieces from now on: part of it stays, part goes.
        /// False: it holds nothing up any more. (What has come off keeps its joints, whatever happens to the storey it was in.)
        /// </summary>
        internal bool CutJoint(int joint)
        {
            if (!links.Joins(joint)) return false;
            links.broken[joint] = true;
            int m = pieces.elementOf[links.a[joint]];
            if (m == pieces.elementOf[links.b[joint]] && pieces.elementState[m] == ElementStanding) BreakElement(m);
            return true;
        }

        /// <summary>Breaks every link of a part between two pieces that are not on the same side.</summary>
        internal void CutBetween(BakedBody body, System.Func<int, int> sideOf)
        {
            void Cut(int g)
            {
                int mine = sideOf(g);
                for (int i = links.start[g]; i < links.start[g + 1]; i++)
                {
                    int o = links.other[i];
                    if (o > g && pieces.state[o] == body.id && !links.broken[links.id[i]] && sideOf(o) != mine) links.broken[links.id[i]] = true;
                }
            }
            foreach (int m in body.elements)
            {
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) Cut(g);
            }
            foreach (int g in body.pieces) Cut(g);
        }

        // A big part comes off what still stands: it may turn over that before it falls.
        void StandsOnItsFoot(BakedBody body)
        {
            body.onFoot = body.radius > building.crushAbove;
            if (body.onFoot) { var box = partShapes.BoxOf(body); body.foot = box.min.y; body.tall = box.size.y; }
            body.falling = body.fallen = body.leaned = 0f;
        }

        /// <summary>A loose part goes on as visual debris, and its body is free again.</summary>
        internal void Crumble(BakedBody body)
        {
            Vector3 v = body.rb.linearVelocity, from = body.rb.worldCenterOfMass;
            foreach (int m in body.elements)
            {
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) { debris.AsDebris(g, body.id, v, from); pieces.Put(g, Gone); }
                pieces.PutElement(m, ElementBroken);
            }
            foreach (int g in body.pieces)
            {
                debris.AsDebris(g, body.id, v, from);
                pieces.Put(g, Gone);
            }
            bodies.Release(body);
        }
    }
}
