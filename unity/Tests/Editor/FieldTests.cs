using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A field: its shapes, how it fades, its waves, and what it does to loose things.</summary>
    public class FieldTests
    {
        const float Step = 0.02f;

        static RuptureField Field(FieldShape shape, Vector3 at, float radius = 10f)
        {
            var go = new GameObject("Field");
            go.SetActive(false);
            go.transform.position = at;
            var field = go.AddComponent<RuptureField>();
            (field.shape, field.radius, field.falloff) = (shape, radius, BlastFalloff.None);
            return field;
        }

        static Rigidbody Ball(Vector3 at, float mass = 1f)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = at;
            ball.transform.localScale = Vector3.one * 0.5f;
            var body = ball.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.mass = mass;
            return body;
        }

        static void AddPoints(RuptureField field, params Vector3[] points)
        {
            foreach (var point in points)
            {
                var one = new GameObject("Point").transform;
                one.SetParent(field.transform, false);
                one.position = point;
            }
        }

        static FieldZone ZoneOf(RuptureField field)
        {
            var zone = new FieldZone();
            zone.Take(field);
            return zone;
        }

        static void Same(Vector3 one, Vector3 other, string what) => Assert.That((one - other).magnitude, Is.LessThan(1e-4f), $"{what}: {one} and not {other}");

        /// <summary>However quick a wave is and wherever the steps fall, it acts on each place for the time it takes to pass.</summary>
        [Test]
        public void AWaveGivesEveryPlaceItsWholeTime([Values(3f, 40f, 340f)] float speed, [Values(0.5f, 5f)] float length, [Values(0f, 7.3f, 50f)] float way)
        {
            var timing = new FieldTiming(0f, speed, length);
            float acted = 0f;
            for (int i = 0; i * Step < (way + length) / speed + 1f; i++) acted += timing.Share(way, i * Step, Step) * Step;
            Assert.That(acted, Is.EqualTo(length / speed).Within(1e-3f * length / speed + 1e-5f));
            Assert.That(timing.Seconds(way), Is.EqualTo(length / speed).Within(1e-5f));
            Assert.That(timing.IsOver((way + length) / speed + Step, way));
            Assert.That(timing.IsOver(way / speed, way), Is.False);
        }

        /// <summary>Without a wave it acts everywhere at once, until its time is over or without end.</summary>
        [Test]
        public void WithoutAWaveItActsEverywhereAtOnce()
        {
            var brief = new FieldTiming(0.05f, 0f, 5f);
            Assert.That(brief.Share(9f, 0f, Step), Is.EqualTo(1f));
            Assert.That(brief.Share(9f, 0.04f, Step), Is.EqualTo(0.5f).Within(1e-4f), "its time ends in the middle of this step");
            Assert.That(brief.Share(9f, 0.06f, Step), Is.EqualTo(0f));
            Assert.That(brief.IsOver(0.06f, 100f));
            var endless = new FieldTiming(0f, 0f, 5f);
            Assert.That(endless.Share(9f, 1000f, Step), Is.EqualTo(1f));
            Assert.That(endless.IsOver(1000f, 100f), Is.False);
            Assert.That(new FieldTiming(0f, 10f, 0f).Share(5f, 100f, Step), Is.EqualTo(1f), "with no length a wave acts on all that is behind its front");
        }

        /// <summary>It is at full strength in its core, and fades from there to its edge as it is told.</summary>
        [Test]
        public void ItFadesFromItsCoreToItsEdge()
        {
            Assert.That(FieldFade.Closeness(0.3f, 0.5f), Is.EqualTo(1f));
            Assert.That(FieldFade.Closeness(0.75f, 0.5f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(FieldFade.Closeness(1f, 0f), Is.EqualTo(0f));
            Assert.That(FieldFade.Closeness(1f, 1f), Is.EqualTo(1f), "all core: full up to the edge");
            Assert.That(FieldFade.Weakened(8f, 0.5f, BlastFalloff.Even), Is.EqualTo(4f));
            Assert.That(FieldFade.Weakened(8f, 0.5f, BlastFalloff.Quick), Is.EqualTo(2f));
            Assert.That(FieldFade.Weakened(8f, 0.5f, BlastFalloff.None), Is.EqualTo(8f));
        }

        /// <summary>Its patches differ, by as much as it is told, and are as strong as an even field on average.</summary>
        [Test]
        public void ItsPatchesAreEvenOnAverage()
        {
            float sum = 0f, least = 9f, most = 0f;
            for (int i = 0; i < 4000; i++)
            {
                float one = FieldFade.Patch(new Vector3(i * 0.173f, 0f, i * 0.091f), 0f, 1f);
                Assert.That(one, Is.InRange(-0.4f, 2.4f), "noise goes a little past 0 and 1");
                (sum, least, most) = (sum + one, Mathf.Min(least, one), Mathf.Max(most, one));
                Assert.That(FieldFade.Patch(new Vector3(i * 0.173f, 0f, 0f), 0f, 0f), Is.EqualTo(1f));
            }

            Assert.That(sum / 4000f, Is.EqualTo(1f).Within(0.15f));
            Assert.That(most - least, Is.GreaterThan(1f));
        }

        /// <summary>Each shape knows what is in it, which way is out, and how far a wave has come there.</summary>
        [Test]
        public void EveryShapeKnowsItsPlaces()
        {
            TestScene.Empty();
            var at = new Vector3(3f, 1f, -2f);

            var zone = ZoneOf(Field(FieldShape.Ball, at));
            Assert.That(zone.Find(at + Vector3.right * 4f, out var place));
            Assert.That((place.off, place.way), Is.EqualTo((0.4f, 4f)));
            Same(place.outward, Vector3.right, "out of a ball");
            Same(place.round, Vector3.back, "round a ball");
            Assert.That(zone.Find(at + Vector3.up * 10.1f, out _), Is.False);

            var box = Field(FieldShape.Box, at);
            box.size = new Vector3(4f, 6f, 20f);
            box.transform.rotation = Quaternion.Euler(0f, 90f, 0f);     // (its Z is the world's X)
            zone = ZoneOf(box);
            Assert.That(zone.Find(at + Vector3.right * 9f, out place), "along its length");
            Assert.That(place.way, Is.EqualTo(19f).Within(1e-3f));
            Same(place.along, Vector3.right, "the way a box faces");
            Same(place.source, at + Vector3.left * 10f, "what comes from the back of the box");
            Assert.That(zone.Find(at + Vector3.forward * 3f, out _), Is.False, "across it");
            Assert.That(zone.Length, Is.EqualTo(20f));

            var column = Field(FieldShape.Column, at, 5f);
            column.height = 8f;
            zone = ZoneOf(column);
            Assert.That(zone.Find(at + new Vector3(0f, 7f, 4f), out place));
            Assert.That(place.way, Is.EqualTo(4f).Within(1e-4f));
            Same(place.outward, Vector3.forward, "out of a column");
            Assert.That(zone.Find(at + Vector3.up * 8.5f, out _), Is.False, "above it");
            Assert.That(zone.Find(at + Vector3.down * 0.5f, out _), Is.False, "below it");

            zone = ZoneOf(Field(FieldShape.Plane, at));
            Assert.That(zone.Find(at + new Vector3(500f, 40f, 6f), out place), "without end sideways");
            Assert.That(place.way, Is.EqualTo(6f).Within(1e-3f));
            Same(place.outward, Vector3.forward, "out of a plane");
            Assert.That(zone.Find(at + Vector3.back, out _), Is.False, "behind it");
        }

        /// <summary>A path goes from point to point: what is beside it is as far along as the nearest place on it.</summary>
        [Test]
        public void APathGoesAlongItsPoints()
        {
            TestScene.Empty();
            var field = Field(FieldShape.Path, Vector3.zero, 3f);
            Assert.That(ZoneOf(field).Exists, Is.False, "without a point it is nowhere");
            Assert.That(ZoneOf(field).Find(Vector3.zero, out _), Is.False);
            AddPoints(field, Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(10f, 0f, 10f));
            var zone = ZoneOf(field);
            Assert.That(zone.Length, Is.EqualTo(20f).Within(1e-4f));
            Assert.That(zone.Find(new Vector3(6f, 1f, 10f), out var place));
            Assert.That(place.way, Is.EqualTo(16f).Within(1e-3f));
            Same(place.along, Vector3.right, "along its second stretch");
            Same(place.outward, Vector3.up, "away from it");
            Assert.That(zone.Find(new Vector3(0f, 0f, -2f), out place), "before its first point");
            Assert.That(place.way, Is.EqualTo(0f));
            Same(place.along, Vector3.forward, "the way it sets off");
            Assert.That(zone.Find(new Vector3(6f, 0f, 4f), out _), Is.False, "between its stretches");
            var (centre, half, _) = zone.Round();
            Same(centre, new Vector3(5f, 0f, 5f), "the middle of the box round it");
            Same(half, new Vector3(8f, 3f, 8f), "half the size of the box round it");
            Assert.That(field.PathPoints.Count, Is.EqualTo(3), "as the Scene view draws it");
            Assert.That(field.TryAlongPath(14f, out var wave));
            Same(wave, new Vector3(4f, 0f, 10f), "where the preview shows its wave after 14 m");
            Assert.That(field.TryAlongPath(21f, out _), Is.False, "past its end");
        }

        /// <summary>A shockwave reaches what is near first, and gives near and far the same push when it does not fade.</summary>
        [UnityTest]
        public IEnumerator AWaveReachesWhatIsNearFirst()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var near = Ball(new Vector3(3f, 0f, 0f));
            var far = Ball(new Vector3(0f, 0f, 18f));
            var outside = Ball(new Vector3(0f, 0f, 24f));
            var field = Field(FieldShape.Ball, Vector3.zero, 20f);
            (field.waveSpeed, field.waveLength, field.outward, field.fromStart) = (40f, 4f, 50f, false);
            field.gameObject.SetActive(true);
            yield return TestScene.Steps(20);
            Assert.That(near.linearVelocity.magnitude, Is.LessThan(1e-4f), "it waits until it is fired");
            Assert.That(field.Acting, Is.False);

            field.Fire();
            yield return TestScene.Steps(15);     // 0.3 s: its front is at 12 m
            Assert.That(field.Acting);
            Assert.That(near.linearVelocity.x, Is.EqualTo(5f).Within(0.6f), "50 m/s2 for the 0.1 s that a wave of 4 m takes at 40 m/s");
            Assert.That(far.linearVelocity.magnitude, Is.LessThan(1e-4f), "it has not come here yet");
            yield return TestScene.Steps(30);
            Assert.That(far.linearVelocity.z, Is.EqualTo(5f).Within(0.6f), "and here it is as strong");
            Assert.That(outside.linearVelocity.magnitude, Is.LessThan(1e-4f), "out of its reach");
            Assert.That(field.Acting, Is.False, "its wave has gone through");
            yield return new ExitPlayMode();
        }

        /// <summary>It touches only what it is told to: a tag, a weight, and nothing that has cover.</summary>
        [UnityTest]
        public IEnumerator ItTouchesOnlyWhatItMay()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            const int wallLayer = 4;   // a built-in layer
            var plain = Ball(new Vector3(-3f, 0f, 0f));
            var tagged = Ball(new Vector3(0f, 0f, 3f));
            tagged.gameObject.tag = "Player";
            var heavy = Ball(new Vector3(0f, 0f, -3f), 500f);
            heavy.gameObject.tag = "Player";
            var covered = Ball(new Vector3(4f, 0f, 0f));
            covered.gameObject.tag = "Player";
            TestScene.Cube("Wall", new Vector3(2f, 0f, 0f), new Vector3(0.2f, 6f, 6f)).layer = wallLayer;
            var field = Field(FieldShape.Ball, Vector3.zero);
            (field.onlyTag, field.heaviest, field.shieldedBy) = ("Player", 100f, 1 << wallLayer);
            Physics.SyncTransforms();
            field.gameObject.SetActive(true);
            yield return TestScene.Steps(12);
            Assert.That(field.Moving, Is.EqualTo(1));
            Assert.That(tagged.linearVelocity.z, Is.GreaterThan(1f));
            Assert.That(plain.linearVelocity.magnitude, Is.LessThan(1e-4f), "another tag");
            Assert.That(heavy.linearVelocity.magnitude, Is.LessThan(1e-4f), "too heavy");
            Assert.That(covered.linearVelocity.magnitude, Is.LessThan(1e-4f), "behind the wall");
            field.Stop();
            float was = tagged.linearVelocity.z;
            yield return TestScene.Steps(12);
            Assert.That(tagged.linearVelocity.z, Is.EqualTo(was).Within(1e-3f), "stopped");
            Assert.That(field.Moving, Is.EqualTo(0));
            yield return new ExitPlayMode();
        }

        /// <summary>It waits for its delay, acts for its time, pushes along its path and swings and lifts what is in it.</summary>
        [UnityTest]
        public IEnumerator EveryPushGoesItsOwnWay()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var first = Ball(new Vector3(0f, 0.5f, 5f));
            var second = Ball(new Vector3(6f, 0.5f, 10f));
            var path = Field(FieldShape.Path, Vector3.zero, 2f);
            AddPoints(path, Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(10f, 0f, 10f));
            (path.outward, path.forward, path.delay, path.lasts) = (0f, 10f, 0.2f, 0.1f);
            var swung = Ball(new Vector3(103f, 2f, 0f));
            var column = Field(FieldShape.Column, new Vector3(100f, 0f, 0f), 6f);
            (column.outward, column.spin, column.lift) = (0f, 10f, 5f);
            path.gameObject.SetActive(true);
            column.gameObject.SetActive(true);
            yield return TestScene.Steps(6);
            Assert.That(path.Waiting);
            Assert.That(first.linearVelocity.magnitude, Is.LessThan(1e-4f), "it waits");
            yield return TestScene.Steps(20);
            Assert.That(path.Acting, Is.False, "its time is over");
            Same(first.linearVelocity, Vector3.forward, "10 m/s2 for 0.1 s along the first stretch");
            Same(second.linearVelocity, Vector3.right, "and along the second");
            Assert.That(swung.linearVelocity.z, Is.LessThan(-1f), "swung round from the right");
            Assert.That(swung.linearVelocity.y, Is.GreaterThan(1f), "and lifted");
            yield return new ExitPlayMode();
        }

        /// <summary>When the level is put back, a field that acts from the start does so again, one that was fired waits, and one fired in the same frame acts.</summary>
        [UnityTest]
        public IEnumerator ALevelPutBackHasItsFieldsBack()
        {
            TestScene.Empty();
            new GameObject("World").AddComponent<RuptureWorld>();
            TestScene.Cube("Something solid", Vector3.down * 5f, Vector3.one);
            yield return new EnterPlayMode();
            static RuptureField Timed(bool fromStart)
            {
                var field = Field(FieldShape.Ball, Vector3.zero);
                (field.lasts, field.fromStart) = (0.2f, fromStart);
                field.gameObject.SetActive(true);
                return field;
            }

            var own = Timed(true);
            var fired = Timed(false);
            var again = Timed(false);
            fired.Fire();
            again.Fire();
            yield return TestScene.Steps(4);
            Assert.That(own.Acting && fired.Acting && again.Acting);
            yield return TestScene.Steps(20);
            Assert.That(own.Acting || fired.Acting || again.Acting, Is.False, "their time is over");
            fired.Fire();
            yield return TestScene.Steps(3);
            RuptureWorld.Renew();
            again.Fire();
            yield return TestScene.Steps(4);
            Assert.That(own.Acting, "from the start again");
            Assert.That(fired.Acting, Is.False, "that was in the last round");
            Assert.That(again.Acting, "fired for this one");
            yield return new ExitPlayMode();
        }
    }
}
