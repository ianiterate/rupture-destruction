using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>How a block of storeys goes on when it has come to rest and cannot stay as it lies, and what lies on what is left.</summary>
    public class BlockRestTests : BakingTests
    {
        const float Storey = 3f;

        // Three storeys of three by two bays of 4 m, on columns, with outer walls.
        static BakedBuilding Block(float drop)
        {
            var root = new GameObject("Block");
            for (int s = 0; s < 4; s++)
            {
                float foot = s == 0 ? 0f : drop + (s - 1) * Storey, high = (s == 0 ? drop : Storey) - 0.25f;
                for (int x = 0; x < 4; x++)
                    for (int z = 0; z < 3; z++) TestScene.Part(root, "Column", new Vector3(x * 4f - 6f, foot + high * 0.5f, z * 4f - 4f), new Vector3(0.4f, high, 0.4f));
                for (int x = 0; x < 3; x++)
                {
                    for (int z = 0; z < 2; z++) TestScene.Part(root, "Slab", new Vector3(x * 4f - 4f, foot + high + 0.125f, z * 4f - 2f), new Vector3(4f, 0.25f, 4f));
                    if (s > 0) foreach (float z in new[] { -4f, 4f }) TestScene.Part(root, "Wall", new Vector3(x * 4f - 4f, foot + high * 0.5f, z), new Vector3(3.6f, high, 0.25f));
                }
                if (s > 0) for (int z = 0; z < 2; z++) foreach (float x in new[] { -6f, 6f }) TestScene.Part(root, "Wall", new Vector3(x, foot + high * 0.5f, z * 4f - 2f), new Vector3(0.25f, high, 3.6f));
            }
            Bake(root);
            return root.GetComponent<BakedBuilding>();
        }

        // The shortest a part of more than two storeys is along the building's length, m.
        static float ShortestBlock(BakedBuilding of)
        {
            float shortest = float.PositiveInfinity;
            foreach (var body in Object.FindObjectsByType<BakedBody>().Where(b => b.active && b.building == of))
            {
                Bounds box = default;
                bool any = false;
                foreach (int m in body.elements) { var b = of.structure.elements[m].bounds; if (any) box.Encapsulate(b); else { box = b; any = true; } }
                if (any && box.size.y > Storey * 2.2f && box.size.z > 5f) shortest = Mathf.Min(shortest, box.size.x);
            }
            return shortest;
        }

        /// <summary>It lands across a ridge under its middle, and rests on that alone: it is crushed from below, storey by storey, and not split upright in two.</summary>
        [UnityTest]
        public IEnumerator ABlockOfStoreysThatCannotStayIsNotSplitUpright()
        {
            TestScene.WithGround();
            TestScene.Cube("Ridge", new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 1f, 12f));
            var block = Block(3f);
            block.strain = false;
            block.splitAbove = 1000f;       // (nothing cracks where it lands: only what comes after is looked at)
            block.crushAbove = 1000f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            block = Object.FindAnyObjectByType<BakedBuilding>();
            for (int i = 0; i < 10; i++) yield return null;
            block.RemoveBox(new Vector3(0f, 1.9f, 0f), Quaternion.identity, new Vector3(14f, 1f, 10f));
            float shortest = float.PositiveInfinity;
            for (int i = 0; i < 400; i++)
            {
                yield return null;
                if (i % 5 == 0) shortest = Mathf.Min(shortest, ShortestBlock(block));
            }
            var top = Object.FindObjectsByType<BakedBody>().Where(b => b.active).Select(b => b.Centre.y).DefaultIfEmpty(0f).Max();
            Debug.Log($"SHAPE block: the shortest part of more than two storeys was {shortest:0.0} m long of 12, {block.StandingPieces} pieces stand, the highest part lies at {top:0.0} m");
            Assert.That(shortest, Is.GreaterThan(9f), "no upright slice of it came off");
            yield return new ExitPlayMode();
        }

        /// <summary>What a storey that gives way sheds is told of where it broke, along its walls, and not in the empty middle of it.</summary>
        [UnityTest]
        public IEnumerator AStoreyThatGivesWayIsToldOfWhereItBreaks()
        {
            TestScene.WithGround();
            var block = Block(3f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            block = Object.FindAnyObjectByType<BakedBuilding>();
            for (int i = 0; i < 10; i++) yield return null;
            block.RemoveBox(new Vector3(-6f, 1.5f, 0f), Quaternion.identity, new Vector3(5f, 1f, 10f));
            int told = 0, off = 0;
            block.Broke += (count, at) =>
            {
                if (count < 2 || block.StandingShare < 0.3f) return;    // (what rides a part is not where it was baked any more)
                told++;
                if (block.pieces.centre.Min(c => (block.transform.TransformPoint(c) - at).magnitude) > 0.05f) off++;
            };
            for (int i = 0; i < 60; i++) yield return null;
            Debug.Log($"SHAPE told: {told} breaks, {off} of them where no piece was; {block.StandingShare:0.00} stands");
            Assert.That(told, Is.GreaterThan(3), "it gave way");
            Assert.That(off, Is.Zero, "each is told of at a piece that broke");
            yield return new ExitPlayMode();
        }

        /// <summary>What falls into a loose part of a few elements, a floor with the foot of its walls, lies on that floor, and not on a box round all of it.</summary>
        [UnityTest]
        public IEnumerator WhatFallsOnASmallPartLiesOnWhatIsSeen([Values(0, 24)] int apart)
        {
            TestScene.WithGround();
            var root = new GameObject("Tray");
            TestScene.Part(root, "Leg", new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 1f, 0.5f));
            TestScene.Part(root, "Floor", new Vector3(0f, 1.1f, 0f), new Vector3(6f, 0.2f, 6f));
            foreach (float side in new[] { -2.9f, 2.9f })
            {
                TestScene.Part(root, "Foot of a wall", new Vector3(side, 1.7f, 0f), new Vector3(0.2f, 1f, 6f));
                TestScene.Part(root, "Foot of a wall", new Vector3(0f, 1.7f, side), new Vector3(5.6f, 1f, 0.2f));
            }
            Bake(root);
            var tray = root.GetComponent<BakedBuilding>();
            tray.boxesApart = apart;
            tray.splitAbove = tray.breakSpeed = 1000f;      // (it lands in one part)
            tray.mergeSettledAfter = 0f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            tray = Object.FindAnyObjectByType<BakedBuilding>();
            for (int i = 0; i < 5; i++) yield return null;
            tray.RemoveBox(new Vector3(0f, 0.5f, 0f), Quaternion.identity, new Vector3(1f, 0.49f, 1f));
            for (int i = 0; i < 60; i++) yield return null;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<Rigidbody>();
            cube.transform.position = new Vector3(1f, 3f, 1f);
            for (int i = 0; i < 100; i++) yield return null;
            float floor = Object.FindObjectsByType<BakedBody>().Where(b => b.active).Max(b => b.transform.TransformPoint(new Vector3(1f, 1.2f, 1f)).y);
            Debug.Log($"SHAPE tray, apart {apart}: a cube lies {cube.position.y - 0.5f - floor:0.00} m over its floor");
            Assert.That(cube.position.y - 0.5f - floor, apart > 0 ? Is.LessThan(0.05f) : Is.GreaterThan(0.8f));
            yield return new ExitPlayMode();
        }
    }
}
