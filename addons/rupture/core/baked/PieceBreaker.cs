// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>Breaks pieces out of a baked building, out of what stands and out of its loose parts: each goes on as a body, as debris, or not at all.</summary>
    sealed class PieceBreaker
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly Dice cracks;
        readonly BuildingPieces pieces;
        readonly PieceStrength strength;
        readonly BuildingSections sections;
        readonly BuildingBodies bodies;
        readonly BuildingDebris debris;
        readonly PieceCracks cracked;
        readonly Connectivity connectivity;
        readonly WholeParts whole;
        readonly PartShapes partShapes;

        readonly HashSet<int> touched = new();                                  // the loose parts that lost a piece in this break
        readonly HashSet<int> brokenInto = new(), alreadyIn = new();            // elements, pieces
        readonly List<int> glass = new();
        readonly List<int> partPieces = new();

        /// <summary>Initializes a new instance of the <see cref="PieceBreaker"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PieceBreaker(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            cracks = building.cracks;
            pieces = building.pieces;
            strength = building.strength;
            sections = building.sections;
            bodies = building.bodies;
            debris = building.debris;
            cracked = building.cracked;
            connectivity = building.connectivity;
            whole = new WholeParts(building);
            partShapes = building.partShapes;
        }

        /// <summary>
        /// What a big falling part loses, it loses by whole panels and slabs: an element broken into is gone altogether. (Left
        /// half-broken, its remaining pieces would each ride along as a collider of their own, and a falling tower soon carries
        /// thousands, rebuilt at every blow. A panel that is loose by itself does break up.)
        /// </summary>
        internal void WholeElements(List<int> loose)
        {
            brokenInto.Clear(); alreadyIn.Clear();
            foreach (int g in loose)
            {
                int on = pieces.state[g];
                if (on < 0 || bodies.all[on].radius <= building.crushAbove || bodies.all[on].IsLoneElement) continue;
                brokenInto.Add(pieces.elementOf[g]);
            }
            if (brokenInto.Count == 0) return;
            foreach (int g in loose) alreadyIn.Add(g);
            foreach (int m in brokenInto)
            {
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) if (pieces.state[g] >= 0 && alreadyIn.Add(g)) loose.Add(g);
            }
        }

        /// <summary>The glass a falling part carries goes to shards when the part strikes something.</summary>
        internal void ShatterGlass(BakedBody body, Vector3 point, float speed)
        {
            glass.Clear();
            // The shock of the blow carries so far through the part; glass beyond it holds until the next one.
            float reach = Mathf.Clamp(speed * building.shatterReach, 3f, 14f);
            Vector3 at = body.transform.InverseTransformPoint(point);
            foreach (int m in body.elements)
            {
                if (!pieces.Shatters(m)) continue;
                if ((structure.elements[m].bounds.center - at).sqrMagnitude > reach * reach) continue;
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) glass.Add(g);
            }
            foreach (int g in body.pieces) if (pieces.Shatters(pieces.elementOf[g]) && (pieces.centre[g] - at).sqrMagnitude <= reach * reach) glass.Add(g);
            if (glass.Count > 0) Free(glass, point, new Loosening { outward = 0.3f });
        }

        /// <summary>Pieces come loose: each as its own body (or gone), whatever held them is split up accordingly. Returns their mass, kg.</summary>
        internal float Free(List<int> loose, Vector3 point, Loosening how)
        {
            using var perf = RupturePerf.Measure("Baked.Free");
            touched.Clear();
            float mass = how.crushed ? whole.TakeOut(loose, how.velocity, touched) : 0f;
            var (bodiesLeft, stride) = ShareOf(loose.Count, Mathf.Max(how.together, loose.Count));
            int index = 0;
            Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;   // of what stood, where settled rubble may lie on it
            foreach (int g in loose)
            {
                int was = pieces.state[g];
                if (was == Gone) continue;
                index++;
                bool again = was >= 0 && !how.allDebris && partShapes.CanBreakAgain(bodies.all[was]);
                TakeOut(g, was);
                if (was == Standing && BakedBuilding.FrozenBodies > 0) { low = Vector3.Min(low, pieces.centre[g]); high = Vector3.Max(high, pieces.centre[g]); }
                mass += pieces.mass[g];
                if (how.remove) continue;
                if (again) { BreakAgain(g, was, point, how, ref bodiesLeft); continue; }
                Vector3 own = Scattered(how.each != null ? how.velocity + how.each[g] : how.velocity, how.spread);
                if (bodiesLeft > 0 && IsWorthBody(g, how) && GetsBody(g, was, own, point, how)) bodiesLeft--;
                else if (index % stride == 0) debris.AsDebris(g, was, own, point, how);
            }

            debris.EndBreak(mass);
            // Settled rubble that lay on what has just gone is rubble again.
            if (low.x <= high.x) BakedBuilding.WakeAbove(transform.TransformPoint((low + high) * 0.5f), (high - low).magnitude * 0.5f + 0.5f);
            foreach (int id in touched) connectivity.Resplit(bodies.all[id]);
            return mass;
        }

        // A piece that lay loose by itself breaks into its smaller ones, each on its own way, and one of those goes to crumbs.
        void BreakAgain(int g, int was, Vector3 point, Loosening how, ref int bodiesLeft)
        {
            var (first, end) = pieces.SmallerOf(g);
            if (first == end) debris.AsDebris(g, was, Scattered(how.velocity, how.spread), point, how);
            for (int s = first; s < end; s++)
            {
                Vector3 own = Scattered(how.velocity, how.spread);
                if (bodiesLeft > 0 && IsWorthBody(s, how) && GetsBody(s, was, own, point, how)) bodiesLeft--;
                else debris.AsDebris(s, was, own, point, how);
            }
        }

        // How many of the pieces may get bodies of their own, and every so-many-th that is left goes on as debris.
        // A storey crushed in one go is thousands of pieces. Past a few hundred, at most a few dozen get bodies
        // and each of the others goes on as one or two lumps of visual debris, so nothing is seen to vanish; only
        // past the debris ring's own size is every so-many-th piece left out.
        (int bodies, int stride) ShareOf(int count, int inBreak)
        {
            bool many = inBreak > building.debrisPerBreak;
            debris.BeginBreak(many);
            return (many ? Mathf.Max(1, building.bodiesPerBreak * count / inBreak) : int.MaxValue, inBreak > building.debrisMost ? Mathf.CeilToInt(inBreak / (float)building.debrisMost) : 1);
        }

        // Takes a piece out of what held it: the building, or the body it rode.
        void TakeOut(int g, int was)
        {
            int m = pieces.elementOf[g];
            if (pieces.elementState[m] != ElementBroken) connectivity.BreakElement(m);
            if (was == Standing)
            {
                sections.ReleaseCollider(g);
                pieces.StandingCount--;
                pieces.standingMass -= pieces.mass[g];
                pieces.supportDirty = true;
                cracked.Lost(g);
            }
            else
            {
                bodies.Unfreeze(bodies.all[was]);
                bodies.all[was].pieces.Remove(g);
                touched.Add(was);
            }

            pieces.Put(g, Gone);
        }

        bool IsWorthBody(int g, Loosening how) =>
            !how.allDebris && pieces.mass[g] >= (how.crushed ? building.crushedBelow : building.debrisBelow) && !pieces.Shatters(pieces.elementOf[g]);

        // The piece goes on as a body of its own. False: there is none left.
        bool GetsBody(int g, int was, Vector3 velocity, Vector3 point, Loosening how)
        {
            var body = bodies.Spawn(transform.position, transform.rotation);
            if (!body) return false;
            if (was >= 0)
            {
                var from = bodies.all[was].transform;
                body.transform.SetPositionAndRotation(from.position, from.rotation);
                body.rb.position = from.position;
                body.rb.rotation = from.rotation;
            }

            body.pieces.Add(g);
            pieces.Put(g, body.id);
            bodies.Rebuild(body);
            Vector3 away = body.Centre - point;
            body.rb.linearVelocity = velocity + away.normalized * (how.scattered ? Mathf.Min(2f, velocity.magnitude * 0.15f) : how.outward);
            body.rb.angularVelocity = Vector3.Cross(away, velocity) * 0.05f;
            if (how.striker) bodies.Spare(body, how.striker);
            return true;
        }

        // A piece's own way within the cone of the blow (see strikeSpread).
        Vector3 Scattered(Vector3 velocity, float spread)
        {
            if (spread <= 0f || velocity == Vector3.zero) return velocity;
            Vector3 side = Vector3.Cross(velocity, Mathf.Abs(velocity.y) > 0.9f * velocity.magnitude ? Vector3.right : Vector3.up);
            Vector3 axis = Quaternion.AngleAxis(cracks.Next() * 360f, velocity) * side;
            return Quaternion.AngleAxis(spread * Mathf.Sqrt(cracks.Next()), axis) * velocity;
        }

        /// <summary>
        /// Frees pieces and tells of it: chips and dust where it happened, and the event. Returns the mass, kg. chipsGo: the way the
        /// chips go, m/s. told: where it happened, if that is not the point they are driven away from.
        /// </summary>
        internal float Loosen(List<int> loose, Vector3 at, Loosening how, Vector3 chipsGo, int chips, Vector3? told = null)
        {
            int element = pieces.elementOf[loose[0]], count = loose.Count;
            float mass = Free(loose, at, how);
            debris.Crunch(told ?? at, chipsGo, element, chips, fastest: how.fastest);
            building.TellBroke(count, told ?? at);
            return mass;
        }

        /// <summary>It gives way: it bursts where it stands, and what stood on it leans on the next.</summary>
        internal void Overcome(int source)
        {
            partPieces.Clear();
            int first = pieces.FirstOf(source), end = first + pieces.CountOf(source);
            for (int g = first; g < end; g++) if (pieces.state[g] == Standing && (!pieces.grounded[g] || strength.Softened(g))) partPieces.Add(g);
            if (partPieces.Count == 0) return;
            Loosen(partPieces, transform.TransformPoint(pieces.CentreOf(source)), Loosening.Overloaded, Vector3.down, Mathf.Clamp(building.crunch / 8, 1, 12));
        }
    }
}
