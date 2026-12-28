using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>The offline bake: pieces add up to the solid they were cut from, hulls are small, links make sense.</summary>
    public class BakedTests
    {
        static float Volume(Mesh mesh, int subMesh)
        {
            var v = mesh.vertices; var t = mesh.GetTriangles(subMesh);
            double sum = 0;
            for (int i = 0; i < t.Length; i += 3) sum += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
            return (float)(sum / 6.0);
        }

        static BakedStructure BakeWall(FractureSettings pattern, float pieceMass, out BakeElement element)
        {
            var mesh = MeshSlicer.Box(Vector3.zero, new Vector3(3f, 2.7f, 0.3f)).ToMesh("TestWall");
            var material = RuptureMaterial.Create("TestConcrete", 2400f, 30e6f, 3e6f, 4e6f, 1.5e5f, 2e8f, 1.2e9f, BreakBehaviour.Brittle, new FractureStyle());
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var surface = new Material(shader ? shader : Shader.Find("Standard"));
            element = new BakeElement { name = "Wall", mesh = mesh, material = material, surface = surface, inside = surface, pattern = pattern };
            var joints = new List<BakeJoint> { new() { a = 0, b = -1, point = new Vector3(0, -1.35f, 0), extent = new Vector3(1.5f, 0, 0.15f), area = 0.9f } };
            const string path = "Assets/RuptureTestWall_Baked.asset";
            var baked = StructureBaker.Bake(new[] { element }, joints, path, new BakeOptions { pieceMass = pieceMass, roughness = 0f });
            return baked;
        }

        [TearDown]
        public void RemoveAsset() => AssetDatabase.DeleteAsset("Assets/RuptureTestWall_Baked.asset");

        [Test]
        public void ThePiecesOfAWallAddUpToTheWall()
        {
            var baked = BakeWall(new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 12 }, 220f, out _);
            var shape = baked.shapes[0];
            Assert.Greater(shape.pieces.Length, 4);
            float sum = 0f, drawn = 0f;
            foreach (var p in shape.pieces)
            {
                sum += p.volume;
                if (p.subMeshSurface >= 0) drawn += Volume(shape.pieceMesh, p.subMeshSurface);
                if (p.subMeshInside >= 0) drawn += Volume(shape.pieceMesh, p.subMeshInside);
                Assert.IsTrue(p.hull == HullKind.Box || (p.hullCount >= 4 && p.hullCount <= 16), "a hull has 4 to 16 corners");
                Assert.IsTrue(shape.bounds.Contains(p.centre), "a piece's centre lies in the wall");
            }
            float wall = 3f * 2.7f * 0.3f;
            Assert.AreEqual(wall, sum, wall * 0.01f, "piece volumes");
            Assert.AreEqual(wall, Mathf.Abs(drawn), wall * 0.01f, "the drawn pieces are closed solids that fill the wall");
            Assert.AreEqual(wall * 2400f, baked.totalMass, 1f);
            Assert.AreEqual(shape.pieces.Length, baked.pieceCount);
        }

        [Test]
        public void LinksJoinNeighboursAndTheGround()
        {
            var baked = BakeWall(new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 12 }, 220f, out _);
            var shape = baked.shapes[0];
            Assert.Greater(shape.links.Length, shape.pieces.Length - 2, "the pieces of one wall hold together");
            foreach (var l in shape.links)
            {
                Assert.AreNotEqual(l.a, l.b);
                Assert.Greater(l.area, 0f);
                Assert.Greater(l.strength, 0f);
            }
            int ground = 0; float area = 0f;
            foreach (var l in baked.links) if (l.b < 0) { ground++; area += l.area; }
            Assert.Greater(ground, 0, "the wall stands on the ground");
            Assert.AreEqual(0.9f, area, 0.05f, "the ground joint's area is shared out, not lost");
        }

        [Test]
        public void BoxCellsWeldIntoFewFacesWithTheSameVolume()
        {
            // A 4 x 3 x 1 block of unit boxes: 12 cells, and as one lump a box again.
            var cells = new List<MeshSlicer.Part>();
            for (int x = 0; x < 4; x++) for (int y = 0; y < 3; y++) cells.Add(MeshSlicer.Box(new Vector3(x, y, 0), Vector3.one));
            var solid = CellSolid.FromCells(cells);
            var all = new List<int>(); for (int i = 0; i < solid.Count; i++) all.Add(i);
            var welded = solid.WeldBoxes(all, Matrix4x4.identity);
            Assert.IsNotNull(welded, "boxes weld");
            Assert.AreEqual(12f, welded.volume, 1e-3f);
            Assert.AreEqual(36, welded.vertices.Length, "six rectangles, two triangles each");
            // An L of three boxes keeps its notch.
            var l = solid.WeldBoxes(new List<int> { 0, 1, 3 }, Matrix4x4.identity);
            Assert.IsNotNull(l);
            Assert.AreEqual(3f, l.volume, 1e-3f);
        }

        [Test]
        public void EveryPieceFindsItsElement()
        {
            var baked = BakeWall(new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 8 }, 220f, out _);
            for (int g = 0; g < baked.pieceCount; g++)
            {
                baked.Locate(g, out int m, out int local);
                Assert.AreEqual(0, m);
                Assert.AreEqual(g, local);
            }
        }

        [Test]
        public void ATurnedElementStandsAsItsOwnBoxNotAsItsBounds()
        {
            var plank = MeshSlicer.Box(Vector3.zero, new Vector3(4f, 0.2f, 0.2f)).ToMesh("TestPlank");
            var shape = new BakedShape { whole = plank };
            var host = new GameObject("TestHost");
            try
            {
                // Square to the building: its box in the building's space, on the host itself.
                var square = new BakedElement { toStructure = Matrix4x4.Translate(new Vector3(1f, 2f, 3f)), bounds = new Bounds(new Vector3(1f, 2f, 3f), new Vector3(4f, 0.2f, 0.2f)) };
                var a = PieceColliders.StandingBox(host, square, shape);
                Assert.AreSame(host, a.gameObject);
                Assert.That(a.size, Is.EqualTo(new Vector3(4f, 0.2f, 0.2f)));
                // A quarter turn fills the same box: still on the host.
                var quarter = new BakedElement { toStructure = Matrix4x4.Rotate(Quaternion.Euler(0f, 90f, 0f)), bounds = new Bounds(Vector3.zero, new Vector3(0.2f, 0.2f, 4f)) };
                Assert.AreSame(host, PieceColliders.StandingBox(host, quarter, shape).gameObject);
                // Leaning at 45 degrees its bounds would be a slab 2.97 m square: it gets its own box, turned with it.
                var lean = Matrix4x4.TRS(new Vector3(0f, 5f, 0f), Quaternion.Euler(0f, 0f, 45f), Vector3.one);
                var leaning = new BakedElement { toStructure = lean, bounds = new Bounds(new Vector3(0f, 5f, 0f), new Vector3(2.97f, 2.97f, 0.2f)) };
                var c = PieceColliders.StandingBox(host, leaning, shape);
                Assert.AreNotSame(host, c.gameObject);
                Assert.That(c.size, Is.EqualTo(new Vector3(4f, 0.2f, 0.2f)));
                Assert.That(Quaternion.Angle(c.transform.localRotation, Quaternion.Euler(0f, 0f, 45f)), Is.LessThan(0.01f));
                Assert.That(Vector3.Distance(c.transform.localPosition, new Vector3(0f, 5f, 0f)), Is.LessThan(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(plank);
            }
        }
    }
}
