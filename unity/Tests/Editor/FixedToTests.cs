using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A wall in layers: tiles on plaster on brick. Each breaks by itself, and falls when what it is fixed to is gone.</summary>
    public class FixedToTests
    {
        static BreakableObject Layer(string name, string material, float z, float thick, BreakableObject on)
        {
            var go = TestScene.Cube(name, new Vector3(0f, 1.5f, z), new Vector3(4f, 3f, thick));
            var one = go.AddComponent<BreakableObject>();
            one.material = BreakableBuildingBaker.Preset(material);
            one.pieces = 300; one.fixedTo = on; one.looseBricksFall = true;
            return one;
        }

        static void Wall()
        {
            TestScene.WithGround();
            var brick = Layer("Brick", "Brick", 0f, 0.2f, null);
            var plaster = Layer("Plaster", "Concrete", -0.11f, 0.02f, brick);
            Layer("Tiles", "Concrete", -0.125f, 0.01f, plaster);
        }

        static BreakableObject Find(string name) => GameObject.Find(name).GetComponent<BreakableObject>();

        static bool Falls(BreakableObject one, int i) => !one.Held.Stands(i);

        static float Area(BreakableObject one, float thick) => one.Held.objects == null ? 0f : Enumerable.Range(0, one.Held.objects.Length).Where(i => Falls(one, i)).Sum(i => one.Cutting.arrays[i].volume) / thick;

        [UnityTest]
        public IEnumerator EachLayerBreaksAloneAndFallsWithWhatIsBehindIt()
        {
            Wall();
            yield return new EnterPlayMode();
            BreakableObject brick = Find("Brick"), plaster = Find("Plaster"), tiles = Find("Tiles");
            while (!brick.IsReady || !plaster.IsReady || !tiles.IsReady) yield return null;
            var at = new Vector3(0f, 1.5f, -0.13f);
            // A light blow: tiles come off and show the plaster.
            Assert.That(tiles.Strike(at, Vector3.zero, tiles.BreakEnergy * 0.03f));
            Assert.That(plaster.IsBroken || brick.IsBroken, Is.False, "what is behind stays whole");
            Assert.That(Area(tiles, 0.01f), Is.InRange(0.05f, 1f), "and all the other tiles stay on");
            // The brick goes: plaster and tiles over the hole come down, and no others.
            brick.Strike(new Vector3(0f, 1.5f, 0.1f), Vector3.zero, brick.BreakEnergy * 0.15f);
            for (int i = 0; i < 4; i++) yield return null;
            float hole = Area(brick, 0.2f), bare = Area(plaster, 0.02f), off = Area(tiles, 0.01f);
            Debug.Log($"SHAPE layers: brick {hole:0.00} m2, plaster {bare:0.00} m2, tiles {off:0.00} m2 gone");
            Assert.That(hole, Is.GreaterThan(0.8f));
            Assert.That(bare, Is.InRange(hole * 0.6f, hole * 1.4f));
            Assert.That(off, Is.InRange(bare * 0.6f, bare * 1.6f));
            for (int i = 0; i < plaster.Held.objects.Length; i++)
                if (plaster.Held.Stands(i)) Assert.That(plaster.Backing.Stuck()[i], "no plaster is left hanging");
            // Put back, it is whole again, and does the same once more.
            foreach (var one in new[] { brick, plaster, tiles }) one.Restore();
            Assert.That(plaster.IsBroken || tiles.IsBroken, Is.False);
            brick.Strike(new Vector3(0f, 1.5f, 0.1f), Vector3.zero, brick.BreakEnergy * 0.15f);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(Area(plaster, 0.02f), Is.EqualTo(bare).Within(0.05f));
            yield return new ExitPlayMode();
        }

        [Test]
        public void TheEnergyForAHoleMakesThatHole([Values(0.01f, 0.1f, 0.25f)] float thick, [Values(0.3f, 1f, 2f)] float reach)
        {
            float energy = BlowCosts.EnergyFor(reach, thick, 40000f);
            Assert.That(BlowCosts.HoleIn(thick, energy, 40000f), Is.EqualTo(reach).Within(reach * 0.02f));
        }

        [UnityTest]
        public IEnumerator ABallMakesAHoleAboutAsLargeInEveryLayer()
        {
            Wall();
            var ball = TestScene.Cube("Ball", new Vector3(0f, 1.5f, -3f), Vector3.one * 0.6f);
            Object.DestroyImmediate(ball.GetComponent<BoxCollider>());
            ball.AddComponent<SphereCollider>();
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 600f; body.useGravity = false;
            ball.AddComponent<RuptureProjectile>();
            yield return new EnterPlayMode();
            BreakableObject brick = Find("Brick"), plaster = Find("Plaster"), tiles = Find("Tiles");
            while (!brick.IsReady || !plaster.IsReady || !tiles.IsReady) yield return null;
            GameObject.Find("Ball").GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 12f;
            yield return TestScene.Seconds(1.5f);
            float hole = Area(brick, 0.2f), bare = Area(plaster, 0.02f), off = Area(tiles, 0.01f);
            Debug.Log($"SHAPE a ball through layers: brick {hole:0.00} m2, plaster {bare:0.00} m2, tiles {off:0.00} m2 gone");
            Assert.That(hole, Is.GreaterThan(0.3f));
            Assert.That(bare, Is.InRange(hole * 0.7f, hole * 2.5f));
            Assert.That(off, Is.InRange(hole * 0.7f, hole * 2.5f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ASmallBallTakesASmallPatchOffAWallThatWasStruckBefore([Values] bool projectile)
        {
            Wall();
            yield return new EnterPlayMode();
            BreakableObject brick = Find("Brick"), plaster = Find("Plaster"), tiles = Find("Tiles");
            while (!brick.IsReady || !plaster.IsReady || !tiles.IsReady) yield return null;
            // (Each layer has its pieces standing.)
            foreach (var layer in new[] { brick, plaster, tiles }) layer.Strike(new Vector3(-1f, 2.5f, 0f), Vector3.zero, 300f);
            yield return TestScene.Seconds(0.5f);
            float before = Area(tiles, 0.01f), holesBefore = Area(brick, 0.2f);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = new Vector3(0.6f, 1f, -1f); ball.transform.localScale = Vector3.one * 0.19f;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 28f; body.useGravity = false; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (projectile) ball.AddComponent<RuptureProjectile>();
            body.linearVelocity = Vector3.forward * 19f;
            yield return TestScene.Seconds(1f);
            float off = Area(tiles, 0.01f) - before, hole = Area(brick, 0.2f) - holesBefore;
            Debug.Log($"SHAPE a small ball at a wall struck before: {off:0.00} m2 of tiles, {hole:0.00} m2 of brick");
            // (One that is no projectile bounces off the tiles and leaves the brick.)
            Assert.That(off, Is.InRange(0.01f, 1.2f));
            yield return new ExitPlayMode();
        }
    }
}
