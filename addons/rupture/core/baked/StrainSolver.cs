// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using static Rupture.NativeRoom;

namespace Rupture.Baked
{
    /// <summary>Two parts that touch, and how stiffly one passes weight on to the other. b is -1 for the ground.</summary>
    struct StrainLink
    {
        public int a, b;
        public float stiffness;
    }

    /// <summary>
    /// How much weight every part of a building carries. Each part sags a little under its load and leans on
    /// what it touches, more on what is stiff and near than on what is slender or far; the sags at which all of it
    /// is at rest say what goes through every part. Take a column away and its load finds its way to the ones beside it.
    /// Solved by conjugate gradients, from the sags of the time before.
    /// </summary>
    [BurstCompile]
    struct StrainJob : IJob
    {
        /// <summary>After so many rounds, and as many again each time it is not at rest yet, it looks whether it may stop.</summary>
        public const int Lot = 600;
        /// <summary>The most rounds while the game plays, and for the building as baked, which is worked out ahead.</summary>
        public const int RoundsInPlay = Lot * 4, RoundsAhead = Lot * 40;

        const double Enough = 2e-3;      // of the whole weight: near enough to stop
        const double Rough = 0.02;       // of the whole weight: what may be out of balance after a full lot
        const double Reaches = 0.01;     // the push into the ground is this near to all the weight, or it is not at rest

        [ReadOnly] public NativeArray<StrainLink> links;
        [ReadOnly] public NativeArray<float> weight;
        public int parts, joints;
        public NativeArray<double> sag;
        public NativeArray<double> work;    // four numbers a part: what is out of balance, the direction, its answer, the diagonal
        [WriteOnly] public NativeArray<float> carried;
        public int mostRounds;
        public NativeArray<double> outcome; // the share of the weight that reaches the ground, the rounds it took, and the share still out of balance

        public void Execute()
        {
            int r = 0, p = parts, q = parts * 2, d = parts * 3;
            AddStiffness(d);
            Push(sag, 0, q);
            double all = 0, gain = 0, enough = Enough, off = 0;
            int round = 0;
            for (int i = 0; i < parts; i++)
            {
                double left = weight[i] - work[q + i];
                work[r + i] = left;
                work[p + i] = left / work[d + i];
                gain += left * work[p + i];
                off += left * left;
                all += (double)weight[i] * weight[i];
            }
            while (round < mostRounds && gain > 0)
            {
                Push(work, p, q);
                double along = 0;
                for (int i = 0; i < parts; i++) along += work[p + i] * work[q + i];
                if (along <= 0) break;
                double next = Go(gain / along, out off);
                round++;
                bool still = off < all * enough * enough;
                // Each part near to rest is not enough: what is left out of balance may all lean one way.
                // (Nor is the ground alone: it can carry all while the middle of the building still sways.)
                if ((still || round % Lot == 0) && AtRest(Ground(), Math.Sqrt(off / all))) break;
                if (still) enough *= 0.1;
                double keep = next / gain;
                gain = next;
                for (int i = 0; i < parts; i++) work[p + i] = work[r + i] / work[d + i] + keep * work[p + i];
            }
            Report(round, all, off);
            Carry();
        }

        void Report(int rounds, double all, double off)
        {
            outcome[0] = Ground();
            outcome[1] = rounds;
            outcome[2] = all > 0 ? Math.Sqrt(off / all) : 0;
        }

        // How stiffly each part is held by all its joints.
        void AddStiffness(int into)
        {
            for (int i = 0; i < parts; i++) work[into + i] = 1e-9;
            for (int l = 0; l < joints; l++)
            {
                var link = links[l];
                work[into + link.a] += link.stiffness;
                if (link.b >= 0) work[into + link.b] += link.stiffness;
            }
        }

        // One step along the direction. Returns what there is still to gain. (off: what is still out of balance, squared.)
        double Go(double step, out double off)
        {
            int r = 0, p = parts, q = parts * 2, d = parts * 3;
            double next = 0;
            off = 0;
            for (int i = 0; i < parts; i++)
            {
                sag[i] += step * work[p + i];
                double left = work[r + i] - step * work[q + i];
                work[r + i] = left;
                off += left * left;
                next += left * left / work[d + i];
            }
            return next;
        }

        public static bool AtRest(double ground, double off) => off < Rough && Math.Abs(ground - 1.0) <= Reaches;

        // The share of all the weight that the joints with the ground push back.
        double Ground()
        {
            double push = 0, all = 0;
            for (int l = 0; l < joints; l++) if (links[l].b < 0) push += links[l].stiffness * sag[links[l].a];
            for (int i = 0; i < parts; i++) all += weight[i];
            return all > 0 ? push / all : 1.0;
        }

        // What the joints answer to a set of sags.
        void Push(NativeArray<double> from, int at, int into)
        {
            for (int i = 0; i < parts; i++) work[into + i] = from[at + i] * 1e-9;
            for (int l = 0; l < joints; l++)
            {
                var link = links[l];
                double push = link.stiffness * (from[at + link.a] - (link.b >= 0 ? from[at + link.b] : 0.0));
                work[into + link.a] += push;
                if (link.b >= 0) work[into + link.b] -= push;
            }
        }

