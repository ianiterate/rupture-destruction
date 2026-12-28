using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Small rubble of a baked building leaves the scene after a while, where that is asked for.</summary>
    public class LeavingRubbleTests : BakingTests
    {
        const float Small = 60f;    // kg

        static void Stand()
        {
            TestScene.WithGround();
            Bake(SampleBuilding.Create(Vector3.zero));
        }

        // The building in play, brought down: every piece of it that is not tiny gets a body.
        static BakedBuilding BringDown(float life)
        {
            Time.captureDeltaTime = 0.04f;
            var building = BakedBuilding.All[0];
            building.debrisBelow = 15f; building.bodiesPerBreak = 400; building.crushedBelow = 0f;
            building.pieceLife = life; building.pieceLifeBelow = Small;
            building.Collapse(1f, 1f);
            return building;
        }

        static int SmallOnes(BakedBuilding building) => building.bodies.all.Count(b => b.active && b.rb.mass < Small);

        static int Rubble(BakedBuilding building) => building.bodies.all.Count(b => b.active && b.rb.mass >= Small);

        [UnityTest, Timeout(600000)]
        public IEnumerator SmallRubbleShrinksAwayAndTheRestStays()
        {
            Stand();
            yield return new EnterPlayMode();
            var building = BringDown(5f);
            int most = 0, chunks = 0, shrinking = 0;
            for (float until = Time.time + 25f; Time.time < until;)
            {
                yield return null;
                most = Mathf.Max(most, SmallOnes(building));
                chunks = Mathf.Max(chunks, RuptureDebris.Active);
                foreach (var body in building.bodies.all)
                {
                    if (!body.active || !body.IsLeaving) continue;
                    Assert.That(body.rb.mass, Is.LessThan(Small), "only small ones leave");
                    if (body.shrunk <= 0f) continue;
                    shrinking++;
                    Assert.That(body.Pose.scale.x, Is.EqualTo(body.Frame.lossyScale.x).Within(0.001f), "a recording has it so too");
                    Assert.That((body.Pose.position - (Vector3)body.Frame.GetColumn(3)).magnitude, Is.LessThan(0.001f));
                    float size = body.Frame.lossyScale.x;
                    Assert.That(size, Is.InRange(0f, 1f - body.shrunk + 0.001f), "it is drawn smaller");
                    Assert.That(body.Frame.MultiplyPoint3x4(body.shrinksTo), Is.EqualTo(body.transform.TransformPoint(body.shrinksTo)).Using(new UnityEngine.TestTools.Utils.Vector3EqualityComparer(0.01f)), "and stays in its place");
                }
            }

            Debug.Log($"SHAPE small rubble: at most {most} small parts and {chunks} chunks, {SmallOnes(building)} and {RuptureDebris.Active} in the end, {Rubble(building)} others, {building.bodies.all.Count(b => b.active && b.frozen && PartRests.RestsOn(b) < 0)} on nothing");
            Assert.That(most, Is.GreaterThan(20), "there were small ones");
            Assert.That(chunks, Is.GreaterThan(50), "and chunks");
            Assert.That(shrinking, Is.GreaterThan(50), "they shrank");
            Assert.That(SmallOnes(building), Is.Zero, "they are gone");
            Assert.That(RuptureDebris.Active, Is.Zero, "and so are the chunks");
            Assert.That(Rubble(building) + RubbleField.Triangles, Is.GreaterThan(20), "the big ones lie there");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AllRubbleStaysUnlessAskedOtherwise()
        {
            Stand();
            yield return new EnterPlayMode();
            Assert.That(BakedBuilding.All[0].pieceLife, Is.Zero, "off by default");
            var building = BringDown(0f);
            for (float until = Time.time + 12f; Time.time < until;)
            {
                yield return null;
                Assert.That(building.bodies.all.Any(b => b.active && b.IsLeaving), Is.False);
            }

            Assert.That(RuptureDebris.Active, Is.GreaterThan(50), "the chunks lie there");
            yield return new ExitPlayMode();
        }

        /// <summary>Counted from rest none goes before it has lain for that long, and sinking or going at once work as well.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ItCanCountFromRestAndGoAnotherWay([Values(PieceEnd.Sink, PieceEnd.Remove)] PieceEnd how)
        {
            Stand();
            yield return new EnterPlayMode();
            var building = BringDown(3f);
            building.lifeFromRest = true; building.pieceEnd = how;
            bool left = false;
            for (float until = Time.time + 25f; Time.time < until;)
            {
                yield return null;
                foreach (var body in building.bodies.all)
                {
                    if (!body.active || !body.IsLeaving) continue;
                    left = true;
                    Assert.That(body.frozen && body.shrunk <= 0f, "it is let down, and keeps its size");
                }
            }

            Assert.That(left, Is.EqualTo(how == PieceEnd.Sink), "one that sinks takes its time, one that is removed is gone at once");
            Assert.That(SmallOnes(building), Is.LessThan(5), "they are gone");
            Assert.That(RuptureDebris.Active, Is.Zero, "and so are the chunks");
            yield return new ExitPlayMode();
        }
    }
}
