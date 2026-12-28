using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>What a bake makes of a building, and what it leaves alone.</summary>
    public class BakeTests
    {
        const string BakedAsset = "Assets/RuptureBakeTest.asset";
        readonly List<Object> made = new();

        [SetUp]
        public void Begin() => TestScene.Empty();

        [TearDown]
        public void PutBack()
        {
            foreach (var one in made) Object.DestroyImmediate(one);
            made.Clear();
            AssetDatabase.DeleteAsset(BakedAsset);
        }

        Material Paint(Color colour)
        {
            var paint = new Material(Shader.Find("Sprites/Default")) { color = colour };
            made.Add(paint);
            return paint;
        }

        // A row of walls made of Unity's own cube, each of the same size and in a paint of its own.
        static BreakableBuilding Walls(params Material[] paints)
        {
            var root = new GameObject("Walls");
            for (int i = 0; i < paints.Length; i++)
                TestScene.Cube($"Wall {i}", new Vector3(i * 2f, 1.5f, 0f), new Vector3(2f, 3f, 0.3f), root.transform).GetComponent<Renderer>().sharedMaterial = paints[i];
            return root.AddComponent<BreakableBuilding>();
        }

        [Test]
        public void WallsOfOneShapeKeepTheirOwnColours()
        {
            Material red = Paint(Color.red), blue = Paint(Color.blue);
            var baked = BreakableBuildingBaker.Bake(Walls(red, blue, red), BakedAsset);
            var shapes = baked.elements.Select(e => baked.shapes[e.shape]).ToArray();
            Assert.That(baked.materials[shapes[0].surface].color, Is.EqualTo(Color.red));
            Assert.That(baked.materials[shapes[1].surface].color, Is.EqualTo(Color.blue), "what breaks off the second wall is blue as well");
            Assert.That(baked.elements[2].shape, Is.EqualTo(baked.elements[0].shape), "two of the same colour are cut once");
        }

        /// <summary>So it is in a building: it weighs what it should, comes apart, and is drawn with the storeys.</summary>
        /// <param name="kind">What it has that is not a triangle.</param>
        [Test]
        public void AMeshOfQuadsOrWithLinesInItIsLikeAnyOther([Values(MeshTopology.Quads, MeshTopology.Lines)] MeshTopology kind)
        {
            var mesh = TestScene.Imported(kind);
            made.Add(mesh);
            var root = new GameObject("House");
            TestScene.Part(root, "Block", Vector3.up * 0.5f, mesh);
            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset("Concrete");
            var baked = BreakableBuildingBaker.Bake(building, BakedAsset);
            Assert.That(baked.elements[0].mass, Is.EqualTo(building.material.density).Within(1f), "a cubic metre");
            Assert.That(baked.shapes[0].pieces.Length, Is.GreaterThan(1));
            Assert.That(baked.sections[0].mesh.triangles.Length, Is.EqualTo(36), "two triangles on each side");
        }

        [Test]
        public void NeitherACheckNorABakeLeavesMeshesBehind()
        {
            var walls = Walls(Paint(Color.red), Paint(Color.blue));
            walls.transform.GetChild(1).localScale = new Vector3(2f, 2.5f, 0.3f);
            int before = TestScene.MadeMeshes;
            RuptureChecker.Check();
            Assert.That(TestScene.MadeMeshes, Is.EqualTo(before), "after a check of the scene");
            BreakableBuildingBaker.Gather(walls, out var elements, out _, out var from);
            Assert.That(TestScene.MadeMeshes, Is.EqualTo(before + 2), "each size has a mesh of its own to be cut");
            BreakableBuildingBaker.DropCopies(elements, from);
            Assert.That(TestScene.MadeMeshes, Is.EqualTo(before));
            for (int i = 0; i < 2; i++) BreakableBuildingBaker.Bake(walls, BakedAsset);
            Assert.That(TestScene.MadeMeshes, Is.EqualTo(before), "after two bakes");
            Assert.That(walls.baked.shapes.All(s => s.whole && s.pieceMesh), "and the baked asset has all of its own");
        }

        [Test]
        public void ABakeThatFailsLeavesNothingBehindAndTheAssetAsItWas()
        {
            var walls = Walls(Paint(Color.red), Paint(Color.blue));
            TestScene.Cube("Stripe", new Vector3(0f, 0f, -0.6f), new Vector3(0.9f, 0.1f, 0.2f), walls.transform.GetChild(0)).AddComponent<BreakableDecoration>();
            var baked = BreakableBuildingBaker.Bake(walls, BakedAsset);
            int pieces = baked.pieceCount;
            BreakableBuildingBaker.Gather(walls, out var elements, out var joints, out var from);
            Assert.That(elements[0].decorations, Has.Count.EqualTo(1));
            int before = TestScene.MadeMeshes;
            elements[1].material = null;
            Assert.That(() => StructureBaker.Bake(elements, joints, BakedAsset), Throws.Exception);
            Assert.That(TestScene.MadeMeshes, Is.EqualTo(before));
            Assert.That(baked.pieceCount, Is.EqualTo(pieces));
            Assert.That(baked.shapes.All(s => s.pieceMesh));
            BreakableBuildingBaker.DropCopies(elements, from);
        }

        [Test]
        public void APatternThatElementsShareIsLeftAsItIs()
        {
            BreakableBuildingBaker.Gather(Walls(Paint(Color.red), Paint(Color.blue)), out var elements, out var joints, out var from);
            var pattern = new FractureSettings { pieces = 7, seed = 3 };
            foreach (var element in elements) element.pattern = pattern;
            StructureBaker.Bake(elements, joints, BakedAsset);
            Assert.That(pattern.pieces, Is.EqualTo(7));
            Assert.That(pattern.seed, Is.EqualTo(3));
            Assert.That(pattern.focus, Is.EqualTo(Vector3.zero));
            BreakableBuildingBaker.DropCopies(elements, from);
        }

        [Test]
        public void OtherUnsavedWorkIsNotSavedAlong()
        {
            const string Other = "Assets/RuptureBakeTestOther.mat";
            var other = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(other, Other);
            AssetDatabase.SaveAssetIfDirty(other);
            other.color = Color.green;
            EditorUtility.SetDirty(other);
            BreakableBuildingBaker.Bake(Walls(Paint(Color.red)), BakedAsset);
            bool unsaved = EditorUtility.IsDirty(other);
            AssetDatabase.DeleteAsset(Other);
            Assert.That(unsaved, "a bake saves what it made, and no more");
        }
    }
}
