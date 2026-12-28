using System.Collections;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a striker pays for what it breaks.</summary>
    public class StrikeCostTests : BakingTests
    {
        const float Speed = 19f;

        /// <summary>A ball pays for each piece by its own material: a timber post before a brick wall does not make all the brick cost what timber does, which stopped the ball dead.</summary>
        [UnityTest]
        public IEnumerator BrickBehindTimberCostsWhatBrickCosts([Values(false, true)] bool post)
        {
            TestScene.WithGround(100f, 100f);
            var root = new GameObject("Wall");
            // (The first part of the building: the one whose price all of it was given.)
            if (post) TestScene.Part(root, "Post", new Vector3(0f, 1.5f, -0.2f), new Vector3(0.1f, 3f, 0.1f)).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset("Timber");
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 2; y++) TestScene.Part(root, $"Wall {x} {y}", new Vector3(-3f + 2f * x, y * 2f + 1f, 0f), new Vector3(2f, 2f, 0.3f));
            Bake(root, "Brick");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 10; i++) yield return null;
            var ball = Ball();
            for (int i = 0; i < 25; i++) yield return null;
            Debug.Log($"SHAPE strike cost, post {post}: {ball.linearVelocity.z:0.0} of {Speed} m/s left, at {ball.position.z:0.0} m");
            Assert.That(Object.FindAnyObjectByType<BakedBuilding>().StandingShare, Is.LessThan(0.95f), "it broke through");
            Assert.That(ball.linearVelocity.z, Is.GreaterThan(Speed * 0.6f), "and went on");
            yield return new ExitPlayMode();
        }

        /// <summary>A ball that touches many parts in one step breaks each piece loose once, and pays for it once.</summary>
        [UnityTest]
        public IEnumerator ManyPartsTouchedAtOnceArePaidForOnce()
        {
            TestScene.WithGround(100f, 100f);
            var root = new GameObject("Wall");
            // Slats of 0.25 m: five of them are in the ball's way at once.
            for (int y = 0; y < 12; y++) TestScene.Part(root, $"Slat {y}", new Vector3(0f, y * 0.25f + 0.125f, 0f), new Vector3(3f, 0.25f, 0.3f));
            Bake(root, "Brick");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 10; i++) yield return null;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            int told = 0;
            building.Broke += (count, _) => told += count;
            var ball = Ball();
            for (int i = 0; i < 25; i++) yield return null;
            Debug.Log($"SHAPE strike at once: {told} pieces told of, {building.PieceCount} in all, {ball.linearVelocity.z:0.0} of {Speed} m/s left");
            Assert.That(told, Is.GreaterThan(5), "it broke through");
            Assert.That(told, Is.LessThanOrEqualTo(building.PieceCount), "no piece came loose twice");
            Assert.That(ball.linearVelocity.z, Is.GreaterThan(Speed * 0.6f), "and went on");
            yield return new ExitPlayMode();
        }

        static Rigidbody Ball()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = new Vector3(0.1f, 1.5f, -3f);
            var ball = go.AddComponent<Rigidbody>();
            ball.mass = 2500f;
            ball.useGravity = false;
            go.AddComponent<RuptureProjectile>();
            ball.linearVelocity = Vector3.forward * Speed;
            return ball;
        }
    }
}
