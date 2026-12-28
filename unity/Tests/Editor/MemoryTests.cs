using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What Rupture makes in play is shared where it can be, and gone when what it was made for is gone.</summary>
    public class MemoryTests
    {
        const string BakedAsset = "Assets/RuptureMemoryTest.asset";

        [TearDown]
        public void PutBack()
        {
            Time.captureDeltaTime = 0f;
            TestScene.Made = string.Empty;
            AssetDatabase.DeleteAsset(BakedAsset);
        }

        // Some alike towers, 40 m apart.
        static void Towers(int count, int storeys)
        {
            var tower = SampleTower.Create(Vector3.zero, storeys);
            tower.name = "Tower 0";
            BreakableBuildingBaker.Bake(tower, BakedAsset);
            for (int i = 1; i < count; i++) Object.Instantiate(tower.gameObject, Vector3.right * (40f * i), Quaternion.identity).name = $"Tower {i}";
        }

        static BakedBuilding Tower(int number) => GameObject.Find($"Tower {number}").GetComponent<BakedBuilding>();

        static int Named(string start) => Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name.StartsWith(start, System.StringComparison.Ordinal));

        // The same by name, so that what is left says itself what it is.
        static string Left(string start) => string.Join(", ", Resources.FindObjectsOfTypeAll<Mesh>().Where(m => m.name.StartsWith(start, System.StringComparison.Ordinal)).Select(m => $"{m.name} of {m.vertexCount} points"));

        [UnityTest, Timeout(600000)]
        public IEnumerator AlikeBuildingsShareTheirHullsAndTheLastTakesThemAway()
        {
            TestScene.WithGround();
            Towers(3, 3);
            yield return new EnterPlayMode();
            yield return null;
            int hulls = Named("Rupture_hull"), pieces = Tower(0).structure.shapes.Sum(s => s.pieces.Count(p => p.hull == HullKind.Convex && p.hullCount >= 4));
            Assert.That(hulls, Is.EqualTo(pieces).And.GreaterThan(0), "one for each piece of each shape, however many towers there are");
            Object.Destroy(Tower(1).gameObject);
            Object.Destroy(Tower(0).gameObject);
            yield return TestScene.Frames(2);
            Assert.That(Named("Rupture_hull"), Is.EqualTo(hulls), "the last tower still uses them");
            Object.Destroy(Tower(2).gameObject);
            yield return TestScene.Frames(2);
            Assert.That(Named("Rupture_hull"), Is.Zero);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NothingIsLeftOfABuildingThatFell([Values(false, true)] bool playEnds)
        {
            TestScene.WithGround();
            Towers(1, 3);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = 0.02f;
            TestScene.Made = "R";
            yield return null;
            Tower(0).mergeSettledAfter = 0.2f;
            Tower(0).Collapse(1f, 1f);
            for (int i = 0; i < 1500 && RubbleField.Triangles == 0; i++) yield return null;
            Assert.That(RubbleField.Triangles, Is.GreaterThan(0), "its rubble is merged");
            Assert.That(Named("Rubble"), Is.GreaterThan(0));
            if (!playEnds)
            {
                Object.Destroy(Tower(0).gameObject);
                Object.Destroy(RubbleField.Instance.gameObject);
                yield return TestScene.Frames(3);
                Assert.That(Left("Rubble") + Left("Rupture_hull"), Is.Empty);
                Assert.That(RubbleGeometry.Held, Is.Zero, "and no mesh is remembered");
            }
            yield return new ExitPlayMode();
            Assert.That(Named("Rubble") + Named("Rupture"), Is.Zero, "nothing of it stays in the Editor");
        }

        /// <summary>What the rubble field shows a moment after loading goes with it, also when it goes at once.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatRubbleIsRehearsedWithGoesWithTheField()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = 0.02f;
            RubbleField.Rehearse(GameObject.Find("Ground").GetComponent<Renderer>().sharedMaterial, Vector3.zero);
            Assert.That(Named("Rubble rehearsal"), Is.EqualTo(1));
            Object.Destroy(RubbleField.Instance.gameObject);
            yield return TestScene.Frames(3);
            Assert.That(Left("Rubble"), Is.Empty);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HeatedSteelLeavesNothingBehind()
        {
            TestScene.WithGround();
            var root = new GameObject("Frame");
            for (int i = 0; i < 4; i++) TestScene.Part(root, $"Column {i}", new Vector3((i % 2 - 0.5f) * 4f, 1.5f, (i / 2 - 0.5f) * 4f), new Vector3(0.25f, 3f, 0.25f)).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset("Steel");
            TestScene.Part(root, "Floor", new Vector3(0f, 3.1f, 0f), new Vector3(4.5f, 0.2f, 4.5f)).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset("Concrete");
            BreakableBuildingBaker.Bake(root.AddComponent<BreakableBuilding>(), BakedAsset);
            root.GetComponent<BakedBuilding>().safety = 4f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = 0.02f;
            var frame = GameObject.Find("Frame").GetComponent<BakedBuilding>();
            yield return TestScene.Frames(3);
            int before = TestScene.MadeMeshes;
            for (int i = 0; i < 200 && TestScene.MadeMeshes < before + 4; i++)
            {
                frame.Heated(Vector3.up * 1.5f, 8f, 1000f, 0.02f);
                yield return null;
            }
            Assert.That(TestScene.MadeMeshes, Is.GreaterThanOrEqualTo(before + 4), "each column has a mesh of its own to bend");
            // Cold again it costs nothing: nobody writes in its mesh any more.
            frame.coolTime = 0.1f;
            yield return TestScene.Frames(100);
            var bent = Resources.FindObjectsOfTypeAll<Mesh>().Where(m => m.name.EndsWith("(bent)", System.StringComparison.Ordinal)).ToArray();
            Assert.That(bent.Length, Is.GreaterThanOrEqualTo(4));
            foreach (var mesh in bent) mesh.SetUVs(HeatGlow.Channel, new Vector2[mesh.vertexCount]);
            yield return TestScene.Frames(5);
            var heat = new List<Vector2>();
            foreach (var mesh in bent)
            {
                mesh.GetUVs(HeatGlow.Channel, heat);
                Assert.That(heat, Is.All.EqualTo(Vector2.zero));
            }
            Object.Destroy(frame.gameObject);
            yield return TestScene.Frames(2);
            Assert.That(TestScene.MadeMeshes, Is.LessThanOrEqualTo(before));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WhatFlewOffKeepsItsMaterialWhenItsBuildingGoes()
        {
            TestScene.WithGround();
            Towers(2, 3);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = 0.02f;
            yield return TestScene.Frames(10);
            foreach (int i in new[] { 0, 1 }) RuptureBlast.At(Tower(i).transform.position + new Vector3(0f, 4f, -4f), 5e6f);
            yield return TestScene.Frames(3);
            Assert.That(RuptureDebris.Active, Is.GreaterThan(20));
            int kinds = RuptureDebris.Instance.Kinds.Count;
            var worn = Tower(0).structure.materials;
            Assert.That(kinds, Is.LessThanOrEqualTo(worn.Length * System.Enum.GetValues(typeof(DebrisShape)).Length), "alike towers throw the same kinds of debris");
            foreach (int i in new[] { 0, 1 }) Object.Destroy(Tower(i).gameObject);
            yield return TestScene.Frames(3);
            Assert.That(RuptureDebris.Active, Is.GreaterThan(20), "what flew off outlives them");
            Assert.That(RuptureDebris.Instance.Kinds.All(k => k.material), Is.True, "and is still drawn in what it was made of");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PastItsLimitRubbleGoesSeenAndSolidAlike()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            var field = RubbleField.Instance;
            field.maxTriangles = 40;
            var box = TestScene.Cube("Box", Vector3.down * 50f, Vector3.one);
            var mesh = box.GetComponent<MeshFilter>().sharedMesh;
            var material = box.GetComponent<Renderer>().sharedMaterial;
            for (int i = 0; i < 8; i++)
            {
                var at = new Vector3(i * 20f, 1f, 0f);
                var batch = field.Begin(at);
                batch.Add(mesh, 0, material, Matrix4x4.Translate(at));
                batch.AddBox(at, Quaternion.identity, Vector3.one, 0);
                field.Commit(batch, null);
                while (!batch.InPlace) yield return null;
            }
            yield return TestScene.Frames(3);
            yield return new WaitForFixedUpdate();
            Assert.That(RubbleField.Triangles, Is.EqualTo(36));
            int solid = 0;
            for (int i = 0; i < 8; i++) if (Physics.Raycast(new Vector3(i * 20f, 5f, 0f), Vector3.down, out var hit, 10f) && hit.point.y > 0.5f) solid++;
            Assert.That(solid, Is.EqualTo(3), "three boxes are seen, and three can be stood on");
            yield return new ExitPlayMode();
        }

        static IEnumerator BreakAgain(BreakableObject one, int times)
        {
            int before = TestScene.MadeMeshes;
            for (int i = 0; i < times; i++)
            {
                one.Restore();
                yield return TestScene.Frames(2);
                one.Break(one.transform.position, Vector3.zero, 1e6f);
                yield return TestScene.Frames(2);
                Assert.That(TestScene.MadeMeshes, Is.EqualTo(before), "it breaks into the same meshes each time");
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ABrokenObjectLeavesNothingBehind([Values("broken", "held together", "sliced", "pieces broken again", "put back and broken again")] string how)
        {
            TestScene.WithGround();
            var made = TestScene.Breakable(Vector3.up * 2f, 20, cutAhead: true);
            if (how == "held together") made.holdTogether = true;
            if (how == "pieces broken again") made.breakAgain = 1;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = 0.02f;
            var one = GameObject.Find("Breakable").GetComponent<BreakableObject>();
            while (!one.IsReady) yield return null;
            TestScene.Made = one.name;
            Assert.That(TestScene.MadeMeshes, Is.GreaterThanOrEqualTo(20), "it is cut ahead");
            if (how == "sliced")
                foreach (var part in one.Slice(new Plane(Vector3.up, one.transform.position))) part.Break(part.transform.position, Vector3.zero, 1e6f);
            else one.Break(one.transform.position, Vector3.zero, 1e6f);
            yield return TestScene.Frames(2);
            if (how == "pieces broken again") foreach (var piece in one.Pieces.ToArray()) piece.GetComponent<BreakableObject>().Break(piece.position, Vector3.zero, 1e6f);
            if (how == "put back and broken again") yield return BreakAgain(one, 3);
            Object.Destroy(one.gameObject);
            yield return TestScene.Frames(2);
            var pieces = Object.FindObjectsByType<MeshFilter>().Where(f => f.name.StartsWith("Breakable", System.StringComparison.Ordinal)).ToArray();
            Assert.That(pieces.Length, Is.GreaterThan(1));
            Assert.That(pieces.All(f => f.sharedMesh), Is.True, "its pieces outlive it");
            foreach (var left in Object.FindObjectsByType<Transform>()) if (left && left.name.StartsWith("Breakable", System.StringComparison.Ordinal)) Object.Destroy(left.gameObject);
            yield return TestScene.Frames(2);
            Assert.That(TestScene.MadeMeshes, Is.Zero, "and take their meshes with them");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ACopyOfAPieceOutlivesThePiece()
        {
            TestScene.WithGround();
            TestScene.Breakable(Vector3.up * 2f);
            yield return new EnterPlayMode();
            var one = GameObject.Find("Breakable").GetComponent<BreakableObject>();
            one.Break(one.transform.position, Vector3.zero, 1e6f);
            var piece = one.Pieces[0].gameObject;
            var copy = Object.Instantiate(piece);
            Object.Destroy(one.gameObject);
            Object.Destroy(piece);
            yield return TestScene.Frames(3);
            Assert.That(copy.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
            Assert.That((bool)copy.GetComponent<MeshFilter>().sharedMesh, Is.True);
            yield return new ExitPlayMode();
        }
    }
}
