using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What nothing joins to the ground changes nothing for the rest of a building, is named, and is not made by the bake itself.</summary>
    public class FloatingTests : BakingTests
    {
        const float Storey = 3f, Bay = 5f;

        // Three storeys of nine columns and a floor on each, a parapet on the roof that carries nothing, and beside it a block in the air.
        static BreakableBuilding Frame(bool block)
        {
            var root = new GameObject(block ? "Frame with a block" : "Frame");
            for (int s = 0; s < 3; s++)
            {
                for (int x = 0; x < 3; x++)
                    for (int z = 0; z < 3; z++)
                        TestScene.Part(root, $"Column {s} {x} {z}", new Vector3(x * Bay, s * Storey + 1.35f, z * Bay), new Vector3(0.4f, 2.7f, 0.4f));
                TestScene.Part(root, $"Floor {s}", new Vector3(Bay, s * Storey + 2.85f, Bay), new Vector3(2f * Bay + 0.6f, 0.3f, 2f * Bay + 0.6f));
            }
            TestScene.Part(root, "Parapet", new Vector3(Bay, 9.4f, -0.1f), new Vector3(4f, 0.8f, 0.3f));
            if (block)
            {
                // (Two parts that lean on each other: such a group is what the sums never came to rest with.)
                TestScene.Part(root, "Block", new Vector3(30f, 5f, Bay), new Vector3(3f, 3f, 3f));
                TestScene.Part(root, "Block floor", new Vector3(30f, 3.4f, Bay), new Vector3(8f, 0.2f, 8f));
            }
            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset("Concrete");
            building.pieceMass = 400f;
            return building;
        }

        static BakedBuilding Preview(BreakableBuilding building, bool bending)
        {
            var player = building.GetComponent<BakedBuilding>();
            player.strain = true; player.bending = bending;
            player.BeginPreview();
            return player;
        }

        static Dictionary<string, float> Strains(BakedBuilding player)
        {
            var strains = new Dictionary<string, float>();
            for (int m = 0; m < player.structure.elements.Length; m++)
                if (player.strainer.TryStrainOf(m, out float carries)) strains[player.structure.elements[m].name] = carries;
            return strains;
        }

        static void Same(Dictionary<string, float> expected, Dictionary<string, float> found, float within, string when, float atLeast = 1e-3f)
        {
            foreach (var kv in expected)
                if (!kv.Key.StartsWith("Block", System.StringComparison.Ordinal) && found.TryGetValue(kv.Key, out float now)) Assert.That(now, Is.EqualTo(kv.Value).Within(Mathf.Max(atLeast, kv.Value * within)), $"{kv.Key} {when}");
        }

        [Test]
        public void ABlockInTheAirChangesNothingForTheRest([Values] bool bending)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bare = Frame(false);
            Assert.That(FloatingParts.Find(Bake(bare)), Is.Empty);
            var with = Frame(true);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Frame with a block: nothing joins these to the ground .*Block \\(64[.,]8 t\\), Block floor \\(30[.,]7 t\\)"));
            var floating = FloatingParts.Find(Bake(with));
            Assert.That(floating.Count, Is.EqualTo(2));
            Assert.That(floating[0].mass, Is.EqualTo(27f * 2400f).Within(10f));

            var one = Preview(bare, bending);
            var other = Preview(with, bending);
            var expected = Strains(one);
            Assert.That(expected["Column 0 1 1"], Is.GreaterThan(0.2f), "a column carries something");
            Same(expected, Strains(other), 0.02f, "whole");

            // And once a column is gone.
            var falls = new List<int>();
            var gone = new[] { System.Array.FindIndex(one.structure.elements, e => e.name == "Column 0 0 0") };
            one.PreviewWithout(gone, falls);
            other.PreviewWithout(gone, falls);
            Assert.That(falls.Count, Is.EqualTo(2), "the block and its floor are what falls");
            Same(Strains(one), Strains(other), 0.02f, "with a column gone");
            one.EndPreview(); other.EndPreview();

            bool named = false;
            foreach (var finding in RuptureChecker.Check()) named |= finding.About == other && finding.Message.Contains("Block (");
            Assert.That(named, "the scene check names it");
        }

        [UnityTest]
        public IEnumerator ACrumbOfWhatCarriesNothingChangesNothingElse()
        {
            TestScene.WithGround();
            var frame = Frame(true);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Block"));
            Bake(frame);
            frame.GetComponent<BakedBuilding>().strain = true;

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var player = Object.FindAnyObjectByType<BakedBuilding>();
            for (int i = 0; i < 100; i++) yield return null;
            var before = Strains(player);
            int cracked = 0;
            player.Strained += (_, _, _) => cracked++;
            player.Remove(player.transform.TransformPoint(new Vector3(Bay - 1.9f, 9.7f, -0.1f)), 0.3f);
            for (int i = 0; i < 150; i++) yield return null;
            var after = Strains(player);
            Assert.That(player.StandingShare, Is.InRange(0.3f, 0.999f), "the crumb and the block are gone, and nothing else");
            Assert.That(cracked, Is.Zero);
            before.Remove("Parapet");
            Assert.That(after.Count, Is.GreaterThan(before.Count - 3));
            foreach (var kv in before) if (!kv.Key.StartsWith("Block", System.StringComparison.Ordinal)) Assert.That(after.ContainsKey(kv.Key), kv.Key);
            // (The floor under the parapet carries next to nothing: there half a hundredth of what it can bear is near enough.)
            Same(before, after, 0.05f, "after the crumb", 5e-3f);
            yield return new ExitPlayMode();
        }

        // A wall 0.3 m thick with an opening through it, as one closed solid.
        static Mesh WallWithOpening(Vector2 size, Vector2 opening)
        {
            var corners = new List<Vector3>();
            var triangles = new List<int>();
            const float half = 0.15f;
            Vector2[] around = { new(-0.5f, -0.5f), new(0.5f, -0.5f), new(0.5f, 0.5f), new(-0.5f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                Vector2 o = Vector2.Scale(around[i], size), p = Vector2.Scale(around[(i + 1) % 4], size), q = Vector2.Scale(around[(i + 1) % 4], opening), r = Vector2.Scale(around[i], opening);
                Quad(At(r, -half), At(q, -half), At(p, -half), At(o, -half));
                Quad(At(o, half), At(p, half), At(q, half), At(r, half));
                Quad(At(o, -half), At(p, -half), At(p, half), At(o, half));
                Quad(At(r, half), At(q, half), At(q, -half), At(r, -half));
            }
            var mesh = new Mesh { name = "Wall with opening" };
            mesh.SetVertices(corners);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;

            static Vector3 At(Vector2 p, float z) => new(p.x, p.y, z);

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = corners.Count;
                corners.Add(a); corners.Add(b); corners.Add(c); corners.Add(d);
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
        }

        [Test]
        public void APaneInAnOpeningIsJoinedToTheWallRoundIt()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("House");
            var mesh = WallWithOpening(new Vector2(4f, 3f), new Vector2(1.6f, 1.2f));
            Assert.That(MeshSlicer.Volume(mesh), Is.EqualTo((12f - 1.92f) * 0.3f).Within(0.01f), "the wall is a closed solid");
            TestScene.Part(root, "Wall", new Vector3(0f, 1.5f, 0f), mesh);
            TestScene.Part(root, "Pane", new Vector3(0f, 1.5f, 0f), new Vector3(1.58f, 1.18f, 0.02f)).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset("Glass");
            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset("Concrete");
            var baked = Bake(building);
            int pane = System.Array.FindIndex(baked.elements, e => e.name == "Pane");
            float area = 0f;
            var sides = new HashSet<Vector2Int>();
            foreach (var l in baked.links)
            {
                if (l.b < 0) continue;
                baked.Locate(l.a, out int a, out _); baked.Locate(l.b, out int b, out _);
                if (a != pane && b != pane) continue;
                area += l.area;
                Vector3 off = l.point - new Vector3(0f, 1.5f, 0f);
                sides.Add(Mathf.Abs(off.x) / 0.8f > Mathf.Abs(off.y) / 0.6f ? new Vector2Int((int)Mathf.Sign(off.x), 0) : new Vector2Int(0, (int)Mathf.Sign(off.y)));
            }
            Debug.Log($"SHAPE pane joined over {area:0.000} m2 on {sides.Count} sides");
            Assert.That(sides.Count, Is.EqualTo(4), "held on every side");
            Assert.That(area, Is.InRange(0.05f, 0.25f), "by its rim (0.11 m2), not by all its face (1.9 m2)");
            Assert.That(FloatingParts.Find(baked), Is.Empty);
        }

        static void AllOne(BakedStructure baked)
        {
            foreach (var shape in baked.shapes)
            {
                var reached = new HashSet<int> { 0 };
                for (int before = 0; before < reached.Count;)
                {
                    before = reached.Count;
                    foreach (var l in shape.links) if (reached.Contains(l.a) || reached.Contains(l.b)) { reached.Add(l.a); reached.Add(l.b); }
                }
                Assert.That(reached.Count, Is.EqualTo(shape.pieces.Length), $"every piece of {shape.whole.name} is linked to the rest");
                foreach (var l in shape.links) Assert.That(l.area > 0f && l.strength > 0f && !float.IsNaN(l.point.x));
            }
        }

        [Test]
        public void EveryPieceOfAShapeIsLinkedToTheRestOfIt()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AllOne(Bake(SampleTower.Create(Vector3.zero, 3)));
            AllOne(Bake(Frame(false)));
            // Take away every link of three pieces and of a pair: each is joined again, to one that lies against it.
            var baked = Bake(Frame(false));
            var shape = System.Array.Find(baked.shapes, x => x.pieces.Length > 12);
            var links = new List<BakedLink>(shape.links);
            links.RemoveAll(l => l.a < 3 || l.b < 3 || (l.a < 5 != l.b < 5));
            int left = links.Count;
            StructureBaker.LinkLoose(shape, links, 3e6f, 1f);
            Assert.That(links.Count, Is.GreaterThanOrEqualTo(left + 3));
            for (int i = left; i < links.Count; i++)
            {
                Bounds a = shape.pieces[links[i].a].bounds, b = shape.pieces[links[i].b].bounds;
                a.Expand(0.1f); b.Expand(0.1f);
                Assert.That(a.Contains(links[i].point) && b.Contains(links[i].point), "joined where they are nearest");
            }
            shape.links = links.ToArray();
            AllOne(baked);
        }

        [Test]
        public void WithoutAnythingFloatingTheStrengthsAreWhatTheyWere()
        {
            // Compared with version beb783d, before floating parts were left out; read again when floors came to pass weight
            // straight down between what stands on them and under them, which changed most of these without anything floating.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Were(Frame(false), ("Column 0 0 0", 0.2858f), ("Column 0 1 1", 0.3398f), ("Floor 1", 0.3138f));
            Were(SampleTower.Create(Vector3.zero, 10), ("Column 0 1 1", 0.8269f), ("Column 3 4 3", 0.7976f), ("Column 7 2 0", 0.7760f), ("Panel Front 4 1", 0.1787f), ("Floor 0 0 0", 0.4604f));

            static void Were(BreakableBuilding building, params (string name, float share)[] before)
            {
                Bake(building);
                var player = Preview(building, true);
                var now = Strains(player);
                foreach (var (name, share) in before) Assert.That(now[name], Is.EqualTo(share).Within(0.002f), name);
                player.EndPreview();
            }
        }

        // A stack of so many blocks of 1 kg: the sums need about as many rounds as it is high.
        static StrainSolver Stack(int blocks, int mostRounds, bool onTheGround)
        {
            var solver = new StrainSolver { mostRounds = mostRounds };
            solver.Room(blocks, blocks);
            solver.parts = blocks;
            solver.joints = onTheGround ? blocks : blocks - 1;
            for (int i = 0; i < blocks; i++) { solver.weight[i] = 1f; solver.links[i] = new StrainLink { a = i, b = i + 1 < blocks ? i + 1 : -1, stiffness = 1f }; }
            solver.Schedule();
            solver.Complete();
            return solver;
        }

        [Test]
        public void TheLoadsAreWorkedOutUntilAllTheWeightReachesTheGroundAndItIsKnownWhenTheyAreNot()
        {
            var high = Stack(1500, StrainJob.RoundsInPlay, true);
            Assert.That(high.Rounds, Is.GreaterThan(StrainJob.Lot), "it goes on where it used to stop");
            Assert.That(high.Settled);
            Assert.That(high.carried[1499], Is.EqualTo(1500f).Within(15f), "the lowest carries them all");
            high.Release();
            var cutShort = Stack(1500, StrainJob.Lot, true);
            Assert.That(cutShort.Settled, Is.False);
            cutShort.Release();
            var floating = Stack(20, StrainJob.RoundsInPlay, false);
            Assert.That(floating.Settled, Is.False, "nothing of it reaches the ground");
            floating.Release();
        }
    }
}
