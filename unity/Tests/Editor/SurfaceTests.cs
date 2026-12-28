using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a broken object looks like: its own surface, several materials as one body, decoration, bricks, and parting evenly.</summary>
    public class SurfaceTests
    {
        static Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(go);
            return mesh;
        }

        static Material Coloured(string name) => new(Shader.Find("Sprites/Default")) { name = name };

        static GameObject Shape(string name, Mesh mesh, Vector3 at, Vector3 size, Material material, Transform parent = null)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.localScale = size;
            return go;
        }

        // A ball whose UVs and colours say where on it they are.
        static BreakableObject Ball(Vector3 size, FracturePattern pattern = FracturePattern.Voronoi)
        {
            var mesh = Primitive(PrimitiveType.Sphere);
            var v = mesh.vertices;
            mesh.uv = v.Select(p => new Vector2(p.x + 3f * p.z, p.y)).ToArray();
            mesh.SetUVs(1, v.Select(p => new Vector2(p.z, p.x)).ToArray());
            mesh.colors = v.Select(p => new Color(p.x + 0.5f, p.y + 0.5f, p.z + 0.5f)).ToArray();
            mesh.RecalculateTangents();
            var b = Shape("Ball", mesh, new Vector3(5f, 2f, 1f), size, Coloured("Sugar")).AddComponent<BreakableObject>();
            b.pieces = 25;
            b.ownStyle = true;
            b.style = new FractureStyle { pattern = pattern };
            return b;
        }

        static readonly Vector3[] Sizes = { Vector3.one, new(2f, 1f, 0.7f), new(-1f, 1f, 1f) };

        [Test]
        public void ASmoothBallStaysSmoothAndKeepsItsUVsAndColours([ValueSource(nameof(Sizes))] Vector3 size, [Values(FracturePattern.Voronoi, FracturePattern.Radial)] FracturePattern pattern)
        {
            TestScene.Empty();
            var b = Ball(size, pattern);
            b.keepSurface = true;
            var pieces = b.Cutting.PreviewCut();
            Assert.That(pieces.Count, Is.GreaterThan(10));
            float worstNormal = 0f, worstUv = 0f, worstColour = 0f, handed = 0f;
            int corners = 0;
            foreach (var a in pieces)
                foreach (int i in a.outer)
                {
                    corners++;
                    // Where on the ball of the mesh it is; a stretched ball's normals lean the other way.
                    Vector3 p = new(a.vertices[i].x / size.x, a.vertices[i].y / size.y, a.vertices[i].z / size.z);
                    Vector3 n = new Vector3(p.x / size.x, p.y / size.y, p.z / size.z).normalized;
                    worstNormal = Mathf.Max(worstNormal, Vector3.Angle(n, a.normals[i]));
                    worstUv = Mathf.Max(worstUv, (a.uvs[i] - new Vector2(p.x + 3f * p.z, p.y)).magnitude, ((Vector2)a.moreUvs[1][i] - new Vector2(p.z, p.x)).magnitude);
                    worstColour = Mathf.Max(worstColour, Mathf.Abs(a.colours[i].r - p.x - 0.5f), Mathf.Abs(a.colours[i].g - p.y - 0.5f), Mathf.Abs(a.colours[i].b - p.z - 0.5f));
                    handed = Mathf.Max(handed, Mathf.Abs(Vector3.Dot(a.tangents[i], a.normals[i])));
                }
            Debug.Log($"SHAPE ball {size} {pattern}: {pieces.Count} pieces, {corners} corners, normal {worstNormal:0.00} deg, uv {worstUv:0.0000}, colour {worstColour:0.0000}, tangent {handed:0.00}");
            Assert.That(worstNormal, Is.LessThan(4f), "degrees off a round ball");
            Assert.That(worstUv, Is.LessThan(2e-3f), "the texture stays where it was");
            Assert.That(worstColour, Is.LessThan(2e-3f), "and the colours");
        }

        [Test]
        public void ABakedColumnStaysRoundOnlyWhenAsked([Values] bool keep)
        {
            TestScene.Empty();
            var root = new GameObject("Hall").AddComponent<BreakableBuilding>();
            root.keepSurface = keep;
            var mesh = Primitive(PrimitiveType.Cylinder);
            mesh.colors = mesh.vertices.Select(p => new Color(p.x + 0.5f, p.y * 0.5f + 0.5f, p.z + 0.5f)).ToArray();
            Shape("Column", mesh, new Vector3(0f, 2f, 0f), new Vector3(1f, 2f, 1f), Coloured("Stone"), root.transform);
            const string Path = "Assets/__RuptureTest_Column.asset";
            try
            {
                var baked = BreakableBuildingBaker.Bake(root, Path);
                Assert.AreEqual(BreakableBuildingBaker.Fingerprint(root, new List<GameObject> { root.transform.GetChild(0).gameObject }), root.bakedFingerprint);
                var pieces = baked.shapes[0].pieceMesh;
                var v = pieces.vertices; var n = pieces.normals; var c = pieces.colors;
                float worst = 0f, tint = 0f;
                foreach (int i in baked.shapes[0].pieces.Where(p => p.subMeshSurface >= 0).SelectMany(p => pieces.GetTriangles(p.subMeshSurface)))
                {
                    if (Mathf.Abs(n[i].y) > 0.5f) continue;   // its two ends
                    worst = Mathf.Max(worst, Vector3.Angle(new Vector3(v[i].x, 0f, v[i].z), n[i]));
                    if (keep) tint = Mathf.Max(tint, Mathf.Abs(c[i].r - v[i].x - 0.5f), Mathf.Abs(c[i].b - v[i].z - 0.5f));
                }
                Debug.Log($"SHAPE column kept {keep}: {baked.shapes[0].pieces.Length} pieces, normal {worst:0.00} deg, colour {tint:0.0000}");
                Assert.AreEqual(keep, c.Length > 0);
                if (keep) { Assert.That(worst, Is.LessThan(1f)); Assert.That(tint, Is.LessThan(2e-3f)); }
                else Assert.That(worst, Is.GreaterThan(5f), "flat faces, as before");
            }
            finally { AssetDatabase.DeleteAsset(Path); }
        }

        [UnityTest]
        public IEnumerator ASavedCutKeepsTheLookToo()
        {
            TestScene.Empty();
            const string Path = "Assets/__RuptureTest_Cake.asset";
            var b = Cake(true, out var trims);
            var saved = BreakableObjectBaker.Bake(b, Path);
            Assert.That(BreakableObjectBaker.UpToDate(b));
            trims[1].transform.position += Vector3.right * 0.05f;
            Assert.IsFalse(BreakableObjectBaker.UpToDate(b), "a pearl was moved");
            trims[1].transform.position -= Vector3.right * 0.05f;
            Assert.That(BreakableObjectBaker.UpToDate(b));
            b.keepSurface = false;
            Assert.IsFalse(BreakableObjectBaker.UpToDate(b));
            b.keepSurface = true;
            Assert.AreEqual(saved.Count + 1, saved.layerStart.Length);
            yield return new EnterPlayMode();
            b = Object.FindAnyObjectByType<BreakableObject>();
            yield return null;
            b.Break(b.transform.position, Vector3.zero);
            var worn = new HashSet<string>();
            foreach (var p in b.Pieces)
            {
                var r = p.GetComponent<MeshRenderer>();
                var mesh = p.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.name, Does.Contain("piece"));
                Assert.AreEqual(mesh.subMeshCount, r.sharedMaterials.Length);
                worn.UnionWith(r.sharedMaterials.Where(m => m).Select(m => m.name));
            }
            Assert.That(worn.Contains("Cake") && worn.Contains("Icing") && worn.Contains("Pearl"));
            yield return new ExitPlayMode();
            AssetDatabase.DeleteAsset(Path);
        }

        [Test]
        public void TheBrokenFacesAreTheSameEitherWayAndOffMeansAsBefore()
        {
            TestScene.Empty();
            var b = Ball(Vector3.one);
            b.keepSurface = false;
            var plain = b.Cutting.PreviewCut();
            b.keepSurface = true;
            var kept = b.Cutting.PreviewCut();
            Assert.AreEqual(plain.Count, kept.Count);
            for (int k = 0; k < plain.Count; k++)
            {
                Assert.IsNull(plain[k].layers); Assert.IsNull(plain[k].colours);
                Assert.AreEqual(plain[k].volume, kept[k].volume);
                CollectionAssert.AreEqual(plain[k].vertices, kept[k].vertices);
                CollectionAssert.AreEqual(plain[k].hull, kept[k].hull);
                CollectionAssert.AreEqual(plain[k].inner, kept[k].inner);
                foreach (int i in plain[k].inner)
                {
                    Assert.AreEqual(plain[k].normals[i], kept[k].normals[i]);
                    Assert.AreEqual(plain[k].uvs[i], kept[k].uvs[i]);
                    Assert.AreEqual(Color.white, kept[k].colours[i], "a broken face is not tinted");
                }
            }
        }

        // Two halves of a biscuit with cream between them, each its own renderer.
        static BreakableObject Biscuit(out Material crust, out Material cream, out Material crumb, out Material creamInside)
        {
            var cube = Primitive(PrimitiveType.Cube);
            crust = Coloured("Crust"); cream = Coloured("Cream"); crumb = Coloured("Crumb"); creamInside = Coloured("Cream inside");
            var top = Shape("Top", cube, new Vector3(0f, 1.2f, 0f), new Vector3(2f, 0.1f, 1f), crust);
            var root = top.transform;
            var middle = Shape("Middle", cube, new Vector3(0f, 1.125f, 0f), Vector3.one, cream);
            middle.transform.localScale = new Vector3(1.8f, 0.05f, 0.9f);
            middle.transform.SetParent(root, true);
            var bottom = Shape("Bottom", cube, new Vector3(0f, 1.05f, 0f), Vector3.one, crust);
            bottom.transform.localScale = new Vector3(2f, 0.1f, 1f);
            bottom.transform.SetParent(root, true);
            top.SetActive(false);   // (woken when it is set up: it is cut ahead as soon as it wakes)
            var b = top.AddComponent<BreakableObject>();
            b.keepSurface = false;   // (what it is cut together with keeps its surface by itself)
            b.pieces = 12; b.holdTogether = false; b.inside = crumb;
            b.breakAgain = 1; b.againMinSize = 0f;
            b.cutTogether.Add(middle.GetComponent<Renderer>());
            b.cutTogether.Add(bottom.GetComponent<Renderer>());
            b.insides = new List<Material> { null, creamInside, null };
            top.SetActive(true);
            return b;
        }

        [Test]
        public void SeveralRenderersAreCutIntoTheSameCells()
        {
            TestScene.Empty();
            var b = Biscuit(out _, out _, out _, out _);
            var pieces = b.Cutting.PreviewCut();
            float volume = pieces.Sum(a => a.volume);
            Assert.AreEqual(2f * 0.1f * 2f + 1.8f * 0.05f * 0.9f, volume, 1e-3f, "all three of them, whole");
            int through = pieces.Count(a => a.layers.Count(l => !l.inside) == 3);
            Debug.Log($"SHAPE biscuit: {pieces.Count} pieces, {through} with all three layers");
            Assert.That(pieces.Count, Is.InRange(8, 20));
            Assert.That(through, Is.GreaterThan(pieces.Count / 3), "one crack runs through all of them");
        }

        [UnityTest]
        public IEnumerator SeveralRenderersBreakAsOneBodyEachWithItsOwnMaterials()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var b = Biscuit(out var crust, out var cream, out var crumb, out var creamInside);
            yield return null;
            var along = b.GetComponentsInChildren<Renderer>();
            b.Break(b.transform.position, Vector3.zero);
            Assert.That(b.IsBroken);
            Assert.That(along.All(r => !r.enabled), "all of it leaves the scene");
            Assert.AreEqual(b.Pieces.Count, b.Pieces.Select(p => p.gameObject).Distinct().Count());
            var worn = new HashSet<Material>();
            foreach (var p in b.Pieces)
            {
                var r = p.GetComponent<MeshRenderer>();
                Assert.AreEqual(p.GetComponent<MeshFilter>().sharedMesh.subMeshCount, r.sharedMaterials.Length);
                worn.UnionWith(r.sharedMaterials);
            }
            CollectionAssert.AreEquivalent(new[] { crust, cream, crumb, creamInside }, worn);
            float before = b.Pieces.Sum(p => p.mass);
            Assert.AreEqual(b.Mass, before, before * 0.02f, "it weighs what all three do");
            // A piece of it breaks again, still in all its materials.
            var piece = b.Pieces.Select(p => p.GetComponent<BreakableObject>()).OrderByDescending(p => p.Volume).First();
            var had = new HashSet<Material>(piece.GetComponent<MeshRenderer>().sharedMaterials);
            float weight = piece.GetComponent<Rigidbody>().mass;
            piece.Break(piece.transform.position, Vector3.zero);
            Assert.That(piece.Pieces.Count, Is.GreaterThan(1));
            Assert.AreEqual(weight, piece.Pieces.Sum(p => p.mass), weight * 0.03f);
            var again = new HashSet<Material>();
            foreach (var p in piece.Pieces) again.UnionWith(p.GetComponent<MeshRenderer>().sharedMaterials);
            Assert.That(again.IsSubsetOf(had) && again.Contains(cream) == had.Contains(cream));
            b.Restore();
            Assert.That(along.All(r => r.enabled), "and comes back");
            // Sliced, both sides keep all three.
            var parts = b.Slice(new Plane(Vector3.right, b.transform.position));
            Assert.AreEqual(2, parts.Count, "a part each side, not one for each renderer");
            foreach (var part in parts) CollectionAssert.IsSubsetOf(new[] { crust, cream, creamInside }, part.GetComponent<MeshRenderer>().sharedMaterials);
            yield return new ExitPlayMode();
        }

        [Test]
        public void EachClosedPartOfAMeshKeepsItsMaterial()
        {
            TestScene.Empty();
            var cube = Primitive(PrimitiveType.Cube);
            var two = new Mesh();
            two.CombineMeshes(new[]
            {
                new CombineInstance { mesh = cube, transform = Matrix4x4.Translate(new Vector3(-0.5f, 0f, 0f)) },
                new CombineInstance { mesh = cube, transform = Matrix4x4.Translate(new Vector3(0.5f, 0f, 0f)) },
            }, false);
            var pieces = CutInTwoMaterials(two, volume: 2f);
            foreach (var (piece, layer, i) in Corners(pieces))
                Assert.That(piece.vertices[i].x * (layer.material == 0 ? 1f : -1f), Is.LessThan(1e-4f), "each side in its own material");
        }

        [Test]
        public void AFaceInAnotherMaterialKeepsIt()
        {
            TestScene.Empty();
            var cube = Primitive(PrimitiveType.Cube);
            var t = cube.triangles; var n = cube.normals;
            var top = new List<int>(); var rest = new List<int>();
            for (int i = 0; i < t.Length; i++) { var side = n[t[i]].y > 0.5f ? top : rest; side.Add(t[i]); }
            cube.subMeshCount = 2;
            cube.SetTriangles(rest, 0); cube.SetTriangles(top, 1);
            var pieces = CutInTwoMaterials(cube, volume: 1f);
            foreach (var (piece, layer, i) in Corners(pieces).Where(c => !c.layer.inside))
                Assert.AreEqual(layer.material == 1, piece.normals[i].y > 0.5f, "only the top is iced");
        }

        /// <summary>A model can be made of quads, or have loose lines in it. It breaks, melts and lies as rubble like any other, and Unity has nothing to complain of.</summary>
        /// <param name="kind">What it has that is not a triangle.</param>
        /// <param name="keepSurface">Whether the pieces keep the mesh's own surface.</param>
        [Test]
        public void AMeshOfQuadsOrWithLinesInItIsLikeAnyOther([Values(MeshTopology.Quads, MeshTopology.Lines)] MeshTopology kind, [Values] bool keepSurface)
        {
            TestScene.Empty();
            var mesh = TestScene.Imported(kind);
            CutInTwoMaterials(mesh, volume: 1f, keepSurface);
            Assert.That(HotMesh.TryMake(Shape("Soft", mesh, Vector3.zero, Vector3.one, null).AddComponent<MeltableObject>(), out var hot));
            hot.Dispose();
            Assert.That(RubbleGeometry.TryGet(mesh, out var drawn));
            RubbleGeometry.Forget(mesh);
            Assert.That(drawn.triangles.Sum(t => t.Length), Is.EqualTo(36), "two triangles on each side");
        }

        // The pieces of a mesh with two sub-meshes, that together are as much as it was.
        static List<MeshSlicer.Part.Arrays> CutInTwoMaterials(Mesh mesh, float volume, bool keepSurface = true)
        {
            var go = Shape("Two", mesh, Vector3.zero, Vector3.one, null);
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { Coloured("One"), Coloured("Other") };
            var b = go.AddComponent<BreakableObject>();
            b.keepSurface = keepSurface; b.pieces = 10;
            var pieces = b.Cutting.PreviewCut();
            Assert.AreEqual(volume, pieces.Sum(a => a.volume), 1e-3f);
            return pieces;
        }

        static IEnumerable<(MeshSlicer.Part.Arrays piece, MeshSlicer.Part.Arrays.Layer layer, int corner)> Corners(List<MeshSlicer.Part.Arrays> pieces) =>
            from piece in pieces from layer in piece.layers from i in layer.triangles select (piece, layer, i);

        // A cake, with a line of icing round its top and pearls on it.
        static BreakableObject Cake(bool keepSurface, out Renderer[] trims)
        {
            var cake = Shape("Cake", Primitive(PrimitiveType.Cylinder), new Vector3(0f, 1f, 0f), new Vector3(1f, 0.25f, 1f), Coloured("Cake"));
            var icing = Shape("Icing", Ring(0.42f, 0.03f), Vector3.zero, Vector3.one, Coloured("Icing"));
            icing.transform.position = new Vector3(0f, 1.26f, 0f);
            icing.transform.SetParent(cake.transform, true);
            icing.AddComponent<BreakableDecoration>();
            var list = new List<Renderer> { icing.GetComponent<Renderer>() };
            var pearl = Primitive(PrimitiveType.Sphere);
            var pearls = Coloured("Pearl");
            for (int i = 0; i < 6; i++)
            {
                var p = Shape("Pearl", pearl, Quaternion.Euler(0f, i * 60f + 10f, 0f) * new Vector3(0.25f, 1.27f, 0f), Vector3.one * 0.05f, pearls);
                p.transform.SetParent(cake.transform, true);
                p.AddComponent<BreakableDecoration>();
                list.Add(p.GetComponent<Renderer>());
            }
            trims = list.ToArray();
            cake.SetActive(false);
            var b = cake.AddComponent<BreakableObject>();
            b.pieces = 12; b.holdTogether = false; b.keepSurface = keepSurface;
            cake.SetActive(true);
            return b;
        }

        // A closed ring lying flat, of tubes round the middle.
        static Mesh Ring(float radius, float tube)
        {
            const int Round = 48, Sides = 8;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < Round; i++)
                for (int k = 0; k < Sides; k++)
                {
                    float a = i * 2f * Mathf.PI / Round, c = k * 2f * Mathf.PI / Sides;
                    float r = radius + tube * Mathf.Cos(c);
                    v.Add(new Vector3(r * Mathf.Cos(a), tube * Mathf.Sin(c), r * Mathf.Sin(a)));
                    int i1 = (i + 1) % Round, k1 = (k + 1) % Sides;
                    t.AddRange(new[] { i * Sides + k, i * Sides + k1, i1 * Sides + k, i1 * Sides + k, i * Sides + k1, i1 * Sides + k1 });
                }
            var mesh = new Mesh();
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static float Area(Mesh mesh, int sub, Matrix4x4 to)
        {
            var v = mesh.vertices; var t = mesh.GetTriangles(sub);
            float area = 0f;
            for (int i = 0; i < t.Length; i += 3)
                area += 0.5f * Vector3.Cross(to.MultiplyPoint3x4(v[t[i + 1]]) - to.MultiplyPoint3x4(v[t[i]]), to.MultiplyPoint3x4(v[t[i + 2]]) - to.MultiplyPoint3x4(v[t[i]])).magnitude;
            return area;
        }

        [UnityTest]
        public IEnumerator DecorationGoesWithThePieceUnderItAndIsCutWhereTheCrackRuns([Values] bool keepSurface)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var b = Cake(keepSurface, out var trims);
            var bare = Object.Instantiate(b.gameObject).GetComponent<BreakableObject>();
            foreach (var d in bare.GetComponentsInChildren<BreakableDecoration>()) Object.DestroyImmediate(d.gameObject);
            bare.transform.position += Vector3.right * 10f;
            var icing = trims[0].sharedMaterial; var pearl = trims[1].sharedMaterial;
            float iced = Area(trims[0].GetComponent<MeshFilter>().sharedMesh, 0, trims[0].transform.localToWorldMatrix);
            yield return null;
            b.Break(b.transform.position, Vector3.zero);
            bare.Break(bare.transform.position, Vector3.zero);
            Assert.That(trims.All(r => !r.enabled), "the decoration leaves with the cake");
            Assert.AreEqual(bare.Pieces.Count, b.Pieces.Count);
            for (int i = 0; i < bare.Pieces.Count; i++) Assert.AreEqual(bare.Pieces[i].mass, b.Pieces[i].mass, 1e-3f, "decoration weighs nothing");
            float shared = 0f; int withIcing = 0, pearls = 0;
            foreach (var p in b.Pieces)
            {
                var mesh = p.GetComponent<MeshFilter>().sharedMesh;
                var worn = p.GetComponent<MeshRenderer>().sharedMaterials;
                Assert.AreEqual(mesh.subMeshCount, worn.Length);
                var hull = p.GetComponent<MeshCollider>().sharedMesh.bounds;
                Assert.That(hull.max.y, Is.LessThan(0.2501f), "it does not collide");
                for (int s = 0; s < worn.Length; s++)
                {
                    if (worn[s] == icing) { shared += Area(mesh, s, Matrix4x4.identity); withIcing++; }
                    if (worn[s] != pearl) continue;
                    pearls += mesh.GetTriangles(s).Length / Primitive(PrimitiveType.Sphere).triangles.Length;
                    // Whole pearls, each over the piece it is on.
                    Assert.AreEqual(0, mesh.GetTriangles(s).Length % Primitive(PrimitiveType.Sphere).triangles.Length);
                }
            }
            Debug.Log($"SHAPE cake: icing on {withIcing} of {b.Pieces.Count} pieces, {shared / iced:0.000} of its area, {pearls} pearls");
            Assert.AreEqual(6, pearls);
            Assert.That(withIcing, Is.GreaterThan(3), "the ring is cut where the cracks run");
            Assert.That(shared / iced, Is.InRange(0.999f, 1.3f), "nothing of it is lost; its cut ends are closed");
            b.Restore();
            Assert.That(trims.All(r => r.enabled));
            yield return new ExitPlayMode();
        }

        // Joints of four pixels in 256: less than a twentieth of a course.
        [Test]
        public void ThinMortarIsFoundInAHeightMap()
        {
            var height = new float[256, 256];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++) height[x, y] = y % 64 < 4 || (x + y / 64 % 2 * 64) % 128 < 4 ? 0.1f : 0.8f;
            var layout = BrickLayout.FromHeight(height, 1f);
            Assert.AreEqual(4, layout.courses.Count);
            Assert.That(layout.courses.All(c => c.joints.Count == 2), "two bricks to a course");
        }

        [Test]
        public void BricksComeApartAlongTheirCourses([Values] bool alongZ, [Values] bool ownLayout)
        {
            TestScene.Empty();
            var wall = Shape("Wall", Primitive(PrimitiveType.Cube), Vector3.zero, alongZ ? new Vector3(0.2f, 1f, 2f) : new Vector3(2f, 1f, 0.2f), Coloured("Brick"));
            var b = wall.AddComponent<BreakableObject>();
            b.ownStyle = true;
            b.style = new FractureStyle { pattern = FracturePattern.Bricks };
            if (ownLayout) b.bricks = BrickLayout.RunningBond(1f, 4, 2);
            var pieces = b.Cutting.PreviewCut();
            float high = ownLayout ? 0.25f : 1f / 14f;
            int most = ownLayout ? 24 : 170;
            Debug.Log($"SHAPE bricks: {pieces.Count}, volume {pieces.Sum(a => a.volume)}");
            Assert.That(pieces.Count, Is.InRange(most / 2, most));
            Assert.AreEqual(0.4f, pieces.Sum(a => a.volume), 1e-3f);
            foreach (var a in pieces)
            {
                float low = a.vertices.Min(p => p.y), top = a.vertices.Max(p => p.y);
                Assert.That(top - low, Is.LessThan(high + 1e-3f), "no brick is taller than its course");
            }
            if (!ownLayout)
            {
                // A wall far too large for a brick apiece still breaks along the same joints, several together.
                wall.transform.localScale = new Vector3(8f, 6f, 0.3f);
                pieces = b.Cutting.PreviewCut();
                Assert.That(pieces.Count, Is.InRange(200, 1200));
            }
        }

        [UnityTest]
        public IEnumerator EveryPiecePartsFromTheMiddleWhateverItWeighs()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var speeds = new List<float[]>();
            foreach (float density in new[] { 100f, 8000f })
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.position = new Vector3(speeds.Count * 20f, 5f, 0f);
                go.SetActive(false);
                var b = go.AddComponent<BreakableObject>();
                b.material = RuptureMaterial.Create("Test", density, 30e6f, 3e6f, 4e6f, 1.5e5f, 2e8f, 1.2e9f, BreakBehaviour.Brittle, null);
                b.pieces = 20; b.holdTogether = false; b.openSpeed = 2f;
                go.SetActive(true);
                yield return null;
                b.Break(go.transform.position, Vector3.zero);
                foreach (var p in b.Pieces)
                    Assert.That(Vector3.Dot(p.linearVelocity, p.worldCenterOfMass - go.transform.position), Is.GreaterThanOrEqualTo(-1e-3f), "outwards");
                speeds.Add(b.Pieces.Select(p => p.linearVelocity.magnitude).ToArray());
            }
            Assert.AreEqual(2f, speeds[0].Max(), 1e-3f, "the farthest at the speed set");
            Assert.That(speeds[0].Count(s => s > 0.2f), Is.GreaterThan(15), "and nearly all of them move");
            for (int i = 0; i < speeds[0].Length; i++) Assert.AreEqual(speeds[0][i], speeds[1][i], 1e-3f, "light or heavy alike");
            yield return new ExitPlayMode();
        }
    }
}
