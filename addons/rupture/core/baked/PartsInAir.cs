// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>In the air a falling part of a baked building sheds rubble from its broken edge, and a big one that is turning snaps.</summary>
    sealed class PartsInAir
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly Dice cracks;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly BuildingDebris debris;
        readonly Connectivity connectivity;
        readonly PartLandings landings;

        static readonly List<(float height, int piece)> lowest = new();
        readonly List<BakedBody> tooFast = new();     // those that turn too fast to hold together
        int airStep;

        /// <summary>Initializes a new instance of the <see cref="PartsInAir"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PartsInAir(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            cracks = building.cracks;
            pieces = building.pieces;
            bodies = building.bodies;
            debris = building.debris;
            connectivity = building.connectivity;
            landings = building.landings;
        }

        /// <summary>None is watched any more.</summary>
        internal void Forget()
        {
            tooFast.Clear();
            airStep = 0;
        }

        /// <summary>Once a step, and looked at every fourth.</summary>
        internal void Step()
        {
            if ((airStep++ & 3) != 0) return;
            float now = building.Clock;
            foreach (var body in bodies.all)
            {
                if (!body.active || body.frozen || body.radius < building.shedAbove) continue;
                if (body.rb.linearVelocity.sqrMagnitude < 9f) continue;   // not falling: lying, or only just let go
                // Rubble trails from where it broke off (its underside as it came away), for its first seconds.
                if (building.shedRate > 0f && now < body.shedUntil && now >= body.nextShed)
                {
                    body.nextShed = now + 1f / building.shedRate;
                    Shed(body);
                }

                if (!TurnsTooFast(body, now)) continue;
                body.crackedAt = now;
                tooFast.Add(body);
            }

            foreach (var body in tooFast)
            {
                if (!body.active) continue;
                // Across its length, through its middle: it goes on as two parts.
                landings.Crack(body, body.rb.worldCenterOfMass, body.rb.linearVelocity, acrossOnly: true);
                connectivity.Resplit(body);
            }

            tooFast.Clear();
        }

        // A long part that is turning as it falls cannot hold together: it snaps across, once in a while.
        bool TurnsTooFast(BakedBody body, float now) =>
            building.snapAbove > 0f && body.radius > building.snapAbove && now - body.born > 0.5f && now - body.crackedAt > building.snapEvery
            && body.rb.angularVelocity.magnitude * body.radius > building.snapTipSpeed;

        void Shed(BakedBody body)
        {
            if (!body.seamsFound) FindSeams(body);
            if (body.seams.Count == 0) return;
            int g = body.seams[(int)(cracks.Next() * body.seams.Count) % body.seams.Count];
            if (pieces.state[g] != body.id) return;
            var shape = structure.shapes[structure.elements[pieces.elementOf[g]].shape];
            Vector3 at = body.transform.TransformPoint(pieces.centre[g]);
            debris.Throw(new BuildingDebris.Handful
            {
                point = at, velocity = BuildingDebris.Tame(body.rb.GetPointVelocity(at) * 0.7f, false), count = 2,
                material = debris.RubbleOf(shape), shape = pieces.matter[shape.physical].debris, size = new Vector2(0.1f, 0.3f), spread = 0.8f, scatter = 0.5f
            });
        }

        // The dozen lowest pieces of a part as it lies now: its broken underside, near enough.
        void FindSeams(BakedBody body)
        {
            body.seamsFound = true;
            lowest.Clear();
            var t = body.transform;
            foreach (int m in body.elements) { int g = structure.elements[m].firstPiece; lowest.Add((t.TransformPoint(pieces.centre[g]).y, g)); }
            foreach (int g in body.pieces) lowest.Add((t.TransformPoint(pieces.centre[g]).y, g));
            lowest.Sort((x, y) => x.height.CompareTo(y.height));
            for (int i = 0; i < lowest.Count && i < 12; i++) body.seams.Add(lowest[i].piece);
        }
    }
}
