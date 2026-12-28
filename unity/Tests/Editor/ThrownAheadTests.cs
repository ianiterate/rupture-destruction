using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a striker breaks out of a wall goes on with it; what a wall sheds by itself drops where it stood.</summary>
    public class ThrownAheadTests : BakingTests
    {
        const float Speed = 19f, Thick = 0.3f, High = 4f;

        // A brick wall across the z axis, on a foot of its own; all that comes off it is visual debris.
        static void Wall(float foot)
        {
            TestScene.WithGround(100f, 100f);
            var root = new GameObject("Wall");
            if (foot > 0f) TestScene.Part(root, "Foot", Vector3.up * (foot / 2f), new Vector3(8f, foot, Thick));
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 2; y++) TestScene.Part(root, $"Wall {x} {y}", new Vector3(-3f + 2f * x, foot + (y + 0.5f) * High / 2f, 0f), new Vector3(2f, High / 2f, Thick));
            Bake(root, "Brick").debrisBelow = 1e6f;
        }

        static Rigidbody Runner(float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Runner";
            go.transform.position = new Vector3(0.3f, height, -3f);
            var body = go.AddComponent<Rigidbody>();
            body.mass = 2500f;
            body.useGravity = false;
            go.AddComponent<RuptureProjectile>();
            body.linearVelocity = Vector3.forward * Speed;
            return body;
        }

        static List<(Vector3 at, Vector3 speed)> Debris()
        {
            var all = new List<(Vector3 at, Vector3 speed)>();
            foreach (var d in Object.FindObjectsByType<RuptureDebris>()) d.Look(all);
            return all;
        }

        static float Level(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>A body at 19 m/s goes through a wall: with Strike Carry 0.8 the middle of the debris is 4 m beyond it half a second later, and only what the body is asked to pay comes out of its speed.</summary>
        /// <param name="cost">Strike Carry Cost.</param>
        /// <param name="lift">Strike Lift, m/s.</param>
        /// <param name="spread">Strike Spread, degrees.</param>
        [UnityTest]
        public IEnumerator DebrisGoesOnWithTheStriker([Values(1f, 0f)] float cost, [Values(0f, 3f)] float lift, [Values(0f, 45f)] float spread)
        {
            Wall(0f);
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            Assert.That((building.strikeCarryCost, building.strikeLift, building.strikeSpread), Is.EqualTo((1f, 0f, 0f)), "as it comes");
            building.strikeCarry = 0.8f; building.strikeEnergyCost = 0f;
            building.strikeCarryCost = cost; building.strikeLift = lift; building.strikeSpread = spread;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 10; i++) yield return null;
            var runner = Runner(1.5f);
            for (int i = 0; i < 100 && Debris().Count == 0; i++) yield return null;
            var first = Debris();
            Assert.That(first, Is.Not.Empty, "it broke through");
            float rises = first.Average(p => p.speed.y), wide = first.Average(p => Mathf.Abs(p.speed.x));
            for (int i = 0; i < 25; i++) yield return null;
            var all = Debris();
            float middle = all.Average(p => p.at.z);
            float speed = runner.linearVelocity.z;
            for (int i = 0; i < 75; i++) yield return null;
            float lies = Debris().Average(p => p.at.z);
            Debug.Log($"SHAPE thrown, cost {cost}, lift {lift}, spread {spread}: {all.Count} pieces, middle {middle:0.0} m beyond, first rising {rises:0.0} m/s, sideways {wide:0.0} m/s, after 2 s {lies:0.0} m, fastest {first.Max(p => p.speed.magnitude):0.0}, runner {speed:0.0} m/s");
            Assert.That(middle, Is.GreaterThan(4f), "it went on with the runner");
            if (cost > 0f) Assert.That(speed, Is.LessThan(Speed - 1f), "he pays for it");
            else Assert.That(speed, Is.EqualTo(Speed).Within(0.1f), "he does not pay for it");
            if (lift > 0f) Assert.That(rises, Is.GreaterThan(lift - 1f), "they rise");
            if (spread > 0f) Assert.That(wide, Is.GreaterThan(3f), "they fan out");
            Assert.That(first.Max(p => p.speed.magnitude), Is.LessThan(Speed + 4f), "at the runner's own speed, and what scatters a handful");
            yield return new ExitPlayMode();
        }

        /// <summary>A wall that loses its foot comes down and crumbles by itself: its debris drops within 5 m/s level, whatever a striker's debris may do.</summary>
        [UnityTest]
        public IEnumerator WhatCrumblesByItselfDrops()
        {
            Wall(1f);
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            building.strikeCarry = 0.8f; building.strikeCarryCost = 0f; building.strikeLift = 3f; building.strikeSpread = 25f;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 10; i++) yield return null;
            for (int x = -4; x <= 4; x++) building.Remove(building.transform.TransformPoint(new Vector3(x, 0.4f, 0f)), 0.55f);
            float fastest = 0f, furthest = 0f;
            int most = 0;
            for (int i = 0; i < 200; i++)
            {
                yield return null;
                foreach (var (at, speed) in Debris()) { fastest = Mathf.Max(fastest, Level(speed)); furthest = Mathf.Max(furthest, Mathf.Abs(at.z)); }
                most = Mathf.Max(most, Debris().Count);
            }
            Debug.Log($"SHAPE crumbles: {most} pieces, fastest {fastest:0.0} m/s level, furthest {furthest:0.0} m");
            Assert.That(most, Is.GreaterThan(20), "it crumbled");
            Assert.That(fastest, Is.LessThan(5f));
            yield return new ExitPlayMode();
        }
    }
}
