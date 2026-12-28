using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Every piece of a falling building is in one place: it stands, it rides one part, or it is gone. And what is whole has all its joints.</summary>
    public class PiecePlacesTests : BakingTests
    {
        const int Steps = 400;

        // What does not hang together in what a building knows of its pieces. None: null.
        static string Fault(BakedBuilding building)
        {
            var (structure, pieces) = (building.structure, building.pieces);
            var rides = new Dictionary<int, int>();   // piece: the part that carries it
            foreach (var part in building.bodies.all.Where(part => part && part.active))
            {
                foreach (int m in part.elements)
                {
                    if (pieces.elementState[m] != part.id) return $"{Name(building, m)} rides part {part.id} whole and is noted at {pieces.elementState[m]}";
                    var (first, end) = structure.PiecesOf(m);
                    for (int g = first; g < end; g++) if (!rides.TryAdd(g, part.id)) return $"piece {g} of {Name(building, m)} rides parts {rides[g]} and {part.id}";
                }

                foreach (int g in part.pieces) if (!rides.TryAdd(g, part.id)) return $"piece {g} of {Name(building, pieces.elementOf[g])} rides parts {rides[g]} and {part.id}";
            }

            for (int g = 0; g < pieces.state.Length; g++)
            {
                int at = pieces.state[g], on = rides.TryGetValue(g, out int part) ? part : Mathf.Min(at, -1);
                if (at != on) return $"piece {g} of {Name(building, pieces.elementOf[g])} rides part {on} and is noted at {at}";
            }

            int stand = pieces.state.Count(at => at == PieceState.Standing);
            return stand == building.StandingPieces ? Torn(building) : $"{stand} pieces stand and {building.StandingPieces} are counted";
        }

        // An element that is noted whole and has a broken joint inside. None: null.
        static string Torn(BakedBuilding building)
        {
            var (pieces, links) = (building.pieces, building.links);
            for (int i = 0; i < links.broken.Length; i++)
            {
                int m = pieces.elementOf[links.a[i]];
                if (links.broken[i] && pieces.elementOf[links.b[i]] == m && pieces.elementState[m] != PieceState.ElementBroken) return $"{Name(building, m)} is whole and has a broken joint inside";
            }

            return null;
        }

        static string Name(BakedBuilding building, int element) => building.structure.elements[element].name;

        /// <summary>
        /// A storey that gives way lets go of what is above it, and leaves what has come off already as it is. So no part falls with
        /// half a column that another part carries too.
        /// </summary>
        /// <param name="giveWayTime">How long a storey takes to give way, s.</param>
        [UnityTest]
        public IEnumerator APieceIsInOnePlaceInEveryStep([Values(0.5f, 0f)] float giveWayTime)
        {
            TestScene.WithGround();
            var tower = SampleTower.Create(Vector3.zero, 6);
            var player = tower.GetComponent<BakedBuilding>();
            player.strain = true;
            player.safety = 1.6f;
            player.tippingMargin = 0.4f;
            player.giveWayTime = giveWayTime;
            Bake(tower);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 30; i++) yield return null;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = new Vector3(-16f, 5f, 2.2f);
            ball.transform.localScale = Vector3.one * 2.5f;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 12000f;
            ball.AddComponent<RuptureProjectile>();
            body.linearVelocity = Vector3.right * 40f;
            int all = building.StandingPieces;
            for (int step = 0; step < Steps; step++)
            {
                yield return null;
                Assert.That(Fault(building), Is.Null, $"step {step}");
            }

            Assert.That(building.StandingPieces, Is.LessThan(all / 2), "it came down");
            building.Restore();
            yield return null;
            Assert.That(Fault(building), Is.Null, "whole again");
            Assert.That(building.StandingPieces, Is.EqualTo(all));
            Time.captureDeltaTime = 0f;
            yield return new ExitPlayMode();
        }

        /// <summary>A kerb that has come off a deck keeps its joints when the deck snaps under it.</summary>
        [UnityTest]
        public IEnumerator WhatHasComeOffADeckStaysWholeWhenTheDeckSnaps()
        {
            TestScene.WithGround();
            var bridge = new GameObject("Bridge");
            foreach (float x in new[] { -7.5f, 0f, 7.5f }) TestScene.Part(bridge, $"Pier {x:0}", new Vector3(x, 2f, 0f), new Vector3(1f, 4f, 3f));
            TestScene.Part(bridge, "Deck", new Vector3(0f, 4.2f, 0f), new Vector3(16f, 0.4f, 3f));
            TestScene.Part(bridge, "Kerb", new Vector3(0f, 4.55f, 1.2f), new Vector3(8f, 0.3f, 0.3f));
            var player = Bake(bridge);
            player.strain = player.bending = true;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 30; i++) yield return null;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            var (pieces, links) = (building.pieces, building.links);
            int kerb = System.Array.FindIndex(building.structure.elements, e => e.name == "Kerb");
            for (int i = 0; i < links.broken.Length; i++)
                if (pieces.elementOf[links.a[i]] == kerb != (pieces.elementOf[links.b[i]] == kerb)) building.connectivity.CutJoint(i);
            pieces.supportDirty = true;
            yield return null;
            Assert.That(pieces.elementState[kerb], Is.GreaterThanOrEqualTo(0), "the kerb lies on the deck, loose and in one piece");
            int snaps = 0;
            building.Snapped += (_, _) => snaps++;
            building.Remove(new Vector3(0f, 1.8f, 0f), 1.9f);
            for (int step = 0; step < Steps; step++)
            {
                yield return null;
                Assert.That(Fault(building), Is.Null, $"step {step}");
            }

            Assert.That(snaps, Is.GreaterThan(0), "the deck snapped");
            Time.captureDeltaTime = 0f;
            yield return new ExitPlayMode();
        }
    }
}
