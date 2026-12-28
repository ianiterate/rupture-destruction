using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>With strain on, a column taken away leaves its load to the ones beside it, and what carries too much gives way after a while.</summary>
    public class StrainTests : BakingTests
    {
        static float[] Solve(float[] weight, params StrainLink[] links)
        {
            var solver = new StrainSolver();
            solver.Room(weight.Length, links.Length);
            solver.parts = weight.Length; solver.joints = links.Length;
            for (int i = 0; i < weight.Length; i++) solver.weight[i] = weight[i];
            for (int i = 0; i < links.Length; i++) solver.links[i] = links[i];
            solver.Schedule();
            solver.Complete();
            var carried = new float[weight.Length];
            for (int i = 0; i < carried.Length; i++) carried[i] = solver.carried[i];
            solver.Release();
            return carried;
        }

        [Test]
        public void ABeamOnTwoColumnsLeansOnTheStifferOneAndOnTheOtherAloneOnceThatIsGone()
        {
            // 0: a beam of 900 kg. 1 and 2: columns of 100 kg, the first twice as stiff.
            float[] weight = { 900f, 100f, 100f };
            var both = Solve(weight, new StrainLink { a = 0, b = 1, stiffness = 4f }, new StrainLink { a = 1, b = -1, stiffness = 4f }, new StrainLink { a = 0, b = 2, stiffness = 2f }, new StrainLink { a = 2, b = -1, stiffness = 2f });
            Assert.That(both[0], Is.EqualTo(900f).Within(2f), "the beam carries itself");
            Assert.That(both[1] + both[2], Is.EqualTo(1100f).Within(3f), "all of it comes down to the ground");
            Assert.That(both[1], Is.GreaterThan(both[2] * 1.5f), "the stiffer column takes more");
            var one = Solve(weight, new StrainLink { a = 0, b = 2, stiffness = 2f }, new StrainLink { a = 2, b = -1, stiffness = 2f }, new StrainLink { a = 1, b = -1, stiffness = 4f });
            Assert.That(one[2], Is.EqualTo(1000f).Within(3f), "the one that is left takes it all");
        }

        static void Column(BakedBuilding building, int storey, int x, int z)
        {
            string name = $"Column {storey} {x} {z}";
            foreach (var e in building.structure.elements)
                if (e.name == name) { building.Remove(building.transform.TransformPoint(e.bounds.center), 1.1f); return; }
            Assert.Fail($"no {name}");
        }

        static Vector3 PlaceOf(BakedBuilding building, string name)
        {
            foreach (var e in building.structure.elements) if (e.name == name) return building.transform.TransformPoint(e.bounds.center);
            Assert.Fail($"no {name}");
            return default;
        }

        [UnityTest]
        public IEnumerator AColumnGoneLoadsItsNeighboursAndARowGoneBringsTheTowerDownOneAfterAnother()
        {
            TestScene.WithGround();
            var tower = SampleTower.Create(Vector3.zero, 8);
            var player = tower.GetComponent<BakedBuilding>();
            player.strain = true;
            player.safety = 1.6f;
            Bake(tower);

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            int cracked = 0, breaks = 0, largest = 0;
            building.Strained += (_, _, share) => { cracked++; Assert.That(share, Is.GreaterThan(1f)); };
            building.Broke += (pieces, _) => { breaks++; largest = Mathf.Max(largest, pieces); };
            for (int i = 0; i < 100; i++) yield return null;
            Vector3 beside = PlaceOf(building, "Column 1 2 0"), far = PlaceOf(building, "Column 1 4 3");
            float before = building.StrainAt(beside), farBefore = building.StrainAt(far);
            Assert.That(before, Is.InRange(0.2f, 0.75f), "whole, a column carries what it was made for");
            Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f), "nothing gives way by itself");

            RupturePerf.ResetTotals();
            Column(building, 1, 1, 0);
            for (int i = 0; i < 100; i++) yield return null;
            float after = building.StrainAt(beside);
            Debug.Log($"SHAPE strain beside {before:0.00} to {after:0.00}, far {farBefore:0.00} to {building.StrainAt(far):0.00}, worst {building.Stress:0.00}");
            Debug.Log("SHAPE perf " + RupturePerf.Totals().Replace("\n", " | "));
            Assert.That(after, Is.GreaterThan(before * 1.1f), "its neighbour carries more");
            Assert.That(building.StrainAt(far) - farBefore, Is.LessThan((after - before) * 0.5f), "and more of it than a column far away");
            Assert.That(building.StandingShare, Is.GreaterThan(0.95f), "one column gone: it stands");
            int gone = System.Array.FindIndex(building.structure.elements, e => e.name == "Column 1 1 0");
            var (first, end) = building.structure.PiecesOf(gone);
            Assert.That(building.pieces.InPieces(gone), "it is cut through, so its colour lies on its pieces");
            Assert.That(Enumerable.Range(first, end - first).Count(building.pieces.StandsYet), Is.LessThan(end - first), "and not on those that left");

            for (int x = 0; x <= 4; x++) for (int z = 0; z <= 1; z++) if (x != 1 || z != 0) Column(building, 1, x, z);
            cracked = 0; breaks = 0;
            int steps = 0;
            for (; steps < 1000 && building.StandingShare > 0.15f; steps++) yield return null;
            Debug.Log($"SHAPE strain two rows gone: down after {steps * 0.02f:0.0} s, {cracked} cracked, {breaks} breaks, largest {largest}, standing {building.StandingShare:0.00}");
            Assert.That(building.StandingShare, Is.LessThan(0.15f), "two rows gone: it comes down");
            Assert.That(cracked, Is.GreaterThan(3), "parts cracked before they went");

            Assert.That(building.Restore());
            for (int i = 0; i < 50; i++) yield return null;
            Assert.That(building.StrainAt(beside), Is.EqualTo(before).Within(0.02f), "put back, it carries what it did");
            Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            yield return new ExitPlayMode();
        }
    }
}
