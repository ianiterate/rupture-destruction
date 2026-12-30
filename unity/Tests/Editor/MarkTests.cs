using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Bullet marks: each material has its own, they lie on the surface, and they stay on their piece whatever becomes of it.</summary>
    public class MarkTests : BakingTests
    {
        const int Standing = -1;
        static readonly string[] Materials = { "Concrete", "Brick", "Glass", "Timber", "Steel" };
        static readonly MarkLook[] Looks = { MarkLook.Chipped, MarkLook.Crumbled, MarkLook.Starred, MarkLook.Splintered, MarkLook.Pierced };

        [TearDown]
        public void PutPipelineBack() => TestScene.UseBuiltIn();

        // A wall of concrete on a footing, 4 m wide and 3 m high, its front at z = -0.1.
        static BakedBuilding Wall(string name, Vector3 at, string material = "Concrete")
        {
            var root = new GameObject(name);
            root.transform.position = at;
            TestScene.Part(root, "Footing", new Vector3(0f, 0.25f, 0f), new Vector3(4f, 0.5f, 0.6f)).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset("Concrete");
            TestScene.Part(root, "Wall", new Vector3(0f, 2f, 0f), new Vector3(4f, 3f, 0.2f)).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset(material);
            return Bake(root);
        }

        static bool Shoot(Vector3 from, Vector3 way, float calibre = 0.03f) => Physics.Raycast(from, way, out var hit, 100f) && RuptureMarks.Leave(hit, calibre);

        [Test]
        public void AMarkIsCutOffWhereItsSurfaceEnds()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshFilter>();
            var press = new MarkPress();
            // Half of it over the edge of the side that faces up.
            press.Begin(MarkStamp.At(new Vector3(0.5f, 0.5f, 0f), Vector3.up, Vector3.right, 0.2f), new Rect(0f, 0f, 0.25f, 0.25f));
            press.Onto(cube.sharedMesh.vertices, cube.sharedMesh.triangles, Matrix4x4.identity);
            var corners = press.Take();
            Object.DestroyImmediate(cube.gameObject);
            float area = 0f;
            for (int i = 0; i < corners.Length; i += 3) area += Vector3.Cross(corners[i + 1].at - corners[i].at, corners[i + 2].at - corners[i].at).magnitude * 0.5f;
            Assert.That(area, Is.EqualTo(0.1f * 0.2f).Within(1e-4f), "half of it is there, and none on the side it does not face");
            Assert.That(corners.Max(c => c.at.x), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(corners.Min(c => c.uv.x), Is.EqualTo(0f).Within(1e-4f), "its left edge is that of its picture");
            Assert.That(corners.Max(c => c.uv.x), Is.EqualTo(0.125f).Within(1e-4f), "and it ends in the middle of it");
        }

        [Test]
        public void EachMaterialHasAMarkOfItsOwn()
        {
            var order = new MarkOrder(Vector3.zero, Vector3.up, 0.01f, MarkLook.Usual);
            Assert.That(Materials.Select(m => order.On(BreakableBuildingBaker.Preset(m))), Is.EqualTo(Looks));
            var own = Object.Instantiate(BreakableBuildingBaker.Preset("Steel"));
            own.mark = MarkLook.None;
            Assert.That(order.On(own), Is.EqualTo(MarkLook.None), "a material's own choice counts");
            Assert.That(new MarkOrder(Vector3.zero, Vector3.up, 0.01f, MarkLook.Chipped).On(own), Is.EqualTo(MarkLook.Chipped), "and what is asked for counts more");
            Object.DestroyImmediate(own);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator OnABuildingItStaysOnItsPiece()
        {
            TestScene.WithGround();
            Wall("House", Vector3.zero);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            var wall = GameObject.Find("House").GetComponent<BakedBuilding>();
            var marked = new Vector3(0.6f, 2.4f, -0.1f);
            Assert.That(Shoot(marked + Vector3.back * 5f, Vector3.forward), "a wall takes a mark");
            Assert.That(RuptureMarks.Count, Is.EqualTo(1));
            Assert.That(wall.marks.Rides, Is.All.EqualTo(Standing));
            Assert.That(wall.StandingShare, Is.EqualTo(1f), "it frees nothing");
            Physics.Raycast(marked + Vector3.back * 5f, Vector3.forward, out var met);
            Assert.That(RuptureMaterial.Of(met), Is.Not.Null, "what was hit there is known");
            Physics.Raycast(new Vector3(20f, 5f, 0f), Vector3.down, out var ground);
            Assert.That(RuptureMaterial.Of(ground), Is.Null, "the ground is not Rupture's");
            yield return TestScene.Frames(2);
            // The row below goes, and what bears the mark comes down.
            for (float x = -1.8f; x < 2f; x += 0.4f) wall.Break(new Vector3(x, 1f, 0f), 0.45f, Vector3.zero);
            yield return TestScene.Frames(20);
            Assert.That(wall.marks.Shares, Is.GreaterThan(0));
            Assert.That(wall.marks.Rides, Has.Some.GreaterThanOrEqualTo(0), "it goes with the part that fell");
            Assert.That(RuptureMarks.Count, Is.EqualTo(1));
            Assert.That(wall.Restore());
            Assert.That(RuptureMarks.Count, Is.Zero, "and is gone when the wall stands whole again");
            Assert.That(wall.marks.Shares, Is.Zero);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ItGoesIntoTheRubbleWithItsPiece()
        {
            TestScene.WithGround();
            Wall("House", Vector3.zero).mergeSettledAfter = 0.5f;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            var wall = GameObject.Find("House").GetComponent<BakedBuilding>();
            for (float x = -1.5f; x < 2f; x += 0.5f) Assert.That(Shoot(new Vector3(x, 2.4f, -5f), Vector3.forward));
            for (float x = -1.8f; x < 2f; x += 0.4f)
                for (float y = 0.9f; y < 3.5f; y += 0.5f) wall.Break(new Vector3(x, y, 0f), 0.4f, Vector3.zero);
            yield return TestScene.Seconds(8f);
            yield return TestScene.Merged(wall);
            Assert.That(RuptureMarks.Count, Is.LessThan(7), "what is merged is no mark by itself any more");
            var solid = MarkDrawing.MaterialOf(0);
            Assert.That(Object.FindObjectsByType<MeshRenderer>().Count(r => r.sharedMaterials.Contains(solid)), Is.GreaterThan(0), "the rubble is drawn with it");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator OnAnObjectItGoesOverToThePieces([Values(false, true)] bool together)
        {
            TestScene.WithGround();
            var cube = TestScene.Breakable(Vector3.up * 2f, 12, true);
            cube.holdTogether = together;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return new WaitUntil(() => Object.FindAnyObjectByType<BreakableObject>().IsReady);
            var one = Object.FindAnyObjectByType<BreakableObject>();
            Assert.That(Shoot(new Vector3(0.1f, 2.1f, -5f), Vector3.forward, 0.06f));
            Assert.That(RuptureMarks.Count, Is.EqualTo(1));
            one.Break(one.transform.position, Vector3.zero, 1e6f);
            Assert.That(RuptureMarks.Count, Is.GreaterThan(0), "its pieces have it now");
            yield return TestScene.Frames(3);
            int bearers = RuptureMarks.Count;
            Assert.That(bearers, Is.InRange(1, 8));
            one.Restore();
            yield return TestScene.Frames(2);
            Assert.That(RuptureMarks.Count, Is.Zero, "and with the pieces it goes");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator OfABodyWithPartsUnderItThePartThatIsHitTakesIt()
        {
            TestScene.WithGround();
            var car = new GameObject("Car") { transform = { position = Vector3.up * 2f } };
            car.AddComponent<BoxCollider>().size = new Vector3(4f, 1f, 1f);
            foreach (var (name, x) in new[] { ("Body", -0.5f), ("Wheel", 1.5f) })
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(car.transform, false);
                part.transform.localPosition = new Vector3(x, 0f, 0f);
                part.transform.localScale = new Vector3(name == "Body" ? 3f : 0.9f, 1f, 1f);
            }

            yield return new EnterPlayMode();
            yield return TestScene.Frames(3);
            var middle = GameObject.Find("Car").transform.position;
            foreach (var (name, x) in new[] { ("Wheel", 1.5f), ("Body", -1f) })
            {
                RuptureMarks.Clear();
                Assert.That(Shoot(middle + new Vector3(x, 0f, -5f), Vector3.forward), name);
                GameObject.Find(name).SetActive(false);
                yield return TestScene.Frames(3);
                Assert.That(RuptureMarks.Count, Is.EqualTo(1), "out of sight it keeps its mark");
                Object.DestroyImmediate(GameObject.Find("Car").transform.Find(name).gameObject);
                yield return TestScene.Frames(3);
                Assert.That(RuptureMarks.Count, Is.Zero, $"it was on the {name}");
            }

            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheOldestGoesWhenThereAreTooMany()
        {
            TestScene.WithGround();
            Wall("House", Vector3.zero);
            TestScene.Breakable(new Vector3(6f, 1f, 0f));
            new GameObject("Marks").AddComponent<RuptureMarks>().most = 5;
            yield return new EnterPlayMode();
            yield return TestScene.Frames(3);
            var wall = GameObject.Find("House").GetComponent<BakedBuilding>();
            Assert.That(Shoot(new Vector3(0f, 1f, -5f), Vector3.forward));
            for (int i = 0; i < 5; i++) Assert.That(Shoot(new Vector3(5.7f + i * 0.15f, 1f, -5f), Vector3.forward, 0.01f));
            Assert.That(RuptureMarks.Count, Is.EqualTo(5));
            Assert.That(wall.marks.Shares, Is.Zero, "the first of them");
            RuptureMarks.Clear();
            Assert.That(RuptureMarks.Count, Is.Zero);
            Assert.That(Shoot(new Vector3(0f, 1f, -5f), Vector3.forward));
            Assert.That(RuptureMarks.Leave(GameObject.Find("Ground").GetComponent<Collider>(), Vector3.zero, Vector3.up), "anything solid takes one that is asked for");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ABulletLeavesOneByItselfAndABallDoesNot()
        {
            TestScene.WithGround();
            Wall("House", Vector3.zero, "Steel");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            Fire(0.05f, 0.05f, 60f, -1f);
            yield return TestScene.Seconds(0.5f);
            Assert.That(RuptureMarks.Count, Is.EqualTo(1), "a bullet");
            Fire(0.05f, 0.05f, 5f, 0f);
            yield return TestScene.Seconds(1f);
            Assert.That(RuptureMarks.Count, Is.EqualTo(1), "a slow one leaves none");
            Fire(0.4f, 5f, 30f, 1f);
            yield return TestScene.Seconds(0.5f);
            Assert.That(RuptureMarks.Count, Is.EqualTo(1), "a ball leaves none");
            yield return new ExitPlayMode();
        }

        /// <summary>A round that glances off goes on touching things: only what stopped it bears its hole.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ARoundLeavesOneMarkHoweverItBounces([Values(0f, 45f, 75f)] float slant)
        {
            TestScene.WithGround();
            Wall("House", Vector3.zero, "Steel");
            // (Beside it, where it slides off to.)
            for (int i = 0; i < 4; i++) TestScene.Cube("Beside" + i, new Vector3(3f + i, 1.5f, -0.6f - (i * 0.3f)), new Vector3(0.9f, 3f, 1f)).AddComponent<BreakableObject>().material = BreakableBuildingBaker.Preset("Steel");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(3);
            var round = Fire(0.035f, 0.6f, 420f, -Mathf.Tan(slant * Mathf.Deg2Rad) * 2f);
            round.linearVelocity = Quaternion.Euler(0f, slant, 0f) * Vector3.forward * 420f;
            yield return TestScene.Seconds(1.5f);
            Assert.That(RuptureMarks.Count, Is.EqualTo(1), "one shot, one hole");
            // Taken from a pool and fired again.
            round.position = Vector3.up * 50f;
            yield return TestScene.Steps(2);
            round.position = new Vector3(0.5f, 2f, -2f);
            round.linearVelocity = Vector3.forward * 420f;
            yield return TestScene.Seconds(0.5f);
            Assert.That(RuptureMarks.Count, Is.EqualTo(2), "a second shot, a second hole");
            yield return new ExitPlayMode();
        }

        static Rigidbody Fire(float wide, float mass, float speed, float x)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = new Vector3(x, 2f, -2f);
            ball.transform.localScale = Vector3.one * wide;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearVelocity = Vector3.forward * speed;
            ball.AddComponent<RuptureProjectile>();
            return body;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ItIsSeen([Values(false, true)] bool universal, [Values("Concrete", "Glass")] string material)
        {
            if (universal && !TestScene.UseUniversal()) Assert.Ignore("This project has no Universal RP.");
            TestScene.WithGround();
            Wall("House", Vector3.zero, material);
            yield return new EnterPlayMode();
            yield return TestScene.Frames(5);
            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 2f, -1.1f), Quaternion.identity);
            var before = TestScene.Picture(camera, 128, 128);
            Assert.That(Shoot(new Vector3(0f, 2f, -1f), Vector3.forward, 0.05f));
            yield return TestScene.Frames(3);
            var after = TestScene.Picture(camera, 128, 128);
            int changed = before.Where((c, i) => Mathf.Abs(c.r - after[i].r) + Mathf.Abs(c.g - after[i].g) + Mathf.Abs(c.b - after[i].b) > 12).Count();
            Assert.That(changed, Is.InRange(100, 128 * 128 / 2), "the mark, and nothing else");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ManyOnOneSpotDoNotGlow([Values(false, true)] bool universal)
        {
            if (universal && !TestScene.UseUniversal()) Assert.Ignore("This project has no Universal RP.");
            TestScene.WithGround();
            Wall("House", Vector3.zero, "Concrete");
            yield return new EnterPlayMode();
            yield return TestScene.Frames(5);
            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 2f, -1.1f), Quaternion.identity);
            var grey = new Material(Shader.Find("Unlit/Color")) { color = new Color(0.25f, 0.25f, 0.25f) };
            foreach (var shown in Object.FindObjectsByType<MeshRenderer>()) shown.sharedMaterials = shown.sharedMaterials.Select(_ => grey).ToArray();
            var wall = TestScene.Picture(camera, 128, 128);
            for (int i = 0; i < 12; i++) Assert.That(Shoot(new Vector3(0.01f * (i % 4), 2f + (0.01f * (i / 4)), -1f), Vector3.forward, 0.05f));
            yield return TestScene.Frames(3);
            var shot = TestScene.Picture(camera, 128, 128);
            float before = wall.Max(c => c.r + c.g + c.b), after = shot.Max(c => c.r + c.g + c.b);
            Assert.That(after, Is.LessThan(before * 1.8f), "as bright as broken concrete, and no brighter");
            yield return new ExitPlayMode();
        }
    }
}
