using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>With bending on, a deck that loses the pier under its middle snaps there if it is concrete and holds if it is steel.</summary>
    public class BendTests : BakingTests
    {
        // A beam 10 m long of ten parts of 100 kg, held up under its ends or only under the first.
        static Vector2 Bent(bool bothEnds)
        {
            const int parts = 10;
            var solver = new StrainSolver { bend = new BendSolver() };
            solver.Room(parts, parts + 1);
            solver.bend.Room(parts, parts + 1, 1);
            solver.parts = parts;
            int n = 0;
            void Join(int a, int b, float x) { solver.bend.linkAt[n] = new Vector3(x, 0f, 0f); solver.links[n++] = new StrainLink { a = a, b = b, stiffness = 5f }; }
            for (int i = 0; i < parts; i++)
            {
                solver.weight[i] = 100f; solver.sag[i] = 0.0;
                solver.bend.partAt[i] = new Vector3(i + 0.5f, 0f, 0f); solver.bend.spanOf[i] = 0;
                if (i > 0) Join(i - 1, i, i);
            }
            Join(0, -1, 0f);
            if (bothEnds) Join(parts - 1, -1, 10f);
            solver.joints = n;
            solver.bend.spans[0] = new BendSpan { along = Vector3.right, across = Vector3.forward, length = 10f, width = 1f, fromAcross = -0.5f };
            solver.bend.count = 1;
            solver.Schedule(); solver.Complete();
            var worst = solver.bend.worst[0];
            solver.bend.Release(); solver.Release();
            return worst;
        }

        [Test]
        public void ABeamIsBentAsTheBooksSay()
        {
            var both = Bent(true);
            Assert.That(both.x, Is.EqualTo(1250f).Within(15f), "held at both ends: weight times length over eight");
            Assert.That(both.y, Is.EqualTo(5f).Within(0.7f), "and worst in its middle");
            var one = Bent(false);
            Assert.That(one.x, Is.InRange(4200f, 5000f), "held at one end: weight times length over two, just beside the wall");
            Assert.That(one.y, Is.LessThan(1f), "worst where it is held");
        }

        // A deck of 16 m on a pier at each end and one under its middle; dressed, with heads on the piers, a road and parapets.
        static void Bridge(string material, Vector3 at, bool dressed = false)
        {
            var root = new GameObject((dressed ? "Dressed " : "Bridge ") + material);
            root.transform.position = at;
            void Box(string name, Vector3 centre, Vector3 size) => TestScene.Part(root, name, centre, size);
            float pier = dressed ? 3.6f : 4f;
            foreach (float x in new[] { -7.5f, 0f, 7.5f })
            {
                Box($"Pier {x:0}", new Vector3(x, pier / 2f, 0f), new Vector3(1f, pier, 3f));
                if (dressed) Box($"Head {x:0}", new Vector3(x, 3.8f, 0f), new Vector3(1.6f, 0.4f, 3f));
            }
            for (int i = 0; dressed && i < 4; i++)
            {
                float x = -6f + 4f * i;
                Box($"Road {i}", new Vector3(x, 4.44f, 0f), new Vector3(4f, 0.08f, 2.4f));
                foreach (float z in new[] { -1.35f, 1.35f }) Box($"Parapet {i} {z:0}", new Vector3(x, 4.7f, z), new Vector3(4f, 0.6f, 0.3f));
            }
            Box("Deck", new Vector3(0f, 4.2f, 0f), new Vector3(16f, 0.4f, 3f));
            var player = Bake(root, material);
            player.strain = player.bending = true;
        }

        static int Element(BakedBuilding building, string name) => System.Array.FindIndex(building.structure.elements, e => e.name == name);

        [UnityTest]
        public IEnumerator WithoutItsMiddlePierConcreteSnapsAndSteelHolds()
        {
            TestScene.WithGround();
            Bridge("Concrete", Vector3.zero);
            Bridge("Steel", Vector3.forward * 20f);
            Bridge("Concrete", Vector3.forward * 40f, true);
            Bridge("Steel", Vector3.forward * 60f, true);

            // First as the Editor shows it, before the game plays.
            var shares = new Dictionary<string, float>();
            foreach (var building in Object.FindObjectsByType<BakedBuilding>())
            {
                var trial = LoadPreview.Of(building);
                Assert.That(trial, Is.Not.Null);
                Assert.That(trial.Over, Is.Zero, "whole, nothing is over its limit");
                var side = new Ray(building.transform.TransformPoint(new Vector3(0f, 2f, -10f)), Vector3.forward);
                Assert.That(LoadPreview.Under(side), Is.EqualTo(Element(building, "Pier 0")), "a click on the pier finds the pier");
                trial.Toggle(Element(building, "Pier 0"));
                Debug.Log($"SHAPE preview {building.name}: {trial.Text()}");
                shares[building.name] = trial.Worst;
                trial.Whole();
            }
            Assert.That(shares["Bridge Concrete"], Is.GreaterThan(1f), "the preview says the concrete deck goes");
            Assert.That(shares["Bridge Steel"], Is.LessThan(1f), "and the steel one holds");
            Assert.That(shares["Dressed Concrete"], Is.GreaterThan(1f), "a road and parapets do not carry the deck they lie on");
            Assert.That(shares["Dressed Steel"], Is.LessThan(1f));
            LoadPreview.Of(null);

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 50; i++) yield return null;
            var snaps = new Dictionary<string, int>();
            foreach (var building in Object.FindObjectsByType<BakedBuilding>())
            {
                snaps[building.name] = 0;
                Assert.That(building.StandingShare, Is.EqualTo(1f).Within(1e-4f), "whole, it stands");
                building.Snapped += (b, at) => { snaps[b.name]++; Debug.Log($"SHAPE {b.name} snapped at {b.transform.InverseTransformPoint(at):F1}"); };
                building.Remove(building.transform.TransformPoint(new Vector3(0f, 1.8f, 0f)), 1.9f);
            }
            for (int i = 0; i < 400; i++) yield return null;
            foreach (var building in Object.FindObjectsByType<BakedBuilding>()) Debug.Log($"SHAPE {building.name} standing {building.StandingShare:0.00} stress {building.Stress:0.00} snaps {snaps[building.name]}");
            Assert.That(snaps["Bridge Concrete"], Is.GreaterThan(0));
            Assert.That(GameObject.Find("Bridge Concrete").GetComponent<BakedBuilding>().StandingShare, Is.LessThan(0.75f), "the concrete deck came down");
            Assert.That(snaps["Bridge Steel"], Is.Zero);
            Assert.That(GameObject.Find("Bridge Steel").GetComponent<BakedBuilding>().StandingShare, Is.GreaterThan(0.7f), "the steel deck holds");
            Assert.That(snaps["Dressed Concrete"], Is.GreaterThan(0));
            Assert.That(GameObject.Find("Dressed Concrete").GetComponent<BakedBuilding>().StandingShare, Is.LessThan(0.6f), "what lies on it and the head that hangs under it do not hold the broken deck up");
            Assert.That(snaps["Dressed Steel"], Is.Zero);
            Assert.That(GameObject.Find("Dressed Steel").GetComponent<BakedBuilding>().StandingShare, Is.GreaterThan(0.7f));
            yield return new ExitPlayMode();
        }
    }
}
