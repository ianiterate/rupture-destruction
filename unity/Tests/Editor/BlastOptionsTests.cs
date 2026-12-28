using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A blast's options, the bomb, and the components that act on a scene: wind, vortex, activator, recorder, dust and sound.</summary>
    public class BlastOptionsTests
    {
        static Rigidbody Ball(Vector3 at)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = at;
            ball.transform.localScale = Vector3.one * 0.5f;
            var body = ball.AddComponent<Rigidbody>();
            body.useGravity = false;
            return body;
        }

        [UnityTest]
        public IEnumerator AWallShieldsWhatIsBehindItAndFiltersChooseWhatIsHit()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            const int wallLayer = 4;   // a built-in layer
            var open = TestScene.Breakable(new Vector3(-2f, 0f, 0f));
            var behind = TestScene.Breakable(new Vector3(2f, 0f, 0f));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(1f, 0f, 0f);
            wall.transform.localScale = new Vector3(0.2f, 6f, 6f);
            wall.layer = wallLayer;
            var looseOpen = Ball(new Vector3(0f, 0f, -2f));
            var looseBehind = Ball(new Vector3(2f, 2f, 0f));
            Physics.SyncTransforms();
            var options = new BlastOptions { radius = 6f, falloff = BlastFalloff.None, shieldedBy = 1 << wallLayer };
            RuptureBlast.At(Vector3.zero, 1e7f, options);
            yield return TestScene.Seconds(0.5f);
            Assert.That(open.IsBroken, "nothing stands between the blast and this one");
            Assert.That(behind.IsBroken, Is.False, "the wall shields this one");
            Assert.That(looseOpen.linearVelocity.magnitude, Is.GreaterThan(1f));
            Assert.That(looseBehind.linearVelocity.magnitude, Is.LessThan(0.01f), "and the loose body behind it");
            // The same blast with no shielding reaches it.
            RuptureBlast.At(Vector3.zero, 1e7f, new BlastOptions { radius = 6f, falloff = BlastFalloff.None });
            yield return TestScene.Seconds(0.5f);
            Assert.That(behind.IsBroken);

            // Layers and tag.
            var tagged = TestScene.Breakable(new Vector3(40f, 0f, 2f));
            tagged.gameObject.tag = "Player";
            var plain = TestScene.Breakable(new Vector3(40f, 0f, -2f));
            Physics.SyncTransforms();
            RuptureBlast.At(new Vector3(40f, 0f, 0f), 1e7f, new BlastOptions { radius = 6f, affects = 1 << wallLayer });
            yield return TestScene.Seconds(0.3f);
            Assert.That(tagged.IsBroken || plain.IsBroken, Is.False, "neither is on the layer the blast affects");
            RuptureBlast.At(new Vector3(40f, 0f, 0f), 1e7f, new BlastOptions { radius = 6f, tag = "Player" });
            yield return TestScene.Seconds(0.5f);
            Assert.That(tagged.IsBroken);
            Assert.That(plain.IsBroken, Is.False, "only the tagged one");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator FalloffDecidesHowFarABlastStillBreaks()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // Three cubes, each with its nearest face half way out of a 10 m blast.
            static BreakableObject At(float x) => TestScene.Breakable(new Vector3(x, 0f, 5.5f));
            var quick = At(0f); var even = At(100f); var none = At(200f);
            Physics.SyncTransforms();
            float enough = quick.BreakEnergy;
            // Half way out: a quarter of the energy arrives with Quick, half with Even, all of it with None.
            RuptureBlast.At(new Vector3(0f, 0f, 0f), enough * 3f, new BlastOptions { radius = 10f, falloff = BlastFalloff.Quick });
            RuptureBlast.At(new Vector3(100f, 0f, 0f), enough * 3f, new BlastOptions { radius = 10f, falloff = BlastFalloff.Even });
            RuptureBlast.At(new Vector3(200f, 0f, 0f), enough * 1.2f, new BlastOptions { radius = 10f, falloff = BlastFalloff.None });
            yield return TestScene.Seconds(0.5f);
            Assert.That(quick.IsBroken, Is.False);
            Assert.That(even.IsBroken);
            Assert.That(none.IsBroken);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABombGoesOffAfterItsDelay()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(new Vector3(1.5f, 0f, 0f));
            var bomb = new GameObject("Bomb").AddComponent<RuptureBomb>();
            bomb.energy = 5e6f; bomb.delay = 0.3f; bomb.removeAfter = true;
            float freed = -1f;
            bomb.Exploded += (_, mass) => freed = mass;
            bomb.Explode();
            yield return null;
            Assert.That(freed, Is.EqualTo(-1f), "not yet");
            yield return TestScene.Seconds(0.8f);
            Assert.That(freed, Is.GreaterThan(0f));
            Assert.That(cube.IsBroken);
            Assert.That(bomb == null, "removed once it has gone off");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WindAndVortexReachMoreBodiesThanTheirListFirstHolds()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Physics.gravity = Vector3.zero;
            // 600 small loose bodies in a block: more than the 256 the list starts with.
            for (int i = 0; i < 600; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.position = new Vector3(i % 10, i / 10 % 10, i / 100) * 0.6f;
                go.transform.localScale = Vector3.one * 0.2f;
                go.AddComponent<Rigidbody>();
            }
            var wind = new GameObject("Wind").AddComponent<RuptureWind>();
            wind.transform.position = new Vector3(3f, 3f, 2f);
            wind.size = new Vector3(20f, 20f, 20f);
            yield return TestScene.Seconds(0.3f);
            Assert.That(wind.Pushing, Is.EqualTo(600));
            wind.enabled = false;
            var vortex = new GameObject("Vortex").AddComponent<RuptureVortex>();
            vortex.transform.position = new Vector3(3f, -2f, 2f);
            vortex.radius = 12f; vortex.height = 20f; vortex.eye = 0f;
            yield return TestScene.Seconds(0.3f);
            Assert.That(vortex.Holding, Is.GreaterThan(500));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WindAndVortexMoveLooseBodiesOnly()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var inside = Ball(Vector3.zero);
            var outside = Ball(new Vector3(0f, 0f, 30f));
            var fixedOne = Ball(new Vector3(2f, 0f, 0f));
            fixedOne.isKinematic = true;
            var wind = new GameObject("Wind").AddComponent<RuptureWind>();
            wind.size = new Vector3(10f, 10f, 10f); wind.strength = 10f; wind.gusts = 0f;
            yield return TestScene.Seconds(0.5f);
            Assert.That(inside.linearVelocity.z, Is.GreaterThan(3f), "blown along the wind");
            Assert.That(outside.linearVelocity.magnitude, Is.LessThan(0.01f));
            Assert.That(fixedOne.position.x, Is.EqualTo(2f).Within(1e-3f));
            Assert.That(wind.Pushing, Is.GreaterThanOrEqualTo(1));
            wind.enabled = false;

            var swung = Ball(new Vector3(103f, 2f, 0f));
            var twister = new GameObject("Vortex").AddComponent<RuptureVortex>();
            twister.transform.position = new Vector3(100f, 0f, 0f);
            twister.radius = 6f; twister.height = 10f; twister.swirl = 8f; twister.pull = 0f; twister.lift = 0f;
            yield return TestScene.Seconds(0.5f);
            // Round the upright axis: from +X it is swung towards -Z or +Z, not along X.
            Assert.That(Mathf.Abs(swung.linearVelocity.z), Is.GreaterThan(1f));
            Assert.That(twister.Holding, Is.EqualTo(1));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AnActivatorBreaksWhatItReaches()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.zero);
            var activator = new GameObject("Activator").AddComponent<RuptureActivator>();
            activator.transform.position = new Vector3(4f, 0f, 0f);
            activator.radius = 1f; activator.energy = 1e7f; activator.every = 0.05f;
            yield return TestScene.Seconds(0.4f);
            Assert.That(cube.IsBroken, Is.False, "out of reach");
            activator.transform.position = new Vector3(1.2f, 0f, 0f);
            yield return TestScene.Seconds(0.6f);
            Assert.That(cube.IsBroken, "moved into reach");
            Assert.That(activator.Freed, Is.GreaterThan(0f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ARecordingPlaysBackwardsAndPutsItBackWhole()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.position = new Vector3(0f, -2f, 0f);
            var cube = TestScene.Breakable(Vector3.zero, 8);
            var recorder = new GameObject("Recorder").AddComponent<RuptureRecorder>();
            recorder.Record();
            yield return TestScene.Seconds(0.2f);
            cube.Break(Vector3.zero, Vector3.down * 3f);
            int pieces = cube.Pieces.Count;
            var piece = cube.Pieces[0];
            yield return TestScene.Seconds(1.5f);
            recorder.Stop();
            Assert.That(recorder.Duration, Is.GreaterThan(1.2f));
            Assert.That(recorder.Bodies, Is.EqualTo(pieces));
            Vector3 landed = piece.position;
            Assert.That(landed.y, Is.LessThan(-0.8f), "it fell");
            bool? backwards = null;
            recorder.Finished += (_, back) => backwards = back;
            recorder.Rewind(3f);
            Assert.That(recorder.IsPlaying);
            Assert.That(piece.isKinematic, "played back, not simulated");
            yield return TestScene.Seconds(0.4f);
            Assert.That(piece.position.y, Is.GreaterThan(landed.y + 0.1f), "it rises back");
            float until = Time.realtimeSinceStartup + 3f;
            while (backwards == null && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(backwards, Is.True);
            yield return null;
            Assert.That(cube.IsBroken, Is.False, "at the start it is whole again");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator DustAndSoundFollowEveryBreak()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var dust = new GameObject("Dust").AddComponent<RuptureDust>();
            var sound = new GameObject("Sound").AddComponent<RuptureSound>();
            sound.breaking = new[] { AudioClip.Create("crack", 4410, 1, 44100, false) };
            sound.blasting = new[] { AudioClip.Create("boom", 4410, 1, 44100, false) };
            var cube = TestScene.Breakable(Vector3.zero);
            cube.Break(Vector3.zero, Vector3.zero);
            Assert.That(dust.Emitted, Is.GreaterThan(0));
            Assert.That(dust.ChipsThrown, Is.GreaterThan(0), "and chips");
            Assert.That(dust.particles, "it made a dust of its own");
            Assert.That(sound.Played, Is.EqualTo(1));
            RuptureBlast.At(new Vector3(50f, 0f, 0f), 1e6f);
            Assert.That(dust.Emitted, Is.GreaterThan(dust.mostPerBreak));
            Assert.That(sound.Played, Is.EqualTo(2));
            yield return null;
            Assert.That(dust.particles.particleCount, Is.GreaterThan(0));
            yield return new ExitPlayMode();
        }
    }
}
