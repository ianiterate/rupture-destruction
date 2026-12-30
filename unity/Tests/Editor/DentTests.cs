using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Metal that is dented and bent: where it was struck, as far as the blow was hard, for good, and never more than a look.</summary>
    public class DentTests : BakingTests
    {
        static readonly Bounds plate = new(Vector3.zero, new Vector3(2f, 2f, 0.02f));

        static SteelGives.Metal Steel(Bounds box, int dents = 24) => new() { box = box, section = 0.01f, yield = 250e6f, softer = 1f, dents = dents };

        static void Part(GameObject root, string name, Vector3 at, Vector3 size, string material)
        {
            var part = TestScene.Part(root, name, at, size);
            part.AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset(material);
        }

        // Four posts of steel with a block of concrete on them.
        static BakedBuilding Table(string name)
        {
            var root = new GameObject(name);
            for (int c = 0; c < 4; c++) Part(root, "Post" + c, new Vector3(c % 2 == 0 ? -1.5f : 1.5f, 1.5f, c < 2 ? -1.5f : 1.5f), new Vector3(0.12f, 3f, 0.12f), "Steel");
            Part(root, "Block", new Vector3(0f, 3.5f, 0f), new Vector3(3.4f, 1f, 3.4f), "Concrete");
            return Bake(root);
        }

        static BakedBuilding Find(string name) => GameObject.Find(name).GetComponent<BakedBuilding>();

        static int IndexOf(BakedBuilding building, string name) => System.Array.FindIndex(building.structure.elements, e => e.name == name);

        // A ball that flies level into something.
        static Rigidbody Throw(Vector3 from, Vector3 speed, float mass)
        {
            // (Where it starts first: a body of its own takes it from there.)
            var round = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            round.transform.position = from;
            round.transform.localScale = Vector3.one * 0.4f;
            var ball = round.AddComponent<Rigidbody>();
            ball.mass = mass; ball.useGravity = false; ball.linearVelocity = speed;
            return ball;
        }

        static float Bend(BentShape shape, Vector3 at) => (shape.Moved(at) - at).magnitude;

        [Test]
        public void ADentIsDeepestWhereItWasStruckAndEndsRoundIt()
        {
            var shape = new BentShape(plate);
            Assert.That(shape.Push(Vector3.zero, Vector3.forward * 0.1f, 0.5f, 24));
            Assert.That(shape.Moved(Vector3.zero).z, Is.EqualTo(0.1f).Within(1e-4f));
            float before = 1f;
            for (float x = 0f; x < 0.7f; x += 0.02f)
            {
                float deep = Bend(shape, Vector3.right * x);
                Assert.That(deep, Is.LessThanOrEqualTo(before + 1e-5f), "it only gets shallower");
                before = deep;
            }

            Assert.That(before, Is.Zero);
            Assert.That(shape.Moves(new Bounds(Vector3.right * 0.9f, Vector3.one * 0.05f)), Is.False);
            shape.Straighten();
            Assert.That(shape.IsBent, Is.False);
        }

        [Test]
        public void TheHarderTheBlowTheDeeperTheDent()
        {
            float before = 0f;
            foreach (float energy in new[] { 200f, 2000f, 20000f })
            {
                var shape = new BentShape(plate);
                SteelGives.Take(shape, new SteelGives.Blow { at = Vector3.zero, way = Vector3.forward, energy = energy, radius = 0.2f }, Steel(plate));
                float deep = shape.Moved(Vector3.zero).z;
                Assert.That(deep, Is.GreaterThan(before * 2f));
                before = deep;
            }

            Assert.That(before, Is.InRange(0.02f, 0.3f), "a sheet struck by a ton at a run is pushed in by a hand or two");
        }

        [Test]
        public void ThereAreNoMoreDentsThanAllowed()
        {
            var shape = new BentShape(plate);
            for (int i = 0; i < 50; i++) shape.Push(new Vector3((i % 10 * 0.2f) - 0.9f, (i / 10 * 0.4f) - 0.8f, 0f), Vector3.forward * 0.01f, 0.05f, 8);
            Assert.That(shape.Dents, Is.EqualTo(8));
            float had = Bend(shape, new Vector3(-0.9f, -0.8f, 0f));
            Assert.That(shape.Push(new Vector3(-0.9f, -0.8f, 0f), Vector3.forward * 0.01f, 0.05f, 8), "those it has are deepened");
            Assert.That(Bend(shape, new Vector3(-0.9f, -0.8f, 0f)), Is.GreaterThan(had));
        }

        [Test]
        public void ABeamBendsBetweenItsEnds()
        {
            var box = new Bounds(Vector3.zero, new Vector3(0.2f, 4f, 0.2f));
            var shape = new BentShape(box);
            SteelGives.Take(shape, new SteelGives.Blow { at = new Vector3(0.1f, 0.5f, -0.1f), way = Vector3.forward, energy = 60000f, radius = 0.3f }, Steel(box));
            Assert.That(shape.Bows);
            Assert.That(shape.Moved(Vector3.up * 0.5f).z, Is.GreaterThan(0.05f), "the way it was struck");
            Assert.That(Bend(shape, Vector3.up * 2f) + Bend(shape, Vector3.down * 2f), Is.Zero.Within(1e-4f), "its ends stay where they are held");
            Vector3 one = shape.Moved(new Vector3(0.1f, 0.5f, 0f)) - shape.Moved(new Vector3(-0.1f, 0.5f, 0f));
            Assert.That(Mathf.Abs(one.z), Is.GreaterThan(1e-3f), "struck beside its middle, it twists");
        }

        [Test]
        public void ABentMeshHasNoGapsAndFacesOutward([Values(0, 5)] int moreBlows)
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var scale = new Vector3(2f, 2f, 0.5f);
            var shape = new BentShape(new Bounds(Vector3.zero, scale));
            // (Over an edge, so that two sides that share no corners bend together.)
            shape.Push(new Vector3(1f, 0f, -0.25f), new Vector3(-0.15f, 0f, 0.15f), 0.6f, 24);
            using var bent = new BentMesh(cube, scale, shape);
            Assert.That(bent.Follow());
            Assert.That(bent.Follow(), Is.False, "nothing changed since");
            for (int i = 0; i < moreBlows; i++)
            {
                shape.Push(new Vector3(-0.8f + (0.35f * i), 0.5f - (0.2f * i), -0.25f), Vector3.forward * 0.05f, 0.25f, 24);
                Assert.That(bent.Follow());
            }

            using (var atOnce = new BentMesh(cube, scale, shape))
            {
                atOnce.Follow();
                Assert.That(bent.Points, Is.EqualTo(atOnce.Points).Within(25).Percent, "as fine after one blow at a time as after all of them at once");
            }

            var at = bent.Mesh.vertices;
            var normals = bent.Mesh.normals;
            var corners = bent.Mesh.triangles;
            Assert.That(at.Length, Is.InRange(100, 16000), "finer where it bends");
            Assert.That(normals.Select(n => n.magnitude), Is.All.EqualTo(1f).Within(1e-3f));
            var edges = new Dictionary<(Vector3Int, Vector3Int), int>();
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3Int a = Key(at[corners[i]]), b = Key(at[corners[i % 3 == 2 ? i - 2 : i + 1]]);
                if (a == b) continue;
                edges[(a, b)] = edges.GetValueOrDefault((a, b)) + 1;
                edges[(b, a)] = edges.GetValueOrDefault((b, a)) - 1;
            }

            Assert.That(edges.Values, Is.All.Zero, "every edge has a triangle on either side");
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 across = Vector3.Cross(at[corners[i + 1]] - at[corners[i]], at[corners[i + 2]] - at[corners[i]]);
                if (across.sqrMagnitude > 1e-12f) Assert.That(Vector3.Dot(across, normals[corners[i]] + normals[corners[i + 1]] + normals[corners[i + 2]]), Is.GreaterThan(0f));
            }

            static Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 20000f);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator WhatStrikesADentableObjectLeavesADent()
        {
            TestScene.WithGround();
            TestScene.Cube("Tank", new Vector3(0f, 1.5f, 0f), new Vector3(2f, 2f, 1f)).AddComponent<DentableObject>();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var tank = GameObject.Find("Tank").GetComponent<DentableObject>();
            var filter = tank.GetComponent<MeshFilter>();
            var straight = filter.sharedMesh;
            int told = 0, had = TestScene.MadeMeshes;
            tank.Dented += (_, _) => told++;
            Throw(new Vector3(0f, 1.5f, -2f), Vector3.forward, 50f);
            yield return TestScene.Seconds(2f);
            Assert.That(tank.Dents, Is.Zero, "too slow");
            Throw(new Vector3(0.5f, 1.8f, -2f), Vector3.forward * 10f, 50f);
            yield return TestScene.Seconds(1f);
            Assert.That(tank.Dents, Is.EqualTo(1));
            Assert.That(told, Is.EqualTo(1));
            Assert.That(filter.sharedMesh, Is.Not.EqualTo(straight), "it is drawn dented");
            Assert.That(filter.sharedMesh.vertices.Min(p => (p - new Vector3(0.25f, 0.15f, -0.5f)).magnitude), Is.GreaterThan(0.005f), "pushed in where the ball struck");
            RuptureBlast.At(new Vector3(-2f, 1.5f, 0f), 1e6f);
            yield return TestScene.Frames(2);
            Assert.That(tank.Dents, Is.EqualTo(2), "and by a blast");
            Assert.That(RuptureManager.RestoreAll(), Is.EqualTo(1));
            Assert.That(filter.sharedMesh, Is.EqualTo(straight));
            Object.Destroy(tank.gameObject);
            yield return TestScene.Frames(3);
            Assert.That(TestScene.MadeMeshes, Is.EqualTo(had), "its mesh went with it");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AMarkOnWhatIsDentedGoesInWithIt()
        {
            TestScene.WithGround();
            TestScene.Cube("Tank", new Vector3(0f, 1.5f, 0f), new Vector3(2f, 2f, 1f)).AddComponent<DentableObject>();
            yield return new EnterPlayMode();
            var tank = GameObject.Find("Tank").GetComponent<DentableObject>();
            var struck = new Vector3(0.3f, 1.7f, -0.5f);
            Assert.That(RuptureMarks.Leave(tank.GetComponent<Collider>(), struck, Vector3.back, 0.03f));
            float Out() => RuptureMarks.Instance.Bearers.Single().All.Single().corners.Min(c => tank.transform.TransformPoint(c.at).z);
            Assert.That(RuptureMarks.Instance.Bearers.Single().All.Single().mark.look, Is.EqualTo(MarkLook.Pierced), "it is of metal");
            Assert.That(Out(), Is.EqualTo(-0.5f).Within(1e-3f));
            tank.softness = 10f;
            Assert.That(tank.Dent(struck, Vector3.forward, 5000f, 0.3f));
            yield return TestScene.Frames(2);
            float deep = tank.GetComponent<MeshFilter>().sharedMesh.vertices.Where(p => p.z < 0f && ((Vector2)(p - tank.transform.InverseTransformPoint(struck))).magnitude < 0.05f).Max(p => p.z + 0.5f);
            Assert.That(deep, Is.GreaterThan(0.04f), "a deep one, deeper than a mark reaches");
            Assert.That(Out(), Is.GreaterThan(-0.5f + (deep * 0.3f)), "the mark went in with the metal");
            tank.Restore();
            yield return TestScene.Frames(2);
            Assert.That(Out(), Is.EqualTo(-0.5f).Within(1e-3f), "and out again");
            yield return new ExitPlayMode();
        }

        // Struck, shot and blasted with far more than would break it: one post as it is, and one that blows may break.
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator NoBlowBreaksSteelUnlessItMay([Values(false, true)] bool together)
        {
            TestScene.WithGround();
            foreach (string name in new[] { "Steel", "Brittle" })
            {
                var one = TestScene.Cube(name, new Vector3(name == "Steel" ? 0f : 20f, 0.5f, 0f), new Vector3(1f, 1f, 0.2f)).AddComponent<BreakableObject>();
                one.material = BreakableBuildingBaker.Preset("Steel");
                (one.pieces, one.cutAhead, one.holdTogether, one.damageAddsUp, one.blowsBreakSteel) = (12, true, together, true, name == "Brittle");
            }

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            BreakableObject steel = GameObject.Find("Steel").GetComponent<BreakableObject>(), brittle = GameObject.Find("Brittle").GetComponent<BreakableObject>();
            yield return new WaitUntil(() => steel.IsReady && brittle.IsReady);
            float much = steel.BreakEnergy * 20f;
            foreach (var one in new[] { steel, brittle })
            {
                Vector3 at = one.transform.position + new Vector3(0.1f, 0.1f, -0.1f);
                one.Strike(at, Vector3.forward, much);
                one.ApplyDamage(much, at, Vector3.forward);
                RuptureBlast.At(at + Vector3.back, much * 20f);
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere).AddComponent<Rigidbody>();
                (ball.position, ball.mass) = (at + (Vector3.back * 2f), 2000f);
                ball.linearVelocity = Vector3.forward * 20f;
            }

            yield return TestScene.Seconds(1f);
            Assert.That(brittle.IsBroken, "with the setting on it breaks");
            Assert.That(steel.IsBroken, Is.False, "without it nothing breaks it");
            Assert.That(steel.Dents.Count, Is.GreaterThan(0));
            var parts = steel.Slice(new Plane(Vector3.right, steel.transform.position), 0.5f);
            Assert.That(steel.IsBroken, "a blade can");
            Assert.That(parts.All(part => part.Dents.Count > 0 && part.GetComponent<MeshFilter>().sharedMesh.name.EndsWith("(bent)", System.StringComparison.Ordinal)), "and its parts are bent as it was");
            foreach (var part in parts) part.Break(part.transform.position, Vector3.zero, much);
            Assert.That(parts.All(part => part.IsBroken), "and a script can");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AnObjectOfSteelIsDentedAndSoAreItsPieces([Values(false, true)] bool together)
        {
            TestScene.WithGround();
            foreach (string material in new[] { "Steel", "Concrete" })
            {
                var one = TestScene.Cube(material, new Vector3(material == "Steel" ? 0f : 5f, 0.5f, 0f), new Vector3(1f, 1f, 0.2f)).AddComponent<BreakableObject>();
                one.material = BreakableBuildingBaker.Preset(material);
                one.pieces = 12; one.cutAhead = true; one.holdTogether = together;
            }

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var steel = GameObject.Find("Steel").GetComponent<BreakableObject>();
            var concrete = GameObject.Find("Concrete").GetComponent<BreakableObject>();
            yield return new WaitUntil(() => steel.IsReady && concrete.IsReady);
            yield return TestScene.Seconds(0.5f);
            var filter = steel.GetComponent<MeshFilter>();
            var straight = filter.sharedMesh;
            float mass = steel.Mass;
            foreach (var one in new[] { steel, concrete }) one.ApplyDamage(one.BreakEnergy * 0.01f, one.transform.position + new Vector3(0.1f, 0.1f, -0.1f), Vector3.forward);
            yield return TestScene.Frames(2);
            Assert.That(steel.IsBroken, Is.False);
            Assert.That(steel.Dents.Count, Is.EqualTo(1));
            Assert.That(concrete.Dents.Count, Is.Zero, "concrete cracks");
            Assert.That(filter.sharedMesh, Is.Not.EqualTo(straight));
            Assert.That(steel.Solid.Source, Is.EqualTo(straight), "it is cut as it was made");
            Assert.That(steel.Mass, Is.EqualTo(mass));
            steel.Break(steel.transform.position + new Vector3(0.1f, 0.1f, -0.1f), Vector3.forward * 2f, steel.BreakEnergy);
            yield return TestScene.Seconds(0.5f);
            Assert.That(steel.IsBroken);
            Assert.That(Object.FindObjectsByType<MeshFilter>().Count(f => f.sharedMesh && f.sharedMesh.name.EndsWith("(bent)", System.StringComparison.Ordinal) && f != filter), Is.InRange(1, 12), "the pieces near the blow are bent");
            steel.Restore();
            yield return TestScene.Frames(2);
            Assert.That(filter.sharedMesh, Is.EqualTo(straight), "put back, it is straight");
            Assert.That(steel.Dents.Count, Is.Zero);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ABlowTooSlowToBreakAColumnBendsIt()
        {
            TestScene.WithGround();
            Table("Table");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            var table = Find("Table");
            int post = IndexOf(table, "Post0");
            Throw(new Vector3(-1.5f, 1.2f, -2.2f), Vector3.forward * 3f, 1000f).gameObject.AddComponent<RuptureProjectile>();
            yield return TestScene.Seconds(0.5f);
            Assert.That(table.StandingShare, Is.EqualTo(1f).Within(1e-5f), "it stands as it did");
            Assert.That(table.bends.All.ContainsKey(post));
            Assert.That(table.bends.All[post].shape.Bows);
            Assert.That(table.bends.All.ContainsKey(IndexOf(table, "Post3")), Is.False, "the one furthest away is straight");
            Assert.That(table.bendLook.Whole(post), Is.Not.Null, "and drawn so");
            // (Below the ball, which lies against it.)
            Assert.That(Physics.Raycast(new Vector3(-1.5f, 0.5f, -4f), Vector3.forward, out var hit, 10f));
            Assert.That(hit.point.z, Is.EqualTo(-1.56f).Within(0.01f), "it is struck where it stood");
            Assert.That(table.Restore());
            yield return TestScene.Frames(2);
            Assert.That(table.bends.All, Is.Empty);
            Assert.That(table.bendLook.Whole(post), Is.Null);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AColumnBowsUnderMoreThanItsLoad()
        {
            TestScene.WithGround();
            var table = Table("Table");
            table.strain = true; table.uneven = 0f; table.safety = 1.9f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Seconds(0.5f);
            table = Find("Table");
            Assert.That(table.bends.All, Is.Empty, "whole, it carries what it was made for");
            table.Break(new Vector3(-1.5f, 1.5f, -1.5f), 0.3f, Vector3.zero);
            bool bowed = false;
            for (int i = 0; i < 100 && !bowed; i++)
            {
                yield return null;
                bowed = table.bends.All.Values.Any(b => b.shape.Bows && table.pieces.elementState[b.element] == -1);
            }

            Assert.That(bowed, "one that stands bows");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ItComesDownTheSameWithAndWithoutThem()
        {
            var ends = new List<string>();
            foreach (bool shown in new[] { true, false })
            {
                TestScene.WithGround();
                var table = Table("Table");
                table.strain = true; table.showDents = shown;
                yield return new EnterPlayMode();
                Time.captureDeltaTime = Time.fixedDeltaTime;
                yield return TestScene.Frames(3);
                table = Find("Table");
                table.Break(new Vector3(-1.5f, 1f, -1.5f), 0.4f, Vector3.forward * 3f);
                table.Break(new Vector3(1.5f, 1f, -1.5f), 0.4f, Vector3.forward * 3f);
                bool bent = false;
                for (int i = 0; i < 100; i++) { yield return null; bent |= table.bends.All.Count > 0; }
                Assert.That(bent, Is.EqualTo(shown));
                ends.Add(string.Join(" ", table.pieces.state));
                yield return new ExitPlayMode();
            }

            Assert.That(ends[0], Is.EqualTo(ends[1]));
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AMarkGoesWithWhatIsBent()
        {
            TestScene.WithGround();
            Table("Table");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            var table = Find("Table");
            int post = IndexOf(table, "Post0");
            var corners = new[] { new MarkCorner { at = new Vector3(-1.5f, 1.5f, -1.56f), normal = Vector3.back } };
            Assert.That(table.bendLook.Along(post, corners)[0].at, Is.EqualTo(corners[0].at), "straight, it stays where it is");
            table.bends.Struck(new Vector3(-1.5f, 1.5f, -1.56f), Vector3.forward, 20000f, 0.2f);
            yield return TestScene.Frames(2);
            Assert.That(table.bendLook.Along(post, corners)[0].at.z, Is.GreaterThan(corners[0].at.z + 0.02f));
            yield return new ExitPlayMode();
        }
    }
}
