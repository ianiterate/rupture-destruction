using System;
using System.IO;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>The impact forecast: near what was measured, right about which way a change goes, and it leaves the scene alone.</summary>
    public class ImpactTests
    {
        const string Asset = "Assets/RuptureImpactTest_Baked.asset";

        [SetUp]
        public void EmptyScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [TearDown]
        public void RemoveAsset() => AssetDatabase.DeleteAsset(Asset);

        static ImpactPlan Plan(BreakableBuilding building, int copies, int falling) =>
            new() { building = building, copies = copies, falling = falling, machine = 1f };

        [Test]
        public void ASampleOfTheBuildingFindsTheSizeOfItsBake()
        {
            var tower = SampleTower.Create(Vector3.zero, 4);
            int meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            var guess = RuptureImpact.Forecast(Plan(tower, 1, 1));
            Assert.That(guess.SizeEstimated, "it is not baked yet");
            Assert.That(Resources.FindObjectsOfTypeAll<Mesh>().Length, Is.EqualTo(meshes), "the look leaves nothing behind");
            Assert.That(!tower.baked, "and bakes nothing");

            var baked = BreakableBuildingBaker.Bake(tower, Asset);
            var sure = RuptureImpact.Forecast(Plan(tower, 1, 1));
            Assert.That(sure.SizeEstimated, Is.False);
            Assert.That(sure.Pieces, Is.EqualTo(baked.pieceCount));
            Assert.That(guess.Pieces, Is.EqualTo(sure.Pieces).Within(15).Percent);
            Assert.That(guess.MemoryMb, Is.EqualTo(sure.MemoryMb).Within(20).Percent);
            Assert.That(guess.Mass, Is.EqualTo(sure.Mass).Within(3).Percent);
            long file = new FileInfo(Asset).Length;
            Assert.That(sure.DiskMb * 1024f * 1024f, Is.EqualTo((float)file).Within(15).Percent, "what it says of the file is what was written");
        }

        [Test]
        public void EachChangeMovesTheNumbersTheWayItDoesInAGame()
        {
            var tower = SampleTower.Create(Vector3.zero, 4);
            BreakableBuildingBaker.Bake(tower, Asset);
            var one = RuptureImpact.Forecast(Plan(tower, 10, 1));
            var three = RuptureImpact.Forecast(Plan(tower, 10, 3));
            Assert.That(three.FrameMs, Is.GreaterThan(one.FrameMs * 1.5f), "more at once costs frame time");
            Assert.That(three.MemoryMb, Is.EqualTo(one.MemoryMb).Within(10).Percent, "and next to no memory");

            var designs = Plan(tower, 10, 1);
            designs.designs = 10;
            Assert.That(RuptureImpact.Forecast(designs).MemoryMb, Is.GreaterThan(one.MemoryMb * 4f), "ten designs share nothing");

            var fine = Plan(tower, 10, 1);
            fine.pieceMass = 75f;
            fine.maxPieces = 200;
            var smaller = RuptureImpact.Forecast(fine);
            Assert.That(smaller.Pieces, Is.GreaterThan(one.Pieces * 2));
            Assert.That(smaller.MemoryMb, Is.GreaterThan(one.MemoryMb * 1.2f), "smaller pieces cost memory");
            Assert.That(tower.pieceMass, Is.EqualTo(300f), "trying it out changes nothing");

            var slabs = Plan(tower, 10, 1);
            slabs.pattern = FracturePattern.Slabs;
            var voxels = Plan(tower, 10, 1);
            voxels.pattern = FracturePattern.Voxels;
            Assert.That(RuptureImpact.Forecast(slabs).MemoryMb, Is.GreaterThan(RuptureImpact.Forecast(voxels).MemoryMb * 1.5f), "a pattern has its price");

            var limited = Plan(tower, 10, 3);
            limited.maxBodies = 300;
            var few = RuptureImpact.Forecast(limited);
            limited.maxBodies = 1200;
            var many = RuptureImpact.Forecast(limited);
            Assert.That(few.MostMoving, Is.EqualTo(300));
            Assert.That(few.OneThreadStepMs, Is.EqualTo(0.63f).Within(20).Percent, "measured");
            Assert.That(many.OneThreadStepMs, Is.EqualTo(2.98f).Within(20).Percent, "measured");
            limited.machine = 8f;
            Assert.That(string.Join(" ", RuptureImpact.Forecast(limited).Advice), Does.Contain("Max Bodies of"), "too much for one slow thread");

            var slow = Plan(tower, 10, 1);
            slow.machine = 3f;
            Assert.That(RuptureImpact.Forecast(slow).FrameMs, Is.EqualTo(one.FrameMs * 3f).Within(1).Percent);
        }

        [Test]
        public void TheVerdictSaysWhatFitsAndWhatToDo()
        {
            var tower = SampleTower.Create(Vector3.zero);
            var plan = Plan(tower, 10, 10);
            plan.targetFps = 120f;
            var heavy = RuptureImpact.Forecast(plan);
            Assert.That(heavy.Verdict, Is.EqualTo(ImpactVerdict.TooHeavy));
            Assert.That(heavy.Advice, Is.Not.Empty);
            Assert.That(heavy.MostAtOnce, Is.LessThan(10));

            var house = SampleBuilding.Create(Vector3.right * 100f, 2);
            var light = Plan(house, 1, 1);
            light.targetFps = 30f;
            var easy = RuptureImpact.Forecast(light);
            Assert.That(easy.Verdict, Is.EqualTo(ImpactVerdict.Smooth));
            StringAssert.Contains("Smooth", easy.Summary);
            StringAssert.Contains(" to ", RuptureImpact.Compare(easy, heavy));
            Assert.That(RuptureImpact.Forecast(new ImpactPlan()), Is.Null, "no building, no forecast");
        }

        [Test]
        public void ABenchmarkFromAnotherMachineSetsTheScale()
        {
            var tower = SampleTower.Create(Vector3.zero, 4);
            var baked = BreakableBuildingBaker.Bake(tower, Asset);
            float here = RuptureImpact.Forecast(Plan(tower, 2, 2)).FrameMs;
            string csv = Path.Combine(Application.temporaryCachePath, "rupture-impact-test.csv");
            File.WriteAllText(csv, FormattableString.Invariant($"objects,standing_ms,mean_ms\n2,1,{1f + here * 2.5f}\n"));
            try { Assert.That(RuptureImpact.MachineFrom(csv, baked), Is.EqualTo(2.5f).Within(2).Percent); }
            finally { File.Delete(csv); }
            Assert.That(RuptureImpact.MachineFrom(csv, baked), Is.Zero, "no file, no answer");
        }
    }
}
