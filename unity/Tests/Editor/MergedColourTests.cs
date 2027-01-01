using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Merge Draws with vertex colours: merged as the baker writes them now and as it did, with every corner in its own colour.</summary>
    public class MergedColourTests : BakingTests
    {
        static readonly int[] bytesACorner = { 52, 64, 48 };     // colours in four bytes, in four floats, and none

        static Color ColourOf(int corner) => new Color32((byte)(corner * 7), (byte)(corner * 31), (byte)(255 - (corner % 256)), (byte)(corner * 3));

        // As the baker writes them, or with colours in floats (as it once did for pieces), or with none.
        static Mesh Shape(PrimitiveType kind, VertexAttributeFormat? colours, float brighter = 1f)
        {
            var go = GameObject.CreatePrimitive(kind);
            var from = go.GetComponent<MeshFilter>().sharedMesh;
            var mesh = new Mesh();
            mesh.SetVertices(from.vertices); mesh.SetNormals(from.normals); mesh.SetTangents(from.tangents); mesh.SetUVs(0, from.uv);
            var tints = Enumerable.Range(0, from.vertexCount).Select(i => ColourOf(i) * brighter).ToList();
            if (colours == VertexAttributeFormat.Float32) mesh.SetColors(tints);
            if (colours == VertexAttributeFormat.UNorm8) mesh.SetColors(tints.ConvertAll(c => (Color32)c));
            mesh.SetTriangles(from.triangles, 0);
            Object.DestroyImmediate(go);
            return mesh;
        }

        static (MergedVertex[] corners, Color32[] colours) Read(Mesh mesh)
        {
            int count = mesh.GetSubMesh(0).vertexCount;
            var corners = new MergedVertex[count];
            var colours = new Color32[count];
            using (var buffer = mesh.GetVertexBuffer(0)) buffer.GetData(corners, 0, 0, count);
            using (var buffer = mesh.GetVertexBuffer(1)) buffer.GetData(colours, 0, 0, count);
            return (corners, colours);
        }

        [Test]
        public void EveryCornerKeepsItsColourWhicheverWayItIsWrittenAndWhoeverPlacesIt([Values("views", "pool", "card")] string by)
        {
            var meshes = new[] { Shape(PrimitiveType.Cube, VertexAttributeFormat.UNorm8), Shape(PrimitiveType.Sphere, VertexAttributeFormat.Float32), Shape(PrimitiveType.Capsule, null) };
            Assert.That(meshes.Select(m => m.GetVertexBufferStride(0)), Is.EqualTo(bytesACorner));
            MergedShapes shapes = by == "views" ? new MergedViews(true) : new MergedPool(64, 64, true);
            var draw = new MergedDraw(shapes, by == "card");
            try
            {
                if (by == "card" && !draw.OnCard) Assert.Ignore("this machine has no compute shaders");
                var allPlaces = System.Array.ConvertAll(meshes, m => m.vertices);
                var allUvs = System.Array.ConvertAll(meshes, m => m.uv);
                var kinds = new List<int> { 0, 1, 2, 1, 0 };
                Gather("at first", 0f);
                Gather("moved", 3f);
                kinds.RemoveAt(0);
                Gather("one fewer", 3f);
                kinds.Add(2);
                kinds.Add(0);
                Gather("two more", 4f);

                void Gather(string turn, float up)
                {
                    draw.Begin();
                    for (int i = 0; i < kinds.Count; i++)
                    {
                        var part = shapes.Find(kinds[i], meshes[kinds[i]], 0);
                        Assert.That(part.indexCount, Is.GreaterThan(0), "it can be merged");
                        draw.Add(part, 0, true, Matrix4x4.Translate(new Vector3(i * 3f, up, 0f)));
                    }

                    draw.End();
                    var (corners, colours) = Read(draw.MeshOf(0, true));
                    int at = 0;
                    for (int i = 0; i < kinds.Count; i++)
                    {
                        var places = allPlaces[kinds[i]];
                        var uvs = allUvs[kinds[i]];
                        for (int k = 0; k < places.Length; k++, at++)
                        {
                            Color32 meant = kinds[i] == 2 ? new Color32(255, 255, 255, 255) : ColourOf(k);
                            Assert.That(colours[at], Is.EqualTo(meant), $"{turn}: corner {k} of part {i}");
                            Assert.That((corners[at].position - places[k] - new Vector3(i * 3f, up, 0f)).magnitude, Is.LessThan(1e-4f), $"{turn}: in its place");
                            Assert.That((corners[at].uv - uvs[k]).magnitude, Is.LessThan(1e-6f), $"{turn}: with its texture");
                        }
                    }

                    Assert.That(at, Is.EqualTo(corners.Length));
                }
            }
            finally
            {
                draw.Dispose(); shapes.Dispose();
                foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ABuildingWithoutColoursPaysNothingForThem()
        {
            var mesh = Shape(PrimitiveType.Cube, null);
            var pool = new MergedViews();
            var draw = new MergedDraw(pool, false);
            draw.Begin();
            draw.Add(pool.Find(0, mesh, 0), 0, true, Matrix4x4.identity);
            draw.End();
            var made = draw.MeshOf(0, true);
            Assert.That(made.vertexBufferCount, Is.EqualTo(1));
            Assert.That(made.GetVertexBufferStride(0), Is.EqualTo(48));
            draw.Dispose(); pool.Dispose();
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void ColoursTooBrightForBytesAreDrawnAsTheyAre()
        {
            var mesh = Shape(PrimitiveType.Cube, VertexAttributeFormat.Float32, 2f);
            using var pool = new MergedViews(true);
            Assert.That(pool.Find(0, mesh, 0).indexCount, Is.Zero, "not merged: it would be dimmer");
            Assert.That(MergedFaults.Of(mesh)[0], Is.EqualTo(MergedFault.BrightColours));
            var written = new Mesh { vertices = mesh.vertices };
            VertexColours.Set(written, mesh.colors);
            Assert.That(written.GetVertexAttributeFormat(VertexAttribute.Color), Is.EqualTo(VertexAttributeFormat.Float32));
            Assert.That(written.colors, Is.EqualTo(mesh.colors), "and written as they are");
            Object.DestroyImmediate(mesh); Object.DestroyImmediate(written);
        }

        // A wall of blocks, each with a mesh of its own, all in one material.
        static BakedBuilding Wall(bool coloured, bool twoCoordinates = false)
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var root = new GameObject("Wall");
            for (int i = 0; i < 12; i++)
            {
                var mesh = Shape(PrimitiveType.Cube, coloured ? VertexAttributeFormat.UNorm8 : null);
                if (twoCoordinates) mesh.SetUVs(1, new Vector2[mesh.vertexCount]);
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.GetComponent<MeshFilter>().sharedMesh = mesh;
                block.transform.SetParent(root.transform, false);
                block.transform.localPosition = new Vector3(i % 4 - 1.5f, 0.5f + (i / 4), 0f);
            }

            var building = root.AddComponent<BreakableBuilding>();
            building.material = BreakableBuildingBaker.Preset("Concrete");
            building.keepSurface = true;
            building.pieceMass = 60f;      // (small, so of few corners: the processor merges no others)
            Bake(building);
            return root.GetComponent<BakedBuilding>();
        }

        // As a bake wrote the colours of pieces before: four floats a corner.
        static void InFloats(BakedStructure structure)
        {
            foreach (var shape in structure.shapes) One(shape.pieceMesh);

            static void One(Mesh mesh)
            {
                mesh.SetColors(new List<Color>(mesh.colors));
                Assert.That(mesh.GetVertexBufferStride(0), Is.EqualTo(64));
            }
        }

        [Test]
        public void ABakeWritesTheColoursOfPiecesInFourBytes()
        {
            var structure = Wall(true).structure;
            foreach (var shape in structure.shapes) One(shape.pieceMesh);

            static void One(Mesh mesh)
            {
                Assert.That(mesh.GetVertexAttributeFormat(VertexAttribute.Color), Is.EqualTo(VertexAttributeFormat.UNorm8));
                Assert.That(mesh.GetVertexBufferStride(0), Is.EqualTo(52));
                Assert.That(mesh.colors32.Distinct().Count(), Is.GreaterThan(5), "the colours of its blocks");
            }
        }

        [UnityTest]
        public IEnumerator AColouredBuildingTakesAsFewDrawsAsOneWithout([Values(true, false)] bool onCard, [Values(true, false)] bool bakedBefore)
        {
            var calls = new int[2];
            for (int turn = 0; turn < 2; turn++)
            {
                var made = Wall(turn == 1);
                if (turn == 1 && bakedBefore) InFloats(made.structure);
                made.mergeOnGpu = onCard;
                made.mergeSettledAfter = 0f;
                made.debrisBelow = 0f;
                yield return new EnterPlayMode();
                Time.captureDeltaTime = Time.fixedDeltaTime;
                for (int i = 0; i < 10; i++) yield return null;
                var wall = Object.FindAnyObjectByType<BakedBuilding>();
                wall.Collapse(0.2f, 1f);
                for (int i = 0; i < 150; i++) yield return null;   // (what stands is merged by the processor only once nothing has left it for a moment)
                calls[turn] = wall.DrawCalls;
                Assert.That(wall.StandingPieces, Is.LessThan(wall.PieceCount));
                wall.mergeDraws = false;
                yield return null; yield return null;
                Debug.Log($"SHAPE coloured {turn == 1}, on card {onCard}, baked before {bakedBefore}: {calls[turn]} draws, {wall.DrawCalls} with Merge Draws off");
                Assert.That(wall.DrawCalls, Is.GreaterThan(calls[turn] * 2), "there is something to merge");
                yield return new ExitPlayMode();
            }

            Assert.That(calls[1], Is.EqualTo(calls[0]).Within(2));
        }

        [Test]
        public void TheSceneCheckSaysHowManyPartsCannotBeMergedAndWhy()
        {
            static List<string> Said() => RuptureChecker.Check().ConvertAll(f => f.Message).FindAll(m => m.Contains("Merge Draws"));
            var wall = Wall(true);
            Assert.That(Said(), Is.Empty, "colours are merged");
            Assert.That(UnmergedParts.Of(wall.structure).Describe(false), Does.StartWith($"All {wall.structure.pieceCount} pieces and 12 elements"));
            InFloats(wall.structure);
            Assert.That(Said(), Is.Empty, "as they were baked before, too");

            wall = Wall(true, true);
            var said = Said();
            Assert.That(said.Count, Is.EqualTo(1), string.Join("\n", said));
            Assert.That(said[0], Does.Contain($"{wall.structure.pieceCount} of its {wall.structure.pieceCount} pieces").And.Contain("12 of its 12 elements").And.Contain("more than one set of texture coordinates"));
            wall.mergeDraws = false;
            Assert.That(Said(), Is.Empty, "it was not asked for");
        }

        [Test]
        public void AWallOfUnitysOwnCubesIsMergedToo()
        {
            var wall = Wall(false);
            var root = wall.gameObject;
            foreach (var block in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.sharedMesh = cube.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(cube);
            }

            Bake(root.GetComponent<BreakableBuilding>());
            Assert.That(UnmergedParts.Of(wall.structure).ToMend(), Is.Empty);
        }

        [Test]
        public void WhatIsSeeThroughIsSaidInTheInspectorAndIsNoFault()
        {
            var wall = Wall(false);
            var glass = new Material(wall.structure.materials[0]) { renderQueue = (int)RenderQueue.Transparent };
            wall.structure.materials[0] = glass;
            var found = UnmergedParts.Of(wall.structure);
            Assert.That(found.None, Is.False);
            Assert.That(found.ToMend(), Is.Empty);
            Assert.That(found.Describe(false), Does.Contain("12 of its 12 elements").And.Contain("see-through"));
            Object.DestroyImmediate(glass);
        }
    }
}
