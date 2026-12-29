using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;
using static Rupture.Baked.PieceState;

namespace Rupture.Tests
{
    /// <summary>A loose piece that is struck again breaks into the smaller pieces it was cut into at the bake, and one of those into crumbs (BakedBuilding.rubbleBreaks).</summary>
    public class SmallerPiecesTests : BakingTests
    {
        static BakedStructure Tower(bool rubbleBreaks, int storeys = 2)
        {
            var tower = SampleTower.Create(Vector3.zero, storeys);
            tower.GetComponent<BakedBuilding>().rubbleBreaks = rubbleBreaks;
            return Bake(tower);
        }

        [Test]
        public void EachPieceIsCutOnceMore()
        {
            var without = Tower(false);
            int plain = without.shapes.Sum(s => s.pieceMesh.vertexCount), pieces = without.pieceCount;
            Assert.That(without.HasSmallerPieces, Is.False, "off, there is nothing more in it");
            Assert.That(without.CountWithSmaller, Is.EqualTo(pieces));
            var baked = Tower(true);
            int smaller = 0, corners = 0, uncut = 0;
            foreach (var shape in baked.shapes)
            {
                var behaviour = baked.physical[shape.physical].behaviour;
                if (behaviour is BreakBehaviour.Glass or BreakBehaviour.Ductile) Assert.That(shape.smaller, Is.Empty, $"{behaviour} is not cut again");
                if (shape.smaller.Length == 0) continue;
                Assert.That(shape.firstSmaller, Has.Length.EqualTo(shape.pieces.Length + 1));
                Assert.That(shape.firstSmaller[^1], Is.EqualTo(shape.smaller.Length));
                smaller += shape.smaller.Length;
                corners += shape.smallerMesh.vertexCount;
                for (int k = 0; k < shape.pieces.Length; k++)
                {
                    int first = shape.firstSmaller[k], end = shape.firstSmaller[k + 1];
                    if (first == end) { uncut++; continue; }
                    Assert.That(end - first, Is.InRange(2, 8), "a piece goes into a few");
                    float volume = shape.smaller.Skip(first).Take(end - first).Sum(p => p.volume);
                    Assert.That(volume, Is.EqualTo(shape.pieces[k].volume).Within(shape.pieces[k].volume * 0.02f), "which are all of it");
                }
            }

            Debug.Log($"SHAPE smaller pieces: {baked.shapes.Sum(s => s.pieces.Length)} pieces of {plain} corners, {smaller} smaller ones of {corners}, {uncut} pieces are not cut again; {baked.CountWithSmaller} in all of {baked.pieceCount}");
            Assert.That(smaller, Is.GreaterThan(0));
            Assert.That(baked.pieceCount, Is.EqualTo(pieces), "the pieces themselves are the same");
            Assert.That(baked.shapes.Sum(s => s.pieceMesh.vertexCount), Is.EqualTo(plain));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator APieceGoesIntoSmallerOnesAndThoseToCrumbs([Values(true, false)] bool on)
        {
            TestScene.WithGround();
            Tower(true);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            building.rubbleBreaks = on;
            var pieces = building.pieces;
            building.Break(new Vector3(-3f, 1.5f, 0f), 2f, Vector3.left * 6f);
            yield return TestScene.Frames(150);
            var lone = building.bodies.all.First(b => b.active && b.elements.Count == 0 && b.pieces.Count == 1 && IsCut(pieces, PartShapes.Only(b.pieces)));
            int g = PartShapes.Only(lone.pieces);
            var (first, end) = pieces.SmallerOf(g);
            Strike(lone);
            if (!on)
            {
                Assert.That(pieces.state[g], Is.EqualTo(lone.id), "off, a blow only pushes it");
                Assert.That(Enumerable.Range(first, end - first).All(s => pieces.state[s] == Gone));
                yield return new ExitPlayMode();
                yield break;
            }

            Assert.That(pieces.state[g], Is.EqualTo(Gone), "it is in pieces");
            var bodies = Enumerable.Range(first, end - first).Where(s => pieces.state[s] >= 0).ToList();
            Debug.Log($"SHAPE smaller pieces: one of {pieces.mass[g]:0} kg went into {string.Join(", ", bodies.Select(s => $"{pieces.mass[s]:0}"))} kg");
            Assert.That(bodies.Count, Is.GreaterThan(1), "of which most have a body of their own");
            Assert.That(bodies.Sum(s => pieces.mass[s]), Is.GreaterThan(pieces.mass[g] * 0.8f));
            Assert.That(bodies.Sum(s => building.bodies.all[pieces.state[s]].rb.mass), Is.LessThan(pieces.mass[g] * 1.02f), "and nothing weighs twice");
            var small = building.bodies.all[pieces.state[bodies[0]]];
            Strike(small);
            Assert.That(pieces.state[bodies[0]], Is.EqualTo(small.id), "what has only just come loose is not broken again");
            yield return TestScene.Frames(120);
            Strike(small);
            Assert.That(pieces.state[bodies[0]], Is.EqualTo(Gone), "and later it goes to crumbs");
            yield return TestScene.Frames(120);
            building.Restore();
            Assert.That(building.StandingShare, Is.EqualTo(1f));
            Assert.That(Enumerable.Range(first, end - first).All(s => pieces.state[s] == Gone), "put back, no smaller piece is left");
            yield return new ExitPlayMode();
        }

        static bool IsCut(BuildingPieces pieces, int g)
        {
            var (first, end) = pieces.SmallerOf(g);
            return end > first;
        }

        static void Strike(BakedBody body)
        {
            var ball = new GameObject("Striker") { transform = { position = body.Centre + Vector3.up * 5f } }.AddComponent<Rigidbody>();
            ball.mass = 500f;
            ball.linearVelocity = Vector3.down * 15f;
            body.StruckBy(ball, body.Centre, Vector3.up, 15f, 0.3f);
            Object.Destroy(ball.gameObject);
        }
    }
}
