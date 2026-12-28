// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using static Rupture.NativeRoom;

namespace Rupture.Baked
{
    /// <summary>A beam, a floor or a bridge deck, or what is left of one: where it lies and which way it runs.</summary>
    struct BendSpan
    {
        public Vector3 along, across;         // level, one metre long, in the building's space
        public float from, fromAcross;        // where it begins along each
        public float length, width;
    }

    /// <summary>
    /// How hard every beam and floor is bent, from what a <see cref="StrainJob"/> found: the weights on it and the
    /// pushes of all it rests on or carries. At a cut across it, what lies on one side turns it round that cut by its
    /// force times its distance; the largest over all cuts is where it snaps. What its joints must take up themselves
    /// (a balcony held at one end) is put where it is held up.
    /// </summary>
    [BurstCompile]
    struct BendJob : IJob
    {
        public const int Cuts = 16;

        [ReadOnly] public NativeArray<StrainLink> links;
        [ReadOnly] public NativeArray<Vector3> linkAt, partAt;
        [ReadOnly] public NativeArray<float> weight;
        [ReadOnly] public NativeArray<double> sag;
        [ReadOnly] public NativeArray<int> spanOf;      // per part, -1: it is no beam
        [ReadOnly] public NativeArray<BendSpan> spans;
        public int parts, joints, count;
        public NativeArray<double> bins;                // three numbers a slice: force, force times place, what holds it up
        [WriteOnly] public NativeArray<Vector2> worst;  // two a span: the moment, kg m, and where along it, m

        public void Execute()
        {
            for (int i = 0; i < count * 2 * Cuts * 3; i++) bins[i] = 0.0;
            for (int i = 0; i < parts; i++) if (spanOf[i] >= 0) Push(spanOf[i], partAt[i], -weight[i], false);
            for (int l = 0; l < joints; l++) Push(links[l], linkAt[l]);
            for (int s = 0; s < count; s++) for (int axis = 0; axis < 2; axis++) worst[s * 2 + axis] = Worst(s, axis);
        }

        // What goes through a joint, on the spans it joins to something else.
        void Push(StrainLink link, Vector3 at)
        {
            bool ground = link.b < 0;
            int a = spanOf[link.a], b = ground ? -1 : spanOf[link.b];
            if (a == b) return;
            double push = link.stiffness * (sag[link.a] - (ground ? 0.0 : sag[link.b]));
            if (a >= 0) Push(a, at, push, true);
            if (b >= 0) Push(b, at, -push, true);
        }

        void Push(int s, Vector3 at, double up, bool joint)
        {
            var span = spans[s];
            for (int axis = 0; axis < 2; axis++)
            {
                float length = axis == 0 ? span.length : span.width;
                double x = axis == 0 ? Along(at, span.along) - span.from : Along(at, span.across) - span.fromAcross;
                int bin = (s * 2 + axis) * Cuts + Mathf.Clamp((int)(x / length * Cuts), 0, Cuts - 1);
                bins[bin * 3] += up;
                bins[bin * 3 + 1] += up * x;
                if (joint && up > 0) bins[bin * 3 + 2] += up;
            }
        }

        // (In doubles, so that the Editor's own code and Burst's come to the same: see StrainShareJob.)
        static double Along(Vector3 at, Vector3 way) => (double)at.x * way.x + (double)at.y * way.y + (double)at.z * way.z;

        Vector2 Worst(int s, int axis)
        {
            int first = (s * 2 + axis) * Cuts;
            double length = axis == 0 ? spans[s].length : spans[s].width;
            double force = 0, turn = 0, held = 0;
            for (int k = 0; k < Cuts; k++) { force += bins[(first + k) * 3]; turn += bins[(first + k) * 3 + 1]; held += bins[(first + k) * 3 + 2]; }
            double left = force * length - turn;        // what the joints take up between them
            double f = 0, t = 0, h = 0, most = 0, at = length * 0.5;
            for (int k = 0; k < Cuts - 1; k++)
            {
                f += bins[(first + k) * 3]; t += bins[(first + k) * 3 + 1]; h += bins[(first + k) * 3 + 2];
                double x = length * (k + 1) / Cuts;
                double moment = Math.Abs(f * x - t - (held > 0 ? left * h / held : 0));
                if (moment > most * 1.0001) { most = moment; at = x; }
            }
            return new Vector2((float)most, (float)at);
        }
    }

    /// <summary>The numbers of one <see cref="BendJob"/>, kept from one time to the next.</summary>
    sealed class BendSolver
    {
        public NativeArray<Vector3> linkAt, partAt;
        public NativeArray<int> spanOf;
        public NativeArray<BendSpan> spans;
        public NativeArray<Vector2> worst;
        public int count;
        NativeArray<double> bins;

        public void Room(int parts, int joints, int most)
        {
            Fit(ref partAt, parts); Fit(ref spanOf, parts); Fit(ref linkAt, joints);
            Fit(ref spans, most); Fit(ref worst, most * 2); Fit(ref bins, most * 2 * BendJob.Cuts * 3);
            count = 0;
        }

        public JobHandle After(JobHandle strain, StrainSolver of) => new BendJob
        {
            links = of.links, linkAt = linkAt, partAt = partAt, weight = of.weight, sag = of.sag, spanOf = spanOf, spans = spans,
            parts = of.parts, joints = of.joints, count = count, bins = bins, worst = worst,
        }.Schedule(strain);

        public void Release()
        {
            Drop(ref partAt); Drop(ref spanOf); Drop(ref linkAt); Drop(ref spans); Drop(ref worst); Drop(ref bins);
        }

        static void Fit<T>(ref NativeArray<T> array, int length)
            where T : struct
        {
            if (array.IsCreated && array.Length >= length) return;
            Drop(ref array);
            array = Room<T>(Math.Max(1, length));
        }

        static void Drop<T>(ref NativeArray<T> array)
            where T : struct
        {
            if (array.IsCreated) array.Dispose();
            array = default;
        }
    }
}
