using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A panel that comes loose on its own breaks when it lands hard or is struck, into parts and not into crumbs; what is one piece stays one.</summary>
    public class LandingTests : BakingTests
    {
        static readonly int[] OnePiece = { 1 };
        static readonly Vector3 Lying = new(4f, 0.25f, 3f), Upright = new(4f, 3f, 0.25f);

        // A panel on one post of one piece: take the post away and the panel comes loose alone, that high up.
        static void Panel(string name, float x, float height, Vector3 size, BreakableElement.CutMode cut = BreakableElement.CutMode.Cut, int pieces = 24, string material = "Concrete")
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(x, 0f, 0f);
            BreakableElement Box(string part, Vector3 centre, Vector3 box) => TestScene.Part(root, part, centre, box).AddComponent<BreakableElement>();
            Box("Post", new Vector3(0f, height / 2f, 0f), new Vector3(0.5f, height, 0.5f)).cut = BreakableElement.CutMode.KeepWhole;
            var panel = Box("Panel", new Vector3(0f, height + size.y / 2f, 0f), size);
            panel.cut = cut;
            panel.pieces = pieces;
            panel.material = BreakableBuildingBaker.Preset(material);
            Bake(root);
        }

        static BakedBuilding Named(string name) => GameObject.Find(name).GetComponent<BakedBuilding>();

        // How many pieces each loose body of a building holds, the most first.
        static List<int> Bodies(string name)
        {
            var building = Named(name);
            return Object.FindObjectsByType<BakedBody>().Where(b => b.active && b.building == building)
                .Select(b => b.pieces.Count + b.elements.Sum(m => building.structure.shapes[building.structure.elements[m].shape].pieces.Length))
                .OrderByDescending(n => n).ToList();
        }

        static int PiecesOf(string name) => Named(name).PieceCount - 1;   // (without its post)

        static IEnumerator Drop(params string[] names)
        {
            for (int i = 0; i < 30; i++) yield return null;
            foreach (string name in names)
            {
                var building = Named(name);
                var post = building.structure.elements[0].bounds;
                building.Remove(building.transform.TransformPoint(post.center), 0.05f);
            }
            for (int i = 0; i < 3; i++) yield return null;
            foreach (string name in names) Assert.That(Bodies(name), Is.EqualTo(new[] { PiecesOf(name) }), $"{name} comes loose alone and in one body");
        }

        [UnityTest]
        public IEnumerator ALonePanelBreaksWhereItLandsHardAndOnlyThere()
        {
            TestScene.WithGround();
            Panel("Lying", 0f, 5f, Lying);
            Panel("Upright", 10f, 5f, Upright);
            Panel("Laid down", 20f, 0.4f, Lying);
            Panel("Kept whole", 30f, 5f, Lying, BreakableElement.CutMode.KeepWhole);
            Panel("One piece", 40f, 5f, Lying, BreakableElement.CutMode.Cut, 1);
            Panel("Pane", 50f, 5f, new Vector3(2f, 1.5f, 0.05f), BreakableElement.CutMode.Cut, 12, "Glass");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return Drop("Lying", "Upright", "Laid down", "Kept whole", "One piece", "Pane");
            Assert.That(PiecesOf("Lying"), Is.GreaterThanOrEqualTo(20));
            Assert.That(PiecesOf("Kept whole"), Is.EqualTo(1));
            Assert.That(PiecesOf("One piece"), Is.EqualTo(1));

            // The first moments after it has landed: a few big parts, not crumbs.
            var first = new Dictionary<string, List<int>>();
            for (int i = 0; i < 200; i++)
            {
                yield return null;
                foreach (string name in new[] { "Lying", "Upright" })
                    if (!first.ContainsKey(name) && Bodies(name) is var now && (now.Count != 1 || now[0] != PiecesOf(name))) first[name] = now;
            }
            foreach (string name in new[] { "Lying", "Upright", "Laid down", "Kept whole", "One piece", "Pane" })
                Debug.Log($"SHAPE {name}: {PiecesOf(name)} pieces, at first {(first.TryGetValue(name, out var f) ? string.Join(" ", f) : "-")}, in the end {string.Join(" ", Bodies(name))}");
            foreach (string name in new[] { "Lying", "Upright" })
            {
                Assert.That(first.ContainsKey(name), $"{name}: it broke where it landed");
                Assert.That(first[name][0], Is.GreaterThanOrEqualTo(PiecesOf(name) / 5), $"{name}: into big parts");
                Assert.That(first[name].Count(n => n > 1), Is.GreaterThan(1), $"{name}: more than one of them");
            }
            Assert.That(Bodies("Laid down"), Is.EqualTo(new[] { PiecesOf("Laid down") }), "laid down softly it stays whole");
            Assert.That(Bodies("Kept whole"), Is.EqualTo(OnePiece), "what is kept whole stays whole");
            Assert.That(Bodies("One piece"), Is.EqualTo(OnePiece), "one piece breaks no further");
            Assert.That(Bodies("Pane"), Is.Empty, "a pane goes to shards");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AProjectileBreaksALoneLoosePanel()
        {
            TestScene.WithGround();
            Panel("Struck", 0f, 0.4f, Upright);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return Drop("Struck");
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.localScale = Vector3.one * 0.6f;
            ball.transform.position = Named("Struck").transform.position + new Vector3(0f, 1.6f, -3f);
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 800f;
            body.linearVelocity = Vector3.forward * 20f;
            ball.AddComponent<RuptureProjectile>();
            for (int i = 0; i < 40; i++) yield return null;
            var left = Bodies("Struck");
            Debug.Log($"SHAPE Struck: {PiecesOf("Struck")} pieces, after the ball {string.Join(" ", left)}");
            Assert.That(left, Is.Not.EqualTo(new[] { PiecesOf("Struck") }), "the ball breaks it");
            Assert.That(left[0], Is.GreaterThan(1), "and does not turn all of it to crumbs");
            yield return new ExitPlayMode();
        }

        // With a wall ahead the ball has speculative contacts, and Unity tells of all that is within one step of it, to its sides too.
        [UnityTest]
        public IEnumerator AFallingPaneIsNotShatteredByABallThatFliesPastIt([Values(0f, 0.8f, 1.6f)] float further)
        {
            TestScene.WithGround();
            Panel("Pane", 0f, 5f, new Vector3(2f, 1.5f, 0.05f), BreakableElement.CutMode.Cut, 12, "Glass");
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return Drop("Pane");
            TestScene.Cube("Wall", new Vector3(2f, 5f, 4f), new Vector3(1.5f, 6f, 1f));
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = new Vector3(1.8f, 5.5f, -20f - further);
            ball.transform.localScale = Vector3.one * 0.6f;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 60f;
            body.useGravity = false;
            ball.AddComponent<RuptureProjectile>();
            body.linearVelocity = Vector3.forward * 120f;
            for (int i = 0; i < 15; i++) yield return null;
            Assert.That(ball.transform.position.z, Is.GreaterThan(-2f), "the ball got there");
            Assert.That(Bodies("Pane"), Is.EqualTo(new[] { PiecesOf("Pane") }), "the pane falls on, whole");
            yield return new ExitPlayMode();
        }
    }
}
