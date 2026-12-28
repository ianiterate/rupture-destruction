// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// Where fields drive what they break out of a baked building. A part is as good as loose from the moment it lets go: what a
    /// wave pushes it with after that it takes along, also when its turn to come loose is only once the wave is past. What the
    /// wave pushed it with before went into what held it.
    /// </summary>
    sealed class FieldDrive
    {
        const float ComesAway = 0.1f;           // s: what has let go comes away in this time, or something else holds it
        const float Sweeps = 0.3f;              // s: what loses its hold so soon after a wave still goes along with it
        const float Plate = 0.4f;               // a wall, a floor, a pane: this much thinner than it is long and wide
        const float Slips = 0.3f, Ahead = 0.7f; // s, and the cosine of how far to the side something is that it slips past
        const int Many = 64;                    // pieces: what is larger slips past nothing

        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingSections sections;
        readonly BuildingBodies bodies;

        // Per piece, m/s, since it came loose. Per element: until when one that let go counts as loose, what the last wave pushed
        // it with in all, m/s, and when that was. Null: no field ever pushed on it.
        Vector3[] carries, swept;
        float[] looseUntil, sweptAt;

        /// <summary>Initializes a new instance of the <see cref="FieldDrive"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal FieldDrive(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            sections = building.sections;
            bodies = building.bodies;
        }

        /// <summary>What each piece takes along, m/s. Null: no field ever pushed on any.</summary>
        internal Vector3[] Each => carries;

        /// <summary>
        /// What a push does to an element that stands. The pressure of a wave works square on a surface, whichever way the wave
        /// goes: a wall, a pane or a floor goes straight out of its own plane, and not along it into what is beside it.
        /// </summary>
        /// <param name="m">The element.</param>
        /// <param name="push">m/s.</param>
        internal Vector3 On(int m, Vector3 push)
        {
            if (push == Vector3.zero) return push;
            var e = structure.elements[m];
            Vector3 size = Vector3.Scale(structure.shapes[e.shape].bounds.size, Geometry.Abs(e.toStructure.lossyScale));
            int thin = Geometry.Thinnest(size);
            if (size[thin] > Plate * Mathf.Min(size[(thin + 1) % 3], size[(thin + 2) % 3])) return push;
            Vector3 axis = Vector3.zero;
            axis[thin] = 1f;
            return Vector3.Project(push, transform.TransformDirection(e.toStructure.MultiplyVector(axis)));
        }

        /// <summary>A wave pushes on an element for a step.</summary>
        /// <param name="m">The element.</param>
        /// <param name="push">m/s, as <see cref="On"/> says.</param>
        internal void Sweep(int m, Vector3 push)
        {
            Need();
            if (building.Clock > sweptAt[m] + Sweeps) swept[m] = Vector3.zero;
            swept[m] += push;
            sweptAt[m] = building.Clock;
        }

        void Need()
        {
            if (carries != null) return;
            carries = new Vector3[structure.pieceCount];
            swept = new Vector3[structure.elements.Length];
            looseUntil = new float[structure.elements.Length];
            sweptAt = new float[structure.elements.Length];
            System.Array.Fill(sweptAt, float.NegativeInfinity);
            System.Array.Fill(looseUntil, float.NegativeInfinity);
        }

        /// <summary>A field pushes on a piece that it has damaged so far that it lets go.</summary>
        /// <param name="g">The piece.</param>
        /// <param name="breaks">Whether it waits to break out.</param>
        /// <param name="late">The share of this push that came after it let go.</param>
        /// <param name="push">m/s, as <see cref="On"/> says.</param>
        internal void Push(int g, bool breaks, float late, Vector3 push)
        {
            if (push != Vector3.zero) Need();
            if (carries == null) return;
            if (breaks || IsLoose(g)) carries[g] += push;
            else carries[g] = push * late;
        }

        bool IsLoose(int g) => building.Clock <= looseUntil[pieces.elementOf[g]];

        /// <summary>An element is to let go of those beside it when its turn comes, or it does now.</summary>
        /// <param name="m">The element.</param>
        /// <param name="now">Whether its turn has come.</param>
        internal void LetsGo(int m, bool now)
        {
            if (carries != null) looseUntil[m] = now ? building.Clock + ComesAway : float.PositiveInfinity;
        }

        /// <summary>A part comes away from what stands: it goes as the field drove it.</summary>
        /// <param name="body">What it goes on as.</param>
        /// <param name="part">Its pieces.</param>
        /// <param name="damage">What fields have done to them.</param>
        internal void ComesOff(BakedBody body, List<int> part, PieceDamage damage)
        {
            if (carries == null) return;
            Vector3 sum = Vector3.zero;
            float mass = 0f;
            int m = pieces.elementOf[part[0]];
            bool alone = !pieces.flat[m];
            foreach (int g in part)
            {
                mass += pieces.mass[g];
                alone &= pieces.elementOf[g] == m;
                if (IsLoose(g) || damage.Breaks(g)) sum += carries[g] * pieces.mass[g];
            }

            Vector3 goes = sum / Mathf.Max(1e-3f, mass);
            // (A frame in a wall that has just been blown in: nothing holds it any more, and the wave takes it too.)
            if (alone && building.Clock <= sweptAt[m] + Sweeps && swept[m].sqrMagnitude > goes.sqrMagnitude) goes = swept[m];
            if (goes == Vector3.zero) return;
            body.rb.linearVelocity += goes;
            if (part.Count <= Many) foreach (int g in part) SlipOut(g, body);
        }

        /// <summary>
        /// In a wall the pieces hold each other fast, and a wave does not reach them all in one moment: what it drives out slips
        /// past those beside it that still stand. What is in its way it does meet.
        /// </summary>
        /// <param name="g">A piece.</param>
        /// <param name="body">What it goes on as.</param>
        internal void SlipOut(int g, BakedBody body)
        {
            Vector3 way = transform.InverseTransformDirection(body.rb.linearVelocity).normalized;
            for (int i = links.start[g]; i < links.start[g + 1]; i++)
            {
                int beside = links.other[i];
                if (pieces.state[beside] != Standing || Vector3.Dot((pieces.centre[beside] - pieces.centre[g]).normalized, way) > Ahead) continue;
                var its = sections.pieceCollider[beside];
                if (!its) its = sections.elementBox[pieces.elementOf[beside]];
                if (its && its.enabled) bodies.Spare(body, its, Slips);
            }
        }

        /// <summary>No field has pushed on it.</summary>
        internal void Forget()
        {
            carries = swept = null;
            looseUntil = sweptAt = null;
        }
    }
}
