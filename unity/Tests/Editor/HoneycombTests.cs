using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The Hexagon pattern with cells of a set size and place, and what a blow on one of them frees.</summary>
    public class HoneycombTests
    {
        const float Side = 0.36f;
        const float Cell = 2.598076f * Side * Side;   // m2
        static readonly Vector3 Slab = new(3f, 2.8f, 0.55f);

        static MeshSlicer.Part Box(Vector3 centre, Vector3 size) => MeshSlicer.Box(centre, size);

        static FractureSettings Honeycomb(Vector3 offset = default) => new()
        {
            pattern = FracturePattern.Hexagon, axis = FractureAxis.Z, cellSize = Side, offset = offset, jitter = 0f, minVolume = 1e-7f,
        };

        // How far a point is from the nearest corner of a honeycomb with the middle of a cell here, across Z.
        static float FromCorner(Vector3 p, Vector3 middle)
        {
            float dx = Side * Mathf.Sqrt(3f), dy = Side * 1.5f, best = float.MaxValue;
            for (int r = -8; r <= 8; r++)
                for (int c = -8; c <= 8; c++)
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (k + 0.5f) * Mathf.PI / 3f;
                        var corner = new Vector2(middle.x + (c + (r & 1) * 0.5f) * dx + Side * Mathf.Cos(a), middle.y + r * dy + Side * Mathf.Sin(a));
                        best = Mathf.Min(best, Vector2.Distance(p, corner));
                    }
            return best;
        }

        [Test]
        public void EveryCornerLiesOnTheHoneycombAndNoPieceIsASliver()
        {
            foreach (var (centre, offset) in new[] { (Vector3.zero, Vector3.zero), (Vector3.zero, new Vector3(0.1f, -0.23f, 5f)), (new Vector3(0.4f, 1.4f, 0.1f), Vector3.zero) })
            {
                // (Wherever the bounds are, the middle of a cell lies on the pivot, moved by the offset.)
                var pieces = Fracture.Run(Box(centre, Slab), new Bounds(centre, Slab), Honeycomb(offset));
                Assert.That(pieces.Sum(MeshSlicer.Volume), Is.EqualTo(Slab.x * Slab.y * Slab.z).Within(0.002f), "they fill the slab");
                Assert.That(pieces.Min(MeshSlicer.Volume), Is.GreaterThan(Cell * Slab.z * 0.1f), "none is a sliver");
                Assert.That(pieces.Max(MeshSlicer.Volume), Is.LessThan(Cell * Slab.z * 1.25f), "nor much more than a cell");
                Assert.That(pieces.Count(p => Mathf.Abs(MeshSlicer.Volume(p) - Cell * Slab.z) < 1e-4f), Is.GreaterThan(8), "the inner cells are whole");
                foreach (var v in pieces.SelectMany(p => p.Inside))
                {
                    Vector3 from = v - centre;
                    bool edge = Mathf.Abs(from.x) > Slab.x * 0.5f - 1e-3f || Mathf.Abs(from.y) > Slab.y * 0.5f - 1e-3f;
                    if (!edge) Assert.That(FromCorner(v, offset), Is.LessThan(1e-3f), $"a corner at {v}");
                }
            }
        }

        [Test]
        public void SliversStayWhenAskedAndPiecesDoNothingWithACellSize()
        {
            var settings = Honeycomb(new Vector3(0.3f, 0.02f, 0f));
            int joined = Fracture.Run(Box(Vector3.zero, Slab), new Bounds(Vector3.zero, Slab), settings).Count;
            settings.pieces = 400;
            Assert.That(Fracture.Run(Box(Vector3.zero, Slab), new Bounds(Vector3.zero, Slab), settings).Count, Is.EqualTo(joined));
            settings.joinBelow = 0f;
            var all = Fracture.Run(Box(Vector3.zero, Slab), new Bounds(Vector3.zero, Slab), settings);
            Assert.That(all.Count, Is.GreaterThan(joined));
            Assert.That(all.Min(MeshSlicer.Volume), Is.LessThan(Cell * Slab.z * 0.1f));
            // Not alike: no cell in its place, and still all of the slab.
            settings.jitter = 1f; settings.joinBelow = 0.1f;
            var uneven = Fracture.Run(Box(Vector3.zero, Slab), new Bounds(Vector3.zero, Slab), settings);
            Assert.That(uneven.Sum(MeshSlicer.Volume), Is.EqualTo(Slab.x * Slab.y * Slab.z).Within(0.002f));
            Assert.That(uneven.SelectMany(p => p.Inside).Max(v => FromCorner(v, settings.offset)), Is.GreaterThan(0.05f));
        }

        [Test]
        public void ThinWallsAndSeparatePartsKeepTheirPieces()
        {
            // A ring of four thin walls: every piece of it is small beside a whole cell, and none is a sliver of the ring.
            var ring = new MeshSlicer.Part();
            foreach (var (centre, size) in new[] { (new Vector3(-1.5f, 0f, 0f), new Vector3(0.02f, 3f, 1f)), (new Vector3(1.5f, 0f, 0f), new Vector3(0.02f, 3f, 1f)) })
                for (int t = 0; t < 2; t++) ring.tris[t].AddRange(Box(centre, size).tris[t]);
            foreach (bool apart in new[] { false, true })
            {
                var settings = Honeycomb();
                settings.separateIslands = apart;
                var pieces = Fracture.Run(ring, Fracture.BoundsOf(ring), settings);
                Assert.That(pieces.Count, Is.InRange(8, 30), $"islands {apart}");
                Assert.That(pieces.Sum(MeshSlicer.Volume), Is.EqualTo(0.12f).Within(1e-3f));
            }
        }

        [Test]
        public void ASavedCutOfAnotherPatternDoesNotKnowOfCells()
        {
            Assert.That(JsonUtility.ToJson(new FractureSettings()), Does.Not.Contain("cellSize").And.Not.Contain("joinBelow"));
        }

        static BreakableObject SlabObject(FractureStyle style, int pieces = 25)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.SetActive(false);
            go.transform.position = new Vector3(0f, 5f, 0f);
            go.transform.localScale = Slab;
            var b = go.AddComponent<BreakableObject>();
            b.ownStyle = true; b.style = style; b.pieces = pieces; b.seed = 1;
            go.SetActive(true);
            return b;
        }

        [UnityTest]
        public IEnumerator ABlowWithTheCostOfACellFreesThatCell()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var set = new FractureStyle { pattern = FracturePattern.Hexagon, axis = FractureAxis.Z, cellSize = Side, jitter = 0f };
            // As it was met: cells by number, in their old places, with their slivers.
            var old = new FractureStyle { pattern = FracturePattern.Hexagon, axis = FractureAxis.Z, joinBelow = 0f };
            foreach (var style in new[] { set, old })
            {
                var slab = SlabObject(style);
                slab.toughness = 0.004f;
                yield return new WaitUntil(() => slab.IsReady);
                var cells = slab.Cutting.CutToSave().arrays;
                for (int i = 0; i < cells.Count; i++)
                {
                    float cost = slab.Material.shatterEnergy * slab.toughness * cells[i].volume;
                    Vector3 middle = slab.transform.position + cells[i].Centre + Vector3.back * (Slab.z * 0.5f);
                    Assert.That(slab.Strike(middle, Vector3.zero, cost), $"cell {i}");
                    Assert.That(slab.Pieces.Count, Is.EqualTo(1), $"cell {i}: it and no other");
                    Assert.That(Vector3.Distance(slab.Pieces[0].GetComponent<Renderer>().bounds.center, slab.transform.position + cells[i].Centre), Is.LessThan(1e-3f), $"cell {i}");
                    slab.Restore();
                }
                Object.Destroy(slab.gameObject);
                yield return null;
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABlowThatIsTooWeakLeavesItWholeAndToughnessCountsTheSameEverywhere()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var honeycomb = new FractureStyle { pattern = FracturePattern.Hexagon, axis = FractureAxis.Z, cellSize = Side, jitter = 0f };
            var freed = new List<int>();
            foreach (float toughness in new[] { 1f, 0.01f, 0.0001f })
            {
                var slab = SlabObject(honeycomb);
                slab.toughness = toughness;
                yield return TestScene.Seconds(1f);
                Vector3 front = slab.transform.position + Vector3.back * (Slab.z * 0.5f);
                Assert.That(slab.Strike(front, Vector3.zero, slab.BreakEnergy * 0.001f), Is.False);
                Assert.That(slab.IsBroken, Is.False, "too weak a blow leaves it as it was");
                Assert.That(slab.Strike(front, Vector3.zero, slab.BreakEnergy * 0.2f), $"toughness {toughness}");
                freed.Add(slab.Pieces.Count);
                slab.Restore();   // (or what came loose would lie where the next one stands)
                Object.Destroy(slab.gameObject);
                yield return null;
            }
            Assert.That(freed[0], Is.GreaterThan(2));
            Assert.That(freed, Is.All.EqualTo(freed[0]), "a fifth of what breaks it frees as much, however tough it is");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator CellsBreakAgainAndTwoSolidsShareTheHoneycomb()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var slab = SlabObject(new FractureStyle { pattern = FracturePattern.Hexagon, axis = FractureAxis.Z, cellSize = Side, jitter = 0f });
            slab.gameObject.SetActive(false);
            slab.breakAgain = 1; slab.holdTogether = false;
            // A layer of icing on its front, broken along with it.
            var icing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            icing.transform.SetParent(slab.transform, false);
            icing.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            icing.transform.localScale = new Vector3(1f, 1f, 0.1f);
            slab.cutTogether.Add(icing.GetComponent<Renderer>());
            slab.CutAgain();
            slab.gameObject.SetActive(true);
            yield return TestScene.Seconds(1f);
            var cut = slab.Cutting.CutToSave().arrays;
            Assert.That(cut.Sum(a => a.volume), Is.EqualTo(Slab.x * Slab.y * Slab.z * 1.1f).Within(0.01f));
            Assert.That(cut.Min(a => a.volume), Is.GreaterThan(Cell * Slab.z * 1.1f * 0.099f), "no slivers of the two together");
            slab.Break(slab.transform.position, Vector3.zero);
            Assert.That(slab.Pieces.Count, Is.EqualTo(cut.Count));
            var cell = slab.Pieces[0].GetComponent<BreakableObject>();
            cell.Break(cell.transform.position, Vector3.zero);
            Assert.That(cell.Pieces.Count, Is.GreaterThan(2), "a cell breaks again, though it is just one cell large");
            yield return new ExitPlayMode();
        }
    }
}