        // A part carries its own weight and all that its neighbours put on it.
        void Carry()
        {
            int c = 0;
            for (int i = 0; i < parts; i++) work[c + i] = weight[i];
            for (int l = 0; l < joints; l++)
            {
                var link = links[l];
                if (link.b < 0) continue;
                double push = link.stiffness * (sag[link.a] - sag[link.b]);
                if (push > 0) work[c + link.b] += push;
                else work[c + link.a] -= push;
            }
            for (int i = 0; i < parts; i++) carried[i] = (float)work[c + i];
        }
    }

    /// <summary>The numbers of one <see cref="StrainJob"/>, kept from one time to the next, and the job itself.</summary>
    sealed class StrainSolver
    {
        public NativeArray<StrainLink> links;
        public NativeArray<float> weight, carried;
        public NativeArray<double> sag;
        public int parts, joints;
        /// <summary>Asked along with it: how hard beams and floors are bent. Null: not asked.</summary>
        public BendSolver bend;
        /// <summary>The most rounds it may take.</summary>
        public int mostRounds = StrainJob.RoundsInPlay;
        NativeArray<double> work, outcome;
        JobHandle job;

        public bool Busy { get; private set; }
        /// <summary>How much of the weight reached the ground the last time: 1 when all is at rest.</summary>
        public double GroundShare => outcome.IsCreated ? outcome[0] : 1.0;
        /// <summary>How many rounds that took.</summary>
        public int Rounds => outcome.IsCreated ? (int)outcome[1] : 0;
        /// <summary>Whether the last answer can be trusted: the ground carries all the weight, within a hundredth, and every part is about at rest.</summary>
        public bool Settled => !outcome.IsCreated || StrainJob.AtRest(outcome[0], outcome[2]);
        public bool Done => Busy && job.IsCompleted;

        public void Room(int mostParts, int mostJoints)
        {
            if (!weight.IsCreated || weight.Length < mostParts)
            {
                Drop(ref weight); Drop(ref carried); Drop(ref sag); Drop(ref work);
                weight = Room<float>(mostParts);
                carried = Room<float>(mostParts);
                sag = Room<double>(mostParts);
                work = Room<double>(mostParts * 4);
            }
            if (!links.IsCreated || links.Length < mostJoints)
            {
                Drop(ref links);
                links = Room<StrainLink>(Math.Max(1, mostJoints));
            }
            if (!outcome.IsCreated) { outcome = Room<double>(3); outcome[0] = 1.0; }
            parts = joints = 0;
        }

        public void Schedule()
        {
            job = new StrainJob { links = links, weight = weight, parts = parts, joints = joints,
                sag = sag, work = work, carried = carried, mostRounds = mostRounds, outcome = outcome }.Schedule();
            if (bend != null) job = bend.After(job, this);
            Busy = true;
        }

        public void Complete()
        {
            if (!Busy) return;
            job.Complete();
            Busy = false;
        }

        /// <summary>Gives its memory back. The building does so when it is destroyed.</summary>
        public void Release()
        {
            Complete();
            Drop(ref weight); Drop(ref carried); Drop(ref sag); Drop(ref work); Drop(ref links); Drop(ref outcome);
        }

        static void Drop<T>(ref NativeArray<T> array)
            where T : struct
        {
            if (array.IsCreated) array.Dispose();
            array = default;
        }
    }

    /// <summary>One element as <see cref="StrainShareJob"/> sees it.</summary>
    struct StrainShare
    {
        /// <summary>Its lowest and highest point, m; its mass, kg; its strength: section times stiffness.</summary>
        public float foot, top, mass, strength;
        /// <summary>Joined to the ground. One that is not weighs on nobody and helps nobody carry.</summary>
        public bool held;
    }

    /// <summary>What each element would carry if every storey shared its load by strength: at least so much it was built for.</summary>
    [BurstCompile]
    struct StrainShareJob : IJob
    {
        [ReadOnly] public NativeArray<StrainShare> elements;
        public NativeArray<float> share;

        // The same section of the same stuff holds at least this share, high up in the building, of what it holds at its foot.
        const double AtLeast = 0.3;
        // What stands side by side is at one height, whatever the last digit says.
        const double Level = 0.01;    // m

        // (All of it in doubles: the Editor may work this out in its own code the first time, until Burst's is ready. In
        // floats the two round differently, and the same blow brought the building down another way.)
        public void Execute()
        {
            double most = 0.0;
            for (int m = 0; m < elements.Length; m++) Share(m, ref most);
            for (int m = 0; m < elements.Length; m++) share[m] = (float)Math.Max((double)share[m], AtLeast * most * elements[m].strength);
        }

        // What stands above the middle of an element, shared out over all that stand beside it. (most: the most that a unit of strength carries.)
        void Share(int m, ref double most)
        {
            var me = elements[m];
            double at = Middle(me), above = 0.0, strength = 0.0;
            for (int o = 0; o < elements.Length; o++)
            {
                var other = elements[o];
                if (!other.held && o != m) continue;
                if (Middle(other) >= at - Level) above += other.mass;
                if (other.foot <= at + Level && other.top >= at - Level) strength += other.strength;
            }
            share[m] = strength > 0.0 ? (float)(above * me.strength / strength) : 0f;
            if (strength > 0.0 && me.held) most = Math.Max(most, above / strength);
        }

        static double Middle(StrainShare of) => ((double)of.foot + of.top) * 0.5;
    }
}
