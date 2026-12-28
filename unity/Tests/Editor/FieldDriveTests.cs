using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Where a field drives what it breaks: along with it, and a wall straight out of its own plane.</summary>
    public class FieldDriveTests : FieldBuildingTests
    {
        // A wave from in front of a wall and far to the side of it.
        static void Blast(float outward) =>
            Field(new Vector3(22f, 1.5f, -8f), 60f, f => (f.damage, f.waveSpeed, f.waveLength, f.outward) = (90f, 200f, 6f, outward));

        /// <summary>A wave breaks a wall into the room behind it, and what is let out only after the wave has passed goes there too. Without a push it drops where it stood.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AWaveDrivesAWallInAndNotOut([Values(0f, 400f)] float outward)
        {
            TestScene.WithGround();
            var root = new GameObject("Wall");
            for (int i = 0; i < 6; i++) Part(root, $"Brick {i}", new Vector3(i * 3.2f, 1.5f, 0f), new Vector3(3f, 3f, 0.25f), "Brick");
            for (int i = 0; i < 3; i++) Part(root, $"Glass {i}", new Vector3(i * 3.2f, 4f, 0f), new Vector3(3f, 2f, 0.03f), "Glass");
            var whole = root.AddComponent<BreakableBuilding>();
            whole.pieceMass = 25f;          // (so many pieces that they cannot all come loose while the wave is there)
            Bake(whole);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Wall");
            building.debrisBelow = 0f;
            yield return TestScene.Steps(10);
            Blast(outward);
            const float Past = 0.16f;       // s: the wave has gone by all of the wall
            var late = new List<float>();
            for (int i = 0; i < 40; i++)
            {
                int had = building.bodies.all.Count(b => b.active);
                yield return new WaitForFixedUpdate();
                if ((i + 1) * Time.fixedDeltaTime <= Past) continue;
                late.AddRange(building.bodies.all.Where(b => b.active).Skip(had).Select(b => b.rb.linearVelocity.z));
            }

            Assert.That(building.StandingPieces, Is.Zero, "all of it is broken");
            var lies = new List<(Vector3 at, Vector3 speed)>();
            RuptureDebris.Instance.Look(lies);
            var all = lies.Select(l => l.at.z).Concat(building.bodies.all.Where(b => b.active).Select(b => b.rb.worldCenterOfMass.z)).ToList();
            float into = all.Count(z => z > 0.6f) / (float)all.Count, outOf = all.Count(z => z < -0.6f) / (float)all.Count;
            Debug.Log($"SHAPE field drive {outward}: {all.Count} pieces, {into:0.00} in, {outOf:0.00} out, mean {all.Average():0.00} m, {late.Count} came loose late at {(late.Count > 0 ? late.Average() : 0f):0.00} m/s");
            if (outward > 0f)
            {
                Assert.That(into, Is.GreaterThan(0.6f), "it is driven in");
                Assert.That(outOf, Is.LessThan(0.05f), "and not out towards the blast");
                Assert.That(late.Count, Is.GreaterThan(0), "some of it had to wait");
                Assert.That(late.Average(), Is.GreaterThan(1f), "and went along even so");
            }
            else Assert.That(Mathf.Abs(all.Average()), Is.LessThan(0.4f), "it drops where it stood");
            yield return new ExitPlayMode();
        }

        /// <summary>One inside a room drives all its walls out.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AWaveInARoomDrivesItsWallsOut()
        {
            TestScene.WithGround();
            var root = new GameObject("Room");
            for (int i = -1; i <= 1; i += 2)
            {
                Part(root, $"Front {i}", new Vector3(0f, 1.5f, i * 3f), new Vector3(5.6f, 3f, 0.25f), "Brick");
                Part(root, $"Side {i}", new Vector3(i * 3f, 1.5f, 0f), new Vector3(0.25f, 3f, 5.6f), "Brick");
            }

            Bake(root.AddComponent<BreakableBuilding>());
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Find("Room");
            yield return TestScene.Steps(10);
            Field(new Vector3(0.5f, 1.2f, 0.5f), 30f, f => (f.damage, f.waveSpeed, f.waveLength, f.outward) = (90f, 200f, 6f, 400f));
            yield return TestScene.Steps(30);
            Assert.That(building.StandingPieces, Is.Zero, "all of it is broken");
            var lies = new List<(Vector3 at, Vector3 speed)>();
            RuptureDebris.Instance.Look(lies);
            var all = lies.Select(l => l.at).Concat(building.bodies.all.Where(b => b.active).Select(b => b.rb.worldCenterOfMass)).ToList();
            float outside = all.Count(at => Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) > 3.6f) / (float)all.Count, inside = all.Count(at => Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) < 2.4f) / (float)all.Count;
            Debug.Log($"SHAPE field drive room: {all.Count} pieces, {outside:0.00} out, {inside:0.00} in");
            Assert.That(outside, Is.GreaterThan(0.6f), "it is driven out");
            Assert.That(inside, Is.LessThan(0.05f), "and not in");
            yield return new ExitPlayMode();
        }

        /// <summary>A wall takes only the part of a push that is square on it, whichever way it is turned; a block takes all of it.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator APushWorksSquareOnAWall()
        {
            TestScene.WithGround();
            var root = new GameObject("Row");
            Part(root, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(3f, 3f, 0.25f), "Brick");
            Part(root, "Block", new Vector3(6f, 1f, 0f), new Vector3(2f, 2f, 2f), "Concrete");
            Bake(root.AddComponent<BreakableBuilding>());
            root.transform.rotation = Quaternion.Euler(0f, 30f, 0f);
            yield return new EnterPlayMode();
            var building = Find("Row");
            yield return TestScene.Steps(3);
            Vector3 push = new(3f, 1f, 5f), square = building.transform.forward;
            int wall = System.Array.FindIndex(building.structure.elements, e => e.name == "Wall"), block = System.Array.FindIndex(building.structure.elements, e => e.name == "Block");
            Assert.That(Vector3.Distance(building.fieldDrive.On(wall, push), square * Vector3.Dot(push, square)), Is.LessThan(1e-3f));
            Assert.That(building.fieldDrive.On(block, push), Is.EqualTo(push));
            yield return new ExitPlayMode();
        }

        /// <summary>The pieces of a single object that stands fast go along with the wave that broke it, however quickly that has passed.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatIsLeftOfAnObjectGoesAlong([Values(true, false)] bool cutAhead)
        {
            TestScene.WithGround();
            TestScene.Breakable(new Vector3(0f, 0.5f, 0f), 12, cutAhead);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var one = Object.FindAnyObjectByType<BreakableObject>();
            if (cutAhead) yield return new WaitUntil(() => one.IsReady);
            yield return TestScene.Steps(5);
            float each = one.BreakEnergy / one.Volume * 2f / 1000f;
            Field(new Vector3(0f, 0.5f, -6f), 30f, f => (f.damage, f.waveSpeed, f.waveLength, f.outward) = (each, 340f, 6f, 300f));
            for (int i = 0; i < 500 && !one.IsBroken; i++) yield return new WaitForFixedUpdate();
            Assert.That(one.IsBroken);
            float speed = one.Pieces.Average(p => p.linearVelocity.z);
            Debug.Log($"SHAPE field drive object: {speed:0.00} m/s");
            Assert.That(speed, Is.EqualTo(300f * 6f / 340f).Within(1.5f), "as fast as something loose there");
            yield return new ExitPlayMode();
        }
    }
}
