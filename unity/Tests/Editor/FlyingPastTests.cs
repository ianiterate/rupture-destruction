using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// What flies past a thing leaves it alone. With speculative contacts, which keep a fast body from going through things,
    /// Unity tells of a collision with all that is within one step of the body, on every side.
    /// </summary>
    public class FlyingPastTests
    {
        const float Fast = 120f, Clear = 0.6f, Radius = 0.3f;

        [UnityTest]
        public IEnumerator WhatFliesPastBreaksNothing([Values] bool isProjectile)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var whole = TestScene.Breakable(Vector3.zero, 10, true);
            var held = TestScene.Breakable(Vector3.forward * 6f, 10, true);
            held.holdTogether = true;
            yield return new WaitUntil(() => whole.IsReady && held.IsReady);
            var ball = Throw(new Vector3(0.5f + Radius + Clear, 0f, -20f), Vector3.forward, isProjectile);
            yield return new WaitUntil(() => ball.position.z > 20f);
            Assert.That(whole.IsBroken || held.IsBroken, Is.False, "it went past them by 0.6 m");
            // (Unity itself pushes a body of the game's own aside.)
            if (isProjectile) Assert.That((ball.linearVelocity - (Vector3.forward * Fast)).magnitude, Is.LessThan(0.1f), "and flies on as it did");
            yield return new ExitPlayMode();
        }

        // A gun may fire at any time in a frame. Within a physics step its bullet is fired before the projectiles have their turn (here as a bomb
        // goes off) or during it (here as another one strikes something), and in both cases before Unity has started it.
        [UnityTest]
        public IEnumerator ABulletFiredFromWithinAStepFliesStraight([Values] bool beforeTheirTurn)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            for (int side = -1; side <= 1; side += 2) TestScene.Cube("Post", new Vector3(side * 0.6f, 0f, 3f), Vector3.one);
            TestScene.Cube("On its way", Vector3.forward * 11f, new Vector3(4f, 4f, 1f));
            var wall = TestScene.Breakable(Vector3.right * 20f, 10, true);
            yield return new WaitUntil(() => wall.IsReady);
            Rigidbody bullet = null;
            void Fire() => bullet = bullet ? bullet : Throw(Vector3.zero, Vector3.forward, true, 0.006f, 400f);
            if (beforeTheirTurn) RuptureEvents.Exploded += (_, _, _) => Fire();
            else RuptureEvents.Struck += (_, _) => Fire();
            Throw(new Vector3(20f, 0f, -5f), Vector3.forward, true);
            if (beforeTheirTurn)
            {
                var bomb = new GameObject("Bomb").AddComponent<RuptureBomb>();
                bomb.transform.position = Vector3.up * 500f;
                bomb.delay = 0.02f;
                bomb.Explode();
            }

            yield return new WaitUntil(() => bullet);
            yield return TestScene.Steps(3);
            Vector2 aside = bullet.linearVelocity, off = bullet.position;
            Assert.That(aside.magnitude + off.magnitude, Is.LessThan(0.1f), $"it is at {bullet.position} and goes {bullet.linearVelocity}");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatFliesPastFreesNoPieceOfWhatIsBroken()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var held = TestScene.Breakable(Vector3.zero, 30, true);
            held.holdTogether = true;
            yield return new WaitUntil(() => held.IsReady);
            held.Break(new Vector3(0f, 0.5f, 0f), Vector3.up, held.BreakEnergy * 0.1f);
            yield return TestScene.Steps(5);
            int free = held.Pieces.Count;
            Assert.That(free, Is.InRange(1, 20), "some of it still stands");
            var ball = Throw(new Vector3(0.5f + Radius + Clear, -0.2f, -20f), Vector3.forward, false);
            yield return new WaitUntil(() => ball.position.z > 20f);
            Assert.That(held.Pieces.Count, Is.EqualTo(free));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatFliesPastDentsNothing()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var car = TestScene.Cube("Car", Vector3.zero, Vector3.one).AddComponent<DentableObject>();
            var ball = Throw(new Vector3(0.5f + Radius + Clear, 0f, -20f), Vector3.forward, false);
            yield return new WaitUntil(() => ball.position.z > 20f);
            Assert.That(car.Dents, Is.Zero);
            yield return new ExitPlayMode();
        }

        // Unity tells of a collision once, when the two are near enough. If they meet only in the step after that one, it still counts.
        [UnityTest]
        public IEnumerator WhatComesNearFirstAndThenHitsBreaksIt([Values(0f, 0.6f, 1.2f, 1.8f)] float further)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var wall = TestScene.Breakable(Vector3.zero, 10, true);
            var car = TestScene.Cube("Car", Vector3.down * 5f, new Vector3(40f, 1f, 1f)).AddComponent<DentableObject>();
            yield return new WaitUntil(() => wall.IsReady);
            var way = new Vector3(1f, 0f, 1f).normalized;
            var ball = Throw(-way * (10f + further), way, false);
            Throw(-way * (10f + further) + Vector3.down * 5f, way, false);
            for (int i = 0; i < 25 && !wall.IsBroken; i++) yield return TestScene.Steps(1);
            Assert.That(wall.IsBroken, $"the ball is at {ball.position}");
            yield return TestScene.Steps(10);
            Assert.That(car.Dents, Is.GreaterThan(0));
            yield return new ExitPlayMode();
        }

        // Several physics steps in one frame: what is taken off in the first of them hears of the others too.
        [UnityTest]
        public IEnumerator WhatComesNearFirstDentsItOnce([Values(0f, 0.6f, 1.2f, 1.8f)] float further)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime * 10f;
            var car = TestScene.Cube("Car", Vector3.zero, Vector3.one).AddComponent<DentableObject>();
            var ball = Throw(Vector3.back * (10f + further), Vector3.forward, false);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(car.Dents, Is.EqualTo(1), $"the ball is at {ball.position}");
            yield return new ExitPlayMode();
        }

        static Rigidbody Throw(Vector3 from, Vector3 way, bool isProjectile, float radius = Radius, float speed = Fast)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = from;
            ball.transform.localScale = radius * 2f * Vector3.one;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 60f;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            if (isProjectile) ball.AddComponent<RuptureProjectile>();
            body.linearVelocity = speed * way;
            return body;
        }
    }
}
