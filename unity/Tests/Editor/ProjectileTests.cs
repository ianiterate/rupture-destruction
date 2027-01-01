using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A projectile strikes as wide as what is solid of it, whatever else hangs on it.</summary>
    public class ProjectileTests
    {
        // In no order, and all within one step of the ball, m.
        static readonly float[] Leaves = { 2.3f, 2.0f, 2.45f, 2.15f, 2.6f };

        // Of a disc with the frontal area of a box of 1 m.
        static readonly float ofOneMetre = Mathf.Sqrt(1f / Mathf.PI);

        [UnityTest]
        public IEnumerator OnlyWhatIsSolidCountsInItsReach()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // (Far from the scene's origin, where Unity puts the bounds of a collider that is switched off.)
            var ball = TestScene.Cube("Ball", new Vector3(50f, 2f, 0f), Vector3.one);
            ball.AddComponent<Rigidbody>().isKinematic = true;
            var picksUp = ball.AddComponent<SphereCollider>();
            picksUp.radius = 10f; picksUp.isTrigger = true;
            var off = TestScene.Cube("Off", Vector3.zero, Vector3.one * 4f, ball.transform).GetComponent<Collider>();
            off.enabled = false;
            var arm = TestScene.Cube("Arm", Vector3.right * 1.5f, new Vector3(2f, 1f, 1f), ball.transform);
            var projectile = ball.AddComponent<RuptureProjectile>();
            Physics.SyncTransforms();
            Assert.That(projectile.Reach(Vector3.forward), Is.EqualTo(ofOneMetre * Mathf.Sqrt(3f)).Within(0.01f), "as wide as itself and its arm, neither what it picks up with nor what is switched off");
            Object.DestroyImmediate(arm);
            Assert.That(projectile.Reach(Vector3.forward), Is.EqualTo(ofOneMetre).Within(0.01f), "at once without the arm it lost");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AVehicleThatLosesAPartDrivesOn()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var truck = TestScene.Cube("Truck", Vector3.up * 5f, new Vector3(2f, 2f, 4f));
            var body = truck.AddComponent<Rigidbody>();
            body.useGravity = false;
            var part = TestScene.Cube("Part", Vector3.up, Vector3.one * 0.5f, truck.transform);
            truck.AddComponent<RuptureProjectile>().vehicle = true;
            body.linearVelocity = Vector3.forward * 5f;
            yield return TestScene.Steps(3);
            Object.Destroy(part);
            // (An error in one of these steps fails the test.)
            yield return TestScene.Steps(10);
            Assert.That(truck.transform.position.z, Is.GreaterThan(1f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatABlowHandsOverIsStruckAsWhatItIsPartOfNow()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // Two halves of one thing, met in the same step. The first blow makes both of them part of another, as rubble that breaks again does.
            var whole = new GameObject("Whole").AddComponent<Counts>();
            var next = new GameObject("Next").AddComponent<Counts>();
            var halves = new[] { -0.3f, 0.3f }.Select(x => TestScene.Cube("Half", new Vector3(x, 0f, 2f), new Vector3(0.5f, 1f, 0.1f), whole.transform)).ToArray();
            whole.told = () => { foreach (var half in halves) half.transform.SetParent(next.transform, true); };
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere).AddComponent<Rigidbody>();
            ball.mass = 1000f;
            ball.useGravity = false;
            ball.linearVelocity = Vector3.forward * 60f;
            ball.gameObject.AddComponent<RuptureProjectile>();
            yield return TestScene.Steps(3);
            Assert.That(whole.blows, Is.EqualTo(1), "it has nothing left to strike after the first blow");
            Assert.That(next.blows, Is.Positive, "and what has it now is struck");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABulletStrikesTheFirstThingOnItsWay()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // A wall it cannot break, and a metre behind it one that breaks at a touch: both within one step of the bullet.
            var strong = Wall(4f, 1e6f);
            var weak = Wall(5f, 1e-3f);
            yield return TestScene.Steps(2);
            var bullet = Shoot(Vector3.forward);
            while (bullet.MoveNext()) yield return bullet.Current;
            Assert.That(strong.blows, Is.EqualTo(1), "the first is struck, once");
            Assert.That(weak.blows, Is.Zero, "and what stands behind it is not");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AHeavyBallStrikesTheNearestFirst()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // Leaves of a wall, all within one step of the ball and made in no order.
            var leaves = Leaves.Select(z => Wall(z, 0f)).ToArray();
            var struck = new List<float>();
            foreach (var leaf in leaves)
            {
                leaf.transform.localScale = new Vector3(2f, 2f, 0.1f);
                leaf.told = () => { struck.Add(leaf.transform.position.z); leaf.told = null; };
            }

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere).AddComponent<Rigidbody>();
            ball.mass = 1000f;
            ball.useGravity = false;
            ball.linearVelocity = Vector3.forward * 60f;
            ball.gameObject.AddComponent<RuptureProjectile>();
            yield return TestScene.Steps(3);
            Assert.That(struck, Has.Count.EqualTo(leaves.Length));
            Assert.That(struck, Is.Ordered);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABulletFliesPastWhatItDoesNotHit()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // Blocks to both sides and above, 2 cm from its way.
            TestScene.Cube("Left", new Vector3(-0.53f, 0f, 5f), Vector3.one);
            TestScene.Cube("Right", new Vector3(0.53f, 0f, 7f), Vector3.one);
            TestScene.Cube("Above", new Vector3(0f, 0.53f, 9f), Vector3.one);
            yield return TestScene.Steps(2);
            var bullet = Shoot(Vector3.forward);
            while (bullet.MoveNext()) yield return bullet.Current;
            Assert.That(shot.position.z, Is.GreaterThan(30f), "none of them stopped it");
            Assert.That(new Vector2(shot.position.x, shot.position.y).magnitude, Is.LessThan(0.01f), "nor turned it off its way");
            Assert.That(shot.linearVelocity.magnitude, Is.EqualTo(400f).Within(0.1f), "nor slowed it");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABulletHandsItsMomentumOver()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var block = TestScene.Cube("Block", new Vector3(0f, 0f, 10f), Vector3.one).AddComponent<Rigidbody>();
            block.useGravity = false;
            block.mass = 1.98f;
            yield return TestScene.Steps(2);
            var bullet = Shoot(Vector3.forward);
            while (bullet.MoveNext()) yield return bullet.Current;
            // 0.02 kg at 400 m/s: 8 kg m/s, shared by 2 kg.
            Assert.That(block.linearVelocity.z, Is.EqualTo(4f).Within(0.1f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABulletFiredInAPhysicsStepMissesNothing()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var close = Wall(4f, 1e6f);
            var far = Wall(12f, 1e6f);
            yield return TestScene.Steps(2);
            var gun = new GameObject("Gun").AddComponent<FiresInAStep>();
            gun.fire = () => shot = MakeBullet(Vector3.forward);
            yield return TestScene.Steps(6);
            Assert.That(close.blows, Is.EqualTo(1), "it is struck in the very step the bullet is fired in");
            Assert.That(far.blows, Is.Zero);
            Assert.That(shot.position.z, Is.LessThan(4f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABulletThatGrazesTheGroundGoesOn()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            TestScene.Cube("Ground", new Vector3(0f, -1.5f, 50f), new Vector3(10f, 1f, 200f));
            yield return TestScene.Steps(2);
            shot = MakeBullet(new Vector3(0f, -0.1f, 1f).normalized);
            yield return TestScene.Steps(8);
            Assert.That(shot.position.z, Is.GreaterThan(25f), "it does not stay where it touched");
            Assert.That(shot.position.y, Is.GreaterThan(-1.01f), "and does not go through");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABulletThatGlancesOffStrikesWhatIsNext()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // It glances off a slanted block to the side, where a wall stands within the same step's flight.
            TestScene.Cube("Slanted", new Vector3(0f, 0f, 6f), new Vector3(4f, 2f, 1f)).transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            var next = Wall(0f, 1e6f);
            Physics.SyncTransforms();
            Assert.That(Physics.Raycast(Vector3.forward, Vector3.forward, out var hit, 10f));
            Vector3 off = Vector3.ProjectOnPlane(Vector3.forward, hit.normal).normalized;
            next.transform.SetPositionAndRotation(hit.point + off * 1.6f, Quaternion.LookRotation(off));
            yield return TestScene.Steps(2);
            shot = MakeBullet(Vector3.forward);
            yield return TestScene.Steps(5);
            Assert.That(next.blows, Is.EqualTo(1));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABulletMayBeFiredAgain()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var wall = Wall(4f, 1e6f);
            yield return TestScene.Steps(2);
            shot = MakeBullet(Vector3.forward);
            yield return TestScene.Steps(4);
            Assert.That(shot.position.z, Is.LessThan(4f));
            // Taken from a pool, and fired the other way from somewhere else.
            shot.position = new Vector3(0f, 0f, -20f);
            shot.linearVelocity = Vector3.back * 400f;
            yield return TestScene.Steps(3);
            Assert.That(shot.position.z, Is.LessThan(-40f), "it starts from where it was put");
            Assert.That(wall.blows, Is.EqualTo(1));
            yield return new ExitPlayMode();
        }

        // A gun of a game's own that fires in its FixedUpdate, once.
        sealed class FiresInAStep : MonoBehaviour
        {
            internal System.Action fire;

            void FixedUpdate()
            {
                fire?.Invoke();
                fire = null;
            }
        }

        Rigidbody shot;

        // Fires a bullet from the origin and lets it fly for five steps.
        IEnumerator Shoot(Vector3 way)
        {
            shot = MakeBullet(way);
            return TestScene.Steps(5);
        }

        static Rigidbody MakeBullet(Vector3 way)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.localScale = Vector3.one * 0.012f;
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.useGravity = false;
            body.linearVelocity = way * 400f;
            go.AddComponent<RuptureProjectile>();
            return body;
        }

        static Counts Wall(float z, float breaksAbove)
        {
            var wall = TestScene.Cube("Wall", new Vector3(0f, 0f, z), new Vector3(2f, 2f, 0.2f)).AddComponent<Counts>();
            wall.breaksAbove = breaksAbove;
            return wall;
        }

        // A thing that breaks above some energy, and counts how often it is struck.
        sealed class Counts : MonoBehaviour, IRuptureTarget
        {
            internal float breaksAbove;
            internal int blows;
            internal System.Action told;

            public bool StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius)
            {
                blows++;
                told?.Invoke();
                return 0.5f * striker.mass * closingSpeed * closingSpeed > breaksAbove;
            }
        }
    }
}
