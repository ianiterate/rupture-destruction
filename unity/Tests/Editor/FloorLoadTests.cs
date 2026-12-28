using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>However a floor is cut, what stands on it comes down into the post right under it, and it still bends: the posts beside one that is gone take most of its load.</summary>
    public class FloorLoadTests : BakingTests
    {
        const int Seeds = 10;              // (An element's place in the building is the seed it is cut with.)
        const float Thick = 0.25f, High = 2.5f, Post = 0.3f;

        static GameObject NewRoot()
        {
            TestScene.Empty();
            return new GameObject("Floors");
        }

        static GameObject Box(GameObject root, string name, Vector3 centre, Vector3 size, RuptureMaterial material, int pieces)
        {
            var go = TestScene.Part(root, name, centre, size);
            var element = go.AddComponent<BreakableElement>();
            element.material = material; element.pieces = pieces;
            return go;
        }

        // A floor lying down; turned: made standing up, and laid down by the way its object is turned.
        static void Floor(GameObject root, string name, Vector3 centre, Vector2 size, RuptureMaterial material, int pieces, bool turned)
        {
            var go = Box(root, name, centre, turned ? new Vector3(size.x, size.y, Thick) : new Vector3(size.x, Thick, size.y), material, pieces);
            if (turned) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        static RuptureMaterial Concrete(System.Action<RuptureMaterial> set = null)
        {
            var material = Object.Instantiate(BreakableBuildingBaker.Preset("Concrete"));
            set?.Invoke(material);
            return material;
        }

        static BakedBuilding BakeEven(GameObject root)
        {
            var player = Bake(root);
            player.strain = true; player.uneven = 0f;
            return player;
        }

        static int IndexOf(BakedBuilding building, string name) => System.Array.FindIndex(building.structure.elements, e => e.name == name);

        // Ten floors of 3.5 x 3.5 m, each on four posts at its corners with four heavy columns right above them, and on those a stiff block or nothing.
        static BakedBuilding Floors(FracturePattern pattern, AxisMode axis, bool block, bool turned)
        {
            const float side = 3.5f, corner = (side - Post) * 0.5f;
            var root = NewRoot();
            RuptureMaterial plain = Concrete(), heavy = Concrete(m => m.density = 24000f), broken = Concrete(m => m.style = new FractureStyle { pattern = pattern, axisMode = axis });
            var post = new Vector3(Post, High, Post);
            for (int s = 0; s < Seeds; s++)
            {
                var at = new Vector3(s * 8f, 0f, 0f);
                for (int c = 0; c < 4; c++)
                {
                    var foot = at + new Vector3(c % 2 == 0 ? -corner : corner, 0f, c < 2 ? -corner : corner);
                    Box(root, $"Post {s} {c}", foot + Vector3.up * (High * 0.5f), post, plain, 2);
                    Box(root, $"Column {s} {c}", foot + Vector3.up * (High * 1.5f + Thick), post, heavy, 2);
                }
                if (block) Box(root, $"Block {s}", at + Vector3.up * (High * 2f + Thick + 0.5f), new Vector3(side, 1f, side), plain, 2);
                Floor(root, $"Floor {s}", at + Vector3.up * (High + Thick * 0.5f), new Vector2(side, side), broken, 35, turned);
            }
            return BakeEven(root);
        }

        [Test]
        public void EveryPostCarriesItsQuarter(
            [Values("Slabs Thinnest", "Voronoi Thinnest", "Splinters Thinnest", "Splinters Longest")] string cut, [Values] bool block, [Values] bool bakedBefore)
        {
            var words = cut.Split(' ');
            var pattern = System.Enum.Parse<FracturePattern>(words[0]);
            var axis = System.Enum.Parse<AxisMode>(words[1]);
            var player = Floors(pattern, axis, block, false);
            if (bakedBefore) foreach (var shape in player.structure.shapes) for (int l = 0; l < shape.links.Length; l++) shape.links[l].normal = Vector3.zero;
            Quarters(player, block, $"{cut} {(block ? "block" : "loose")} {(bakedBefore ? "baked before" : "new")}");
        }

        [Test]
        public void AFloorTurnedOnItsSideInItsOwnSpaceIsTheSame([Values] bool bakedBefore)
        {
            var player = Floors(FracturePattern.Slabs, AxisMode.Thinnest, true, true);
            if (bakedBefore) foreach (var shape in player.structure.shapes) for (int l = 0; l < shape.links.Length; l++) shape.links[l].normal = Vector3.zero;
            Quarters(player, true, "turned" + (bakedBefore ? " baked before" : ""));
        }

        static void Quarters(BakedBuilding player, bool block, string what)
        {
            player.BeginPreview();
            float least = float.MaxValue, most = 0f;
            for (int s = 0; s < Seeds; s++)
            {
                var posts = Enumerable.Range(0, 4).Select(c => player.strains.WholeLoadOf(IndexOf(player, $"Post {s} {c}"))).ToArray();
                float quarter = posts.Sum() / 4f;
                Assert.That(quarter, Is.EqualTo(block ? 15127f : 7777f).Within(2).Percent, "all of it comes down into the posts: a post, a column and a quarter of the rest");
                least = Mathf.Min(least, posts.Min() / quarter); most = Mathf.Max(most, posts.Max() / quarter);
            }
            player.EndPreview();
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "SHAPE quarters {0}: {1:0.00} to {2:0.00}", what, least, most));
            Assert.That(least, Is.GreaterThan(0.7f), "no post is passed over");
            Assert.That(most, Is.LessThan(1.3f), "none carries for the others");
        }

        [Test]
        public void ThePostsBesideOneThatIsGoneTakeMostOfItsLoad([Values(FracturePattern.Slabs, FracturePattern.Voronoi)] FracturePattern pattern)
        {
            // Two rows of four posts under a long floor with a column on each.
            var root = NewRoot();
            RuptureMaterial plain = Concrete(), broken = Concrete(m => m.style = new FractureStyle { pattern = pattern, axisMode = AxisMode.Thinnest });
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 2; z++)
                {
                    var foot = new Vector3(x * 4f, 0f, z * 4f);
                    Box(root, $"Post {x} {z}", foot + Vector3.up * (High * 0.5f), new Vector3(Post, High, Post), plain, 2);
                    Box(root, $"Column {x} {z}", foot + Vector3.up * (High * 1.5f + Thick), new Vector3(Post, High, Post), plain, 2);
                }
            Floor(root, "Floor", new Vector3(6f, High + Thick * 0.5f, 2f), new Vector2(12.6f, 4.6f), broken, 90, false);
            var player = BakeEven(root);
            player.BeginPreview();
            float[] front = Row(0), back = Row(1);
            player.PreviewWithout(new[] { IndexOf(player, "Post 1 0") }, new List<int>());
            float[] frontNow = Row(0), backNow = Row(1);
            player.EndPreview();
            float beside = frontNow[0] - front[0] + frontNow[2] - front[2] + backNow[1] - back[1], far = frontNow[3] - front[3] + backNow[3] - back[3];
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "SHAPE beside {0}: {1:0.000}, far {2:0.000}", pattern, beside, far));
            Assert.That(beside, Is.GreaterThan(0.1f), "the three posts 4 m away take over");
            Assert.That(beside, Is.GreaterThan(10f * far), "and the two furthest away hardly notice");

            float[] Row(int z) => Enumerable.Range(0, 4).Select(x => player.strainer.TryStrainOf(IndexOf(player, $"Post {x} {z}"), out float carries) ? carries : 0f).ToArray();
        }

        [Test]
        public void EveryJointInsideAFloorKnowsWhichWayItsFaceLooks()
        {
            var baked = Floors(FracturePattern.Slabs, AxisMode.Thinnest, false, false).structure;
            int level = 0;
            foreach (var shape in baked.shapes)
                foreach (var l in shape.links)
                {
                    Assert.That(l.normal.magnitude, Is.EqualTo(1f).Within(1e-3f));
                    Assert.That(Vector3.Dot(l.normal, shape.pieces[l.b].centre - shape.pieces[l.a].centre), Is.GreaterThan(0f), "from a to b");
                    if (Mathf.Abs(l.normal.y) > 0.8f) level++;
                }
            Assert.That(level, Is.GreaterThan(100), "flat chunks lie on each other");
            foreach (var l in baked.links) Assert.That(l.normal, Is.EqualTo(Vector3.zero), "between elements it is told from their boxes");
        }
    }
}
