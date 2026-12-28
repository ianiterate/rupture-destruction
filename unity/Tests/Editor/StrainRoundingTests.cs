using System;
using NUnit.Framework;
using Rupture.Baked;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>
    /// The same blow brings a building down the same way every time Play is pressed. The Editor may work out the loads in its own
    /// code until Burst's is ready, and the two round differently: what they find must be the same to the last digit.
    /// </summary>
    public class StrainRoundingTests
    {
        const int Columns = 12;

        bool waited;

        // A job that is scheduled runs in Burst's code, and not in the Editor's own because Burst has it not ready yet.
        [SetUp]
        public void WaitForBurst()
        {
            waited = BurstCompiler.Options.EnableBurstCompileSynchronously;
            BurstCompiler.Options.EnableBurstCompileSynchronously = true;
        }

        [TearDown]
        public void PutBack() => BurstCompiler.Options.EnableBurstCompileSynchronously = waited;

        // The float that comes that many places after another.
        static float After(float value, int places) => BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) + places);

        // Columns side by side whose heights differ in the last digit only, with a floor on them.
        static NativeArray<StrainShare> Storey()
        {
            var storey = new NativeArray<StrainShare>(Columns + 1, Allocator.TempJob);
            for (int i = 0; i < Columns; i++) storey[i] = new StrainShare { foot = After(0.42f, i % 2), top = After(4.2f, i % 3), mass = 2000.7f, strength = 0.36f, held = true };
            storey[Columns] = new StrainShare { foot = 4.2f, top = 4.5f, mass = 90000.3f, strength = 60f, held = true };
            return storey;
        }

        /// <summary>Columns that stand side by side were made for the same, whatever the last digit of their heights says.</summary>
        [Test]
        public void ColumnsSideBySideAreMadeForTheSame()
        {
            using var storey = Storey();
            using var share = new NativeArray<float>(storey.Length, Allocator.TempJob);
            new StrainShareJob { elements = storey, share = share }.Schedule().Complete();
            for (int i = 1; i < Columns; i++) Assert.That(share[i], Is.EqualTo(share[0]).Within(share[0] * 1e-6f), $"column {i}");
            Assert.That(share[0] * Columns, Is.EqualTo(90000.3f + Columns * 2000.7f).Within(1f), "together all that stands on them, and themselves");
        }

        /// <summary>What parts were made for is the same in the Editor's own code and in Burst's.</summary>
        [Test]
        public void WhatTheyWereMadeForIsTheSameInEitherCode()
        {
            using var storey = Storey();
            using var fast = new NativeArray<float>(storey.Length, Allocator.TempJob);
            using var slow = new NativeArray<float>(storey.Length, Allocator.TempJob);
            new StrainShareJob { elements = storey, share = fast }.Schedule().Complete();
            new StrainShareJob { elements = storey, share = slow }.Execute();
            Assert.That(slow.ToArray(), Is.EqualTo(fast.ToArray()));
        }

        /// <summary>So is how hard a beam is bent.</summary>
        [Test]
        public void HowHardABeamIsBentIsTheSameInEitherCode()
        {
            const int Pieces = 11;
            const float Long = 7.3f, Turned = 0.61f;
            Vector3 along = new(Mathf.Cos(Turned), 0f, Mathf.Sin(Turned)), across = Vector3.Cross(along, Vector3.up);
            using var links = new NativeArray<StrainLink>(2, Allocator.TempJob);
            using var linkAt = new NativeArray<Vector3>(2, Allocator.TempJob);
            using var partAt = new NativeArray<Vector3>(Pieces, Allocator.TempJob);
            using var weight = new NativeArray<float>(Pieces, Allocator.TempJob);
            using var sag = new NativeArray<double>(Pieces, Allocator.TempJob);
            using var spanOf = new NativeArray<int>(Pieces, Allocator.TempJob);
            using var spans = new NativeArray<BendSpan>(1, Allocator.TempJob);
            using var bins = new NativeArray<double>(2 * BendJob.Cuts * 3, Allocator.TempJob);
            using var fast = new NativeArray<Vector2>(2, Allocator.TempJob);
            using var slow = new NativeArray<Vector2>(2, Allocator.TempJob);
            Fill(partAt, i => along * (Long * (i + 0.5f) / Pieces));
            Fill(weight, i => 310.7f + i * 13.3f);
            Fill(sag, i => 1.0 / (3 + i));
            Fill(links, i => new StrainLink { a = i * (Pieces - 1), b = -1, stiffness = 5200.3f });
            Fill(linkAt, i => along * (Long * i) + across * 0.07f);
            Fill(spans, _ => new BendSpan { along = along, across = across, from = 0f, fromAcross = -0.15f, length = Long, width = 0.3f });
            var job = new BendJob { links = links, linkAt = linkAt, partAt = partAt, weight = weight, sag = sag, spanOf = spanOf, spans = spans, parts = Pieces, joints = 2, count = 1, bins = bins, worst = fast };
            job.Schedule().Complete();
            job.worst = slow;
            job.Execute();
            Assert.That(fast[0].x, Is.GreaterThan(100f), "it is bent");
            Assert.That(slow.ToArray(), Is.EqualTo(fast.ToArray()));
        }

        static void Fill<T>(NativeArray<T> array, Func<int, T> with)
            where T : struct
        {
            for (int i = 0; i < array.Length; i++) array[i] = with(i);
        }
    }
}
