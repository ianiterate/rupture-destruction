using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>One component on a wall parts it into layers that break one after the other.</summary>
    public class BreakableLayersTests
    {
        static readonly bool[] InBricks = { false, false, true };
        static readonly float[] Thick = { 0.01f, 0.02f, 0.22f };
        static readonly string[] Names = { "Tiles", "Plaster", "Brick" };
        static BreakableLayers Wall(bool otherSide = false)
        {
            TestScene.WithGround();
            var go = TestScene.Cube("Wall", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.25f));
            var wall = go.AddComponent<BreakableLayers>();
            wall.otherSide = otherSide;
            return wall;
        }

        static BreakableLayers InPlay() => Object.FindAnyObjectByType<BreakableLayers>();

        static Bounds BoxOf(BreakableObject part) => part.GetComponent<Renderer>().bounds;

        [UnityTest]
        public IEnumerator AsItIsAddedItIsTilesOnPlasterOnBrick([Values(false, true)] bool otherSide)
        {
            Wall(otherSide);
            yield return new EnterPlayMode();
            while (!InPlay().IsReady) yield return null;
            var wall = InPlay();
            float side = otherSide ? 1f : -1f;
            Assert.That(wall.Parts.Select(p => p.name), Is.EqualTo(Names));
            Assert.That(wall.Parts.Select(p => BoxOf(p).size.z), Is.EqualTo(Thick).AsCollection.Within(1e-4f));
            Assert.That(BoxOf(wall.Parts[0]).center.z, Is.EqualTo(side * 0.12f).Within(1e-4f), "the tiles are on the front");
            Assert.That(wall.Parts.Sum(p => p.Volume), Is.EqualTo(3f).Within(1e-3f), "nothing of the wall is lost");
            Assert.That(wall.Parts.Select(p => p.ownStyle && p.style.pattern == FracturePattern.Bricks), Is.EqualTo(InBricks), "brick breaks along its joints");
            Assert.That(wall.Parts.Select(p => p.fixedTo), Is.EqualTo(new[] { wall.Parts[1], wall.Parts[2], null }));
            Assert.That(wall.GetComponent<Renderer>().enabled || wall.GetComponent<Collider>().enabled, Is.False, "the layers stand in its place");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AHoleGoesThroughLayerByLayer()
        {
            Wall();
            yield return new EnterPlayMode();
            while (!InPlay().IsReady) yield return null;
            var wall = InPlay();
            BreakableObject tiles = wall.Parts[0], plaster = wall.Parts[1], brick = wall.Parts[2];
            tiles.Strike(new Vector3(0f, 1.5f, -0.125f), Vector3.zero, tiles.BreakEnergy * 0.05f);
            Assert.That(tiles.IsBroken && !plaster.IsBroken && !brick.IsBroken, "a light blow takes tiles off and shows the plaster");
            brick.Strike(new Vector3(0f, 1.5f, 0.1f), Vector3.zero, brick.BreakEnergy * 0.15f);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(plaster.IsBroken, "what the brick carried comes down with it");
            wall.Restore();
            Assert.That(wall.Parts.Any(p => p.IsBroken), Is.False);
            wall.enabled = false;
            Assert.That(tiles.isActiveAndEnabled, Is.False, "switched off, its layers are off too");
            wall.enabled = true;
            Assert.That(tiles.isActiveAndEnabled);
            Object.Destroy(wall.gameObject);
            yield return null;
            Assert.That(!tiles, "and they go with it");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WithJointsWholeTilesComeOff()
        {
            // (As the manual says it: square tiles of 20 cm.)
            Wall().layers[0].joints = BrickLayout.RunningBond(1f, 5, 5, 0f);
            yield return new EnterPlayMode();
            while (!InPlay().IsReady) yield return null;
            var tiles = InPlay().Parts[0];
            tiles.Strike(new Vector3(0f, 1.5f, -0.125f), Vector3.zero, tiles.BreakEnergy * 0.05f);
            float whole = 0.2f * 0.2f * 0.01f;
            var cut = tiles.Cutting.arrays.Select(piece => piece.volume).ToArray();
            Assert.That(cut.Count(volume => Mathf.Abs(volume - whole) < whole * 0.02f), Is.GreaterThan(cut.Length * 0.8f), $"whole tiles, of {cut.Length} pieces");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator EachWearsWhatItIsGivenAndTheFirstTheWallsOwn()
        {
            var wall = Wall();
            var own = wall.GetComponent<Renderer>().sharedMaterial;
            var red = new Material(own) { name = "Red" };
            wall.layers[2].surface = red;
            wall.layers[0].inside = null;
            yield return new EnterPlayMode();
            while (!InPlay().IsReady) yield return null;
            wall = InPlay();
            Assert.That(wall.Parts[0].GetComponent<Renderer>().sharedMaterials.All(m => m.name != "Red"));
            Assert.That(wall.Parts[2].GetComponent<Renderer>().sharedMaterials.All(m => m.name == "Red"));
            // The front of the wall looks as it did: a texture that runs from 0 to 1 over it still does.
            var mesh = wall.Parts[0].GetComponent<MeshFilter>().sharedMesh;
            var uv = Enumerable.Range(0, mesh.vertexCount).Where(i => mesh.normals[i].z < -0.9f).Select(i => mesh.uv[i]).ToArray();
            Assert.That(uv.Max(p => p.x) - uv.Min(p => p.x), Is.EqualTo(1f).Within(0.01f));
            Assert.That(uv.Max(p => p.y) - uv.Min(p => p.y), Is.EqualTo(1f).Within(0.01f));
            yield return new ExitPlayMode();
        }
    }
}
