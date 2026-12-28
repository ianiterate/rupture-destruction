using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>Cutting meshes into pieces: the pieces fill the mesh exactly, with no gaps and no overlaps.</summary>
    public class FractureTests
    {
        static float Sum(List<MeshSlicer.Part> parts)
        {
            float sum = 0f;
            foreach (var p in parts) sum += MeshSlicer.Volume(p);
            return sum;
        }

        static (MeshSlicer.Part part, Bounds bounds, float volume) Cylinder()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return (MeshSlicer.FromMesh(mesh), mesh.bounds, MeshSlicer.Volume(mesh));
        }

        [Test]
        public void CrowdedPiecesDoNotOverlap()
        {
            var (part, bounds, volume) = Cylinder();
            var s = new FractureSettings { pieces = 60, focusStrength = 0.9f, focusSize = 0.1f, unevenness = 3, minVolume = 1e-7f };
            var parts = Fracture.Run(part, bounds, s);
            Assert.That(parts.Count, Is.GreaterThan(60));
            Assert.That(Sum(parts), Is.EqualTo(volume).Within(volume * 0.01f));
        }

        [Test]
        public void EveryNormalAndTangentOfAPieceIsAUnitDirection()
        {
            // Many small pieces, crowded: some come out as slivers, whose faces have next to no area.
            var (part, bounds, _) = Cylinder();
            foreach (var pattern in new[] { FracturePattern.Voronoi, FracturePattern.Thickness, FracturePattern.Tets })
            {
                var parts = Fracture.Run(part, bounds, new FractureSettings { pattern = pattern, pieces = 400, focusStrength = 0.9f, focusSize = 0.1f, unevenness = 3, minVolume = 1e-9f });
                foreach (var piece in parts)
                {
                    var arrays = piece.ToArrays(Matrix4x4.identity);
                    for (int i = 0; i < arrays.vertices.Length; i++)
                    {
                        Assert.That(arrays.normals[i].magnitude, Is.EqualTo(1f).Within(0.01f), $"{pattern}: a normal");
                        var t = arrays.tangents[i];
                        Assert.That(new Vector3(t.x, t.y, t.z).magnitude, Is.EqualTo(1f).Within(0.01f), $"{pattern}: a tangent");
                    }
                }
            }
        }

        [Test]
        public void ThicknessPiecesFillTheMeshAndAreSmallerWhereItIsThin()
        {
            // A thick block with a thin plate standing on it.
            var block = MeshSlicer.FromMesh(Box(new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 2f)));
            var plate = MeshSlicer.FromMesh(Box(new Vector3(0f, 2f, 0f), new Vector3(2f, 2f, 0.1f)));
            var both = new MeshSlicer.Part();
            for (int t = 0; t < 2; t++) { both.tris[t].AddRange(block.tris[t]); both.tris[t].AddRange(plate.tris[t]); }
            var bounds = new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(2f, 3f, 2f));
            var parts = Fracture.Run(both, bounds, new FractureSettings { pattern = FracturePattern.Thickness, pieces = 40, minVolume = 1e-7f });
            Assert.That(Sum(parts), Is.EqualTo(4.4f).Within(0.05f));
            int inPlate = 0;
            foreach (var p in parts) if (MeshSlicer.Centroid(p).y > 1f) inPlate++;
            // The plate holds a tenth of the volume, but being thin it takes most of the pieces.
            Assert.That(inPlate, Is.GreaterThan(parts.Count / 2));
        }

        [Test]
        public void GlassBreaksInAWebSmallRoundThePointStruck()
        {
            // A pane 2 m by 2 m, 12 mm thick, struck off its middle.
            var pane = MeshSlicer.FromMesh(Box(Vector3.zero, new Vector3(2f, 2f, 0.012f)));
            var bounds = new Bounds(Vector3.zero, new Vector3(2f, 2f, 0.012f));
            var hit = new Vector3(0.4f, 0.3f, 0f);
            var parts = Fracture.Run(pane, bounds, new FractureSettings
            {
                pattern = FracturePattern.Radial, axis = FractureAxis.Z, focus = hit, rings = 6, rays = 14, minVolume = 1e-9f,
            });
            Assert.That(Sum(parts), Is.EqualTo(2f * 2f * 0.012f).Within(0.001f), "the pieces fill the pane");
            Assert.That(parts.Count, Is.GreaterThan(40));
            float near = 0f, far = 0f; int nNear = 0, nFar = 0;
            foreach (var p in parts)
            {
                float v = MeshSlicer.Volume(p), d = Vector3.Distance(MeshSlicer.Centroid(p), hit);
                if (d < 0.3f) { near += v; nNear++; } else if (d > 0.9f) { far += v; nFar++; }
            }
            Assert.That(nNear, Is.GreaterThan(5), "many pieces round the point struck");
            Assert.That(near / nNear, Is.LessThan(far / nFar * 0.25f), "small round the point struck, big shards away from it");
        }

        [Test]
        public void CustomPointsGiveOnePieceRoundEach()
        {
            var pane = MeshSlicer.FromMesh(Box(Vector3.zero, new Vector3(2f, 2f, 0.05f)));
            var bounds = new Bounds(Vector3.zero, new Vector3(2f, 2f, 0.05f));
            var points = new List<Vector3> { new Vector3(-0.5f, 0.6f, 0f), new Vector3(0.6f, 0.2f, 0f), new Vector3(-0.3f, -0.7f, 0f) };
            var parts = Fracture.Run(pane, bounds, new FractureSettings { pattern = FracturePattern.Custom, points = points, minVolume = 1e-7f });
            Assert.That(parts.Count, Is.EqualTo(3));
            Assert.That(Sum(parts), Is.EqualTo(2f * 2f * 0.05f).Within(0.002f));
            foreach (var p in points)
            {
                // The piece whose middle lies nearest each point lies on the point's side of every crack.
                float best = float.MaxValue;
                foreach (var part in parts) best = Mathf.Min(best, Vector3.Distance(MeshSlicer.Centroid(part), p));
                Assert.That(best, Is.LessThan(0.6f));
            }
            // With a cluster round each point: many more, small pieces there.
            var clustered = Fracture.Run(pane, bounds, new FractureSettings { pattern = FracturePattern.Custom, points = points, clusterAmount = 12, clusterRadius = 0.2f, minVolume = 1e-7f });
            Assert.That(clustered.Count, Is.GreaterThan(20));
            Assert.That(Sum(clustered), Is.EqualTo(2f * 2f * 0.05f).Within(0.002f));
        }

        [Test]
        public void HexagonAndVoxelsFillThePart()
        {
            var slab = MeshSlicer.FromMesh(Box(Vector3.zero, new Vector3(2f, 1f, 0.2f)));
            var bounds = new Bounds(Vector3.zero, new Vector3(2f, 1f, 0.2f));
            var hex = Fracture.Run(slab, bounds, new FractureSettings { pattern = FracturePattern.Hexagon, axis = FractureAxis.Z, pieces = 30, minVolume = 1e-7f });
            Assert.That(Sum(hex), Is.EqualTo(0.4f).Within(0.005f));
            Assert.That(hex.Count, Is.InRange(20, 60));
            var cubes = Fracture.Run(slab, bounds, new FractureSettings { pattern = FracturePattern.Voxels, pieces = 50, minVolume = 1e-7f });
            Assert.That(Sum(cubes), Is.EqualTo(0.4f).Within(0.005f));
            Assert.That(cubes.Count, Is.InRange(30, 80));
        }

        [Test]
        public void SeparateIslandsBreakOnTheirOwn()
        {
            // Two blocks a metre apart in one mesh: no piece may hold bits of both.
            var part = MeshSlicer.FromMesh(Box(new Vector3(-1f, 0f, 0f), Vector3.one));
            var other = MeshSlicer.FromMesh(Box(new Vector3(1f, 0f, 0f), Vector3.one));
            for (int t = 0; t < 2; t++) part.tris[t].AddRange(other.tris[t]);
            Assert.That(MeshSlicer.Islands(part).Count, Is.EqualTo(2));
            Assert.That(Fracture.Run(part, new Bounds(Vector3.zero, new Vector3(3f, 1f, 1f)), new FractureSettings { pattern = FracturePattern.Decompose }).Count, Is.EqualTo(2));
            var bounds = new Bounds(Vector3.zero, new Vector3(3f, 1f, 1f));
            var parts = Fracture.Run(part, bounds, new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 12, separateIslands = true, minVolume = 1e-7f });
            Assert.That(Sum(parts), Is.EqualTo(2f).Within(0.01f));
            foreach (var p in parts)
            {
                bool left = false, right = false;
                foreach (var v in p.Outside) { left |= v.x < -0.45f; right |= v.x > 0.45f; }
                foreach (var v in p.Inside) { left |= v.x < -0.45f; right |= v.x > 0.45f; }
                Assert.That(left && right, Is.False);
            }
        }

        [Test]
        public void HollowAndOpenMeshesBreak()
        {
            // Hollow: a 2 m box with a 1 m hole inside (its surface facing in).
            var hollow = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one * 2f));
            var hole = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one));
            for (int i = 0; i + 2 < hole.Outside.Count; i += 3) hollow.Outside.AddRange(new[] { hole.Outside[i], hole.Outside[i + 2], hole.Outside[i + 1] });
            var bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            var parts = Fracture.Run(hollow, bounds, new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 20, separateIslands = false, minVolume = 1e-7f });
            Assert.That(Sum(parts), Is.EqualTo(7f).Within(0.05f));

            // Open: a box missing its top is closed again; a flat sheet is given thickness.
            var cup = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one));
            var top = new MeshSlicer.Part();
            var t = cup.Outside;
            for (int i = 0; i + 2 < t.Count; i += 3)
                if (!(t[i].y > 0.49f && t[i + 1].y > 0.49f && t[i + 2].y > 0.49f)) top.Outside.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
            Assert.That(MeshSlicer.IsOpen(top), Is.True);
            var closed = MeshSlicer.Closed(top, 0.02f);
            Assert.That(MeshSlicer.IsOpen(closed), Is.False);
            Assert.That(Mathf.Abs(MeshSlicer.Volume(closed)), Is.EqualTo(1f).Within(0.01f));

            var sheet = new MeshSlicer.Part();
            sheet.Outside.AddRange(new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(-1, 0, -1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) });
            var solid = MeshSlicer.Closed(sheet, 0.02f);
            Assert.That(Mathf.Abs(MeshSlicer.Volume(solid)), Is.EqualTo(0.08f).Within(0.001f));
            var pieces = Fracture.Run(solid, Fracture.BoundsOf(solid), new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 10, minVolume = 1e-8f });
            Assert.That(Sum(pieces), Is.EqualTo(0.08f).Within(0.002f));
        }

        [Test]
        public void ClustersJoinPiecesIntoFewerSolids()
        {
            var block = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one));
            var bounds = new Bounds(Vector3.zero, Vector3.one);
            var s = new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 60, minVolume = 1e-7f };
            int innerBefore = 0;
            foreach (var p in Fracture.Run(block, bounds, s)) innerBefore += p.Inside.Count;
            s.clusters = 5;
            var chunks = Fracture.Run(block, bounds, s);
            Assert.That(chunks.Count, Is.EqualTo(5));
            Assert.That(Sum(chunks), Is.EqualTo(1f).Within(0.005f));
            int innerAfter = 0;
            foreach (var p in chunks) innerAfter += p.Inside.Count;
            Assert.That(innerAfter, Is.LessThan(innerBefore / 2), "the faces joined pieces share are dropped");

            // Filters: the pieces deep inside left out, and the small ones.
            s.clusters = 0;
            var all = Fracture.Run(block, bounds, s);
            s.dropInside = true;
            var shell = Fracture.Run(block, bounds, s);
            Assert.That(shell.Count, Is.LessThan(all.Count));
            Assert.That(shell.TrueForAll(p => p.Outside.Count > 0), Is.True);
        }

        [Test]
        public void SlicesCutAlongThePlanesPlaced()
        {
            var block = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one));
            var planes = new List<Plane> { new Plane(Vector3.up, new Vector3(0f, 0.2f, 0f)), new Plane(new Vector3(1f, 0.3f, 0f).normalized, Vector3.zero) };
            var parts = Fracture.Run(block, new Bounds(Vector3.zero, Vector3.one), new FractureSettings { pattern = FracturePattern.Slices, slices = planes, minVolume = 1e-7f });
            Assert.That(parts.Count, Is.EqualTo(4));
            Assert.That(Sum(parts), Is.EqualTo(1f).Within(0.005f));
        }

        [Test]
        public void ReviewFixesHold()
        {
            // A web keeps its small inner rings all round a strike point off the middle.
            var pane = MeshSlicer.FromMesh(Box(Vector3.zero, new Vector3(2f, 2f, 0.012f)));
            var paneBounds = new Bounds(Vector3.zero, new Vector3(2f, 2f, 0.012f));
            var hit = new Vector3(-0.4f, 0.3f, 0f);
            var web = Fracture.Run(pane, paneBounds, new FractureSettings { pattern = FracturePattern.Radial, axis = FractureAxis.Z, rings = 6, rays = 12, focus = hit, minVolume = 1e-9f });
            int left = 0, right = 0;
            foreach (var p in web)
            {
                Vector3 c = MeshSlicer.Centroid(p);
                if (Vector3.Distance(c, hit) > 0.3f) continue;
                if (c.x > hit.x) right++; else left++;
            }
            Assert.That(right, Is.GreaterThan(4), "small pieces on the side facing the middle");
            Assert.That(left, Is.GreaterThan(4));

            // Three rays still cover the whole pane.
            for (int seed = 1; seed <= 8; seed++)
            {
                var three = Fracture.Run(pane, paneBounds, new FractureSettings { pattern = FracturePattern.Radial, axis = FractureAxis.Z, rings = 2, rays = 3, randomRays = 1f, seed = seed, minVolume = 1e-9f });
                Assert.That(Sum(three), Is.EqualTo(2f * 2f * 0.012f).Within(0.0005f), $"seed {seed}");
            }

            // A closed mesh with two materials is not open.
            var two = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one));
            var t = two.Outside;
            for (int i = t.Count - 3; i >= 0; i -= 3)
                if (t[i].y > 0.49f && t[i + 1].y > 0.49f && t[i + 2].y > 0.49f)
                {
                    two.Inside.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
                    t.RemoveRange(i, 3);
                }
            Assert.That(two.Inside.Count, Is.EqualTo(6));
            Assert.That(MeshSlicer.IsOpen(two), Is.False);

            // A hollow mesh stays hollow with separate islands on.
            var hollow = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one * 2f));
            var hole = MeshSlicer.FromMesh(Box(Vector3.zero, Vector3.one));
            for (int i = 0; i + 2 < hole.Outside.Count; i += 3) hollow.Outside.AddRange(new[] { hole.Outside[i], hole.Outside[i + 2], hole.Outside[i + 1] });
            var parts = Fracture.Run(hollow, new Bounds(Vector3.zero, Vector3.one * 2f), new FractureSettings { pattern = FracturePattern.Voronoi, pieces = 20, separateIslands = true, minVolume = 1e-7f });
            Assert.That(Sum(parts), Is.EqualTo(7f).Within(0.05f));

            // Slices cut small separate parts too; Custom leaves a part with no point whole.
            var pair = MeshSlicer.FromMesh(Box(new Vector3(-1f, 0f, 0f), Vector3.one));
            var small = MeshSlicer.FromMesh(Box(new Vector3(1f, 0f, 0f), Vector3.one * 0.3f));
            pair.Outside.AddRange(small.Outside);
            var pairBounds = new Bounds(Vector3.zero, new Vector3(3f, 1f, 1f));
            var sliced = Fracture.Run(pair, pairBounds, new FractureSettings { pattern = FracturePattern.Slices, pieces = 4, separateIslands = true, islandSize = 0f, slices = new List<Plane> { new Plane(Vector3.up, Vector3.zero) }, minVolume = 1e-7f });
            Assert.That(sliced.Count, Is.EqualTo(4));
            var custom = Fracture.Run(pair, pairBounds, new FractureSettings { pattern = FracturePattern.Custom, pieces = 24, separateIslands = true, islandSize = 0f, points = new List<Vector3> { new Vector3(-1.2f, 0f, 0f), new Vector3(-0.8f, 0.2f, 0f) }, minVolume = 1e-7f });
            Assert.That(custom.Count, Is.EqualTo(3));
        }

        static Mesh Box(Vector3 centre, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var src = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            var verts = src.vertices;
            for (int i = 0; i < verts.Length; i++) verts[i] = centre + Vector3.Scale(verts[i], size);
            return new Mesh { vertices = verts, triangles = src.triangles };
        }

        [Test]
        public void PiecesThatMeetOnlyAlongAnEdgeAreNotLinked()
        {
            // A 2 x 2 m slab cut in four: each quarter shares a 1 x 0.2 m face with two others, and only an edge with the one across.
            var slab = MeshSlicer.Box(Vector3.zero, new Vector3(2f, 0.2f, 2f));
            Assert.That(MeshSlicer.Slice(slab, new Plane(Vector3.right, Vector3.zero), out var east, out var west));
            var quarters = new List<MeshSlicer.Part>();
            foreach (var half in new[] { east, west })
            {
                Assert.That(MeshSlicer.Slice(half, new Plane(Vector3.forward, Vector3.zero), out var north, out var south));
                quarters.Add(north); quarters.Add(south);
            }
            var links = Fracture.Links(quarters);
            Assert.AreEqual(4, links.Count, "four shared faces, and no link across the middle");
            foreach (var (a, b, area, centroid) in links)
            {
                Assert.AreEqual(0.2f, area, 1e-3f, $"{a}-{b} share a face of 1 x 0.2 m");
                Assert.AreEqual(0.5f, Mathf.Max(Mathf.Abs(centroid.x), Mathf.Abs(centroid.z)), 1e-3f, "the link sits in the middle of the shared face");
            }
        }

        [Test]
        public void PiecesThatOverlapByHalfAreLinkedByHalfAFace()
        {
            // Two courses of a wall, the upper one shifted by half a block as in a running bond.
            var wall = MeshSlicer.Box(Vector3.zero, new Vector3(2f, 2f, 0.2f));
            Assert.That(MeshSlicer.Slice(wall, new Plane(Vector3.up, Vector3.zero), out var upper, out var lower));
            Assert.That(MeshSlicer.Slice(upper, new Plane(Vector3.right, new Vector3(0.5f, 0f, 0f)), out var upperRight, out var upperLeft));
            Assert.That(MeshSlicer.Slice(lower, new Plane(Vector3.right, new Vector3(-0.5f, 0f, 0f)), out var lowerRight, out var lowerLeft));
            var parts = new List<MeshSlicer.Part> { upperLeft, upperRight, lowerLeft, lowerRight };
            float Area(int a, int b) => Fracture.Links(parts).Find(l => (l.a == a && l.b == b) || (l.a == b && l.b == a)).area;
            Assert.AreEqual(0.5f * 0.2f, Area(0, 2), 1e-3f, "upper left (1.5 m) over lower left (0.5 m): 0.5 m in common");
            Assert.AreEqual(1.0f * 0.2f, Area(0, 3), 1e-3f, "upper left over lower right: 1 m in common");
            Assert.AreEqual(0f, Area(1, 2), 1e-3f, "upper right and lower left do not meet");
            Assert.AreEqual(0.5f * 0.2f, Area(1, 3), 1e-3f, "upper right (0.5 m) over lower right: 0.5 m in common");
        }
    }
}
