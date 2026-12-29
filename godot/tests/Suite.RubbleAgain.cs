using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Baked;
using Rupture.Samples;
using static Rupture.Baked.PieceState;

namespace Rupture.Tests;

/// <content>Rubble that breaks again: merged rubble is loose parts where it is struck, and a loose piece goes into smaller ones, then crumbs.</content>
public partial class Suite
{
    RuptureBuilding StandToBreakAgain(int storeys = 4)
    {
        Ground();
        var tower = RuptureSamples.Tower(storeys);
        tower.Set("rubble_breaks", true);
        return Stand(tower);
    }

    async Task Clocked(RuptureBuilding building, float seconds)
    {
        float until = building.Live.Clock + seconds - 0.01f;
        while (building.Live.Clock < until) await Steps(1);
    }

    async Task BringDownAndMerge(RuptureBuilding building)
    {
        building.Break(new Vector3(-3f, 1.5f, 0f), 3.5f, Vector3.Right * 4f);
        building.Collapse(1f, 1f);
        await Clocked(building, 16f);
    }

    static int LooseOnes(RuptureBuilding of) => of.Live.bodies.all.Count(b => b.active);

    /// <summary>A blow brings back what it reaches, breaks it, and leaves the rest of the rubble merged.</summary>
    [Test]
    public async Task RubbleBreaksWhereItIsStruck()
    {
        Check(!new BakedBuilding().rubbleBreaks, "off by default");
        var tower = StandToBreakAgain();
        await Steps(3);
        await BringDownAndMerge(tower);
        var memory = tower.Live.memory;
        int merged = memory.Count, triangles = RubbleField.Triangles, broke = 0, most = 0;
        Check(merged > 60, $"most of it is merged: {merged}, {LooseOnes(tower)} loose, {triangles} triangles");
        var heap = memory.Heaps.OrderByDescending(h => h.Count).First();
        var top = heap.Boxes.OrderByDescending(b => b.max.y).First().center;
        var far = memory.Heaps.Where(h => !h.IsReached(top, 5f)).ToList();
        tower.Broke += (count, _) => broke += count;
        var way = new Vector3(0.3f, -1f, 0f).Normalized();
        Ball(top.G - way * 8f, way * 30f, 2000f);
        for (int i = 0; i < 60; i++) { await Steps(1); most = Mathf.Max(most, LooseOnes(tower)); }
        int left = far.Count(memory.Heaps.Contains);
        GD.Print($"rubble again: {merged} merged, struck: {memory.Count} merged, {most} loose at most, {broke} broke, {left} of {far.Count} heaps far off left alone, {triangles} and then {RubbleField.Triangles} triangles");
        Check(broke > 0, "the blow broke something");
        Check(!memory.Heaps.Contains(heap), "the heap that was struck is loose parts");
        Check(left > far.Count * 0.85f, $"the rubble further off was left alone: {left} of {far.Count}");
        Check(RubbleField.Triangles < triangles, "what came loose is not drawn as rubble any more");
        await Clocked(tower, 12f);
        Check(LooseOnes(tower) < most, $"what lies still again is merged again: {LooseOnes(tower)} of {most}");
        tower.Restore();
        Check(memory.Count == 0 && tower.StandingShare > 0.9999f, "put back, it remembers nothing");
    }

    /// <summary>The bottom of the heap is taken away, a bite at a time: what lay on it comes down.</summary>
    [Test]
    public async Task WhatLiesOnTopComesDown()
    {
        var tower = StandToBreakAgain(6);
        await Steps(3);
        await BringDownAndMerge(tower);
        var memory = tower.Live.memory;
        var top = memory.Heaps.SelectMany(h => h.Boxes).OrderByDescending(b => b.max.y).First();
        float was = top.max.y;
        Check(was > 1.5f, $"there is a heap: {was} m");
        for (int bite = 0; bite < 6; bite++)
        {
            tower.Remove(new Vector3(top.center.x, 0.4f, top.center.z), 2.5f);
            await Clocked(tower, 0.5f);
        }

        await Clocked(tower, 8f);
        var boxes = memory.Heaps.SelectMany(h => h.Boxes).Concat(tower.Live.bodies.all.Where(b => b.active).Select(BuildingBodies.BoxRound));
        float now = boxes.Where(b => b.min.x < top.center.x && b.max.x > top.center.x && b.min.z < top.center.z && b.max.z > top.center.z).Select(b => b.max.y).DefaultIfEmpty(0f).Max();
        GD.Print($"rubble on top: highest at {was:0.00} m, then {now:0.00} m");
        Check(now < was - 0.5f, $"the top has come down: {was} m, and now {now} m");
    }

    /// <summary>Crumbs that lie on something that begins to move fall to what is below it; those beside it and far above it stay.</summary>
    [Test]
    public async Task CrumbsFallWithWhatTheyLayOn()
    {
        Ground();
        await Steps(2);
        var stuff = UnityEngine.Material.Of(new StandardMaterial3D());
        AddChild(new RuptureSmallDebris());
        var under = Shelf(new Vector3(0.7f, 1.5f, 0f));
        Shelf(new Vector3(0.7f, 1.5f, 6f));
        Shelf(new Vector3(0.7f, 4.5f, 0f));
        await Steps(2);
        foreach (var at in new UnityEngine.Vector3[] { new(0f, 2.5f, 0f), new(0f, 2.5f, 6f), new(0f, 5.5f, 0f) })
            for (int i = 0; i < 8; i++) RuptureDebris.Emit(at + UnityEngine.Vector3.right * (i * 0.2f), UnityEngine.Quaternion.identity, UnityEngine.Vector3.one * 0.1f, UnityEngine.Vector3.zero, UnityEngine.Vector3.zero, stuff);
        await Steps(40);
        under.Free();
        RuptureDebris.LetGo([new(new UnityEngine.Vector3(0.7f, 1.5f, 0f), new UnityEngine.Vector3(2f, 1f, 1f)), new(new UnityEngine.Vector3(20f, 1.5f, 0f), UnityEngine.Vector3.one)]);
        await Steps(120);
        var lie = new List<(UnityEngine.Vector3 at, UnityEngine.Vector3 speed)>();
        RuptureDebris.Instance.Look(lie);
        Check(lie.Count(c => c.at.y < 0.3f && c.at.z < 3f) == 8, $"what lay on it is on the ground: {lie.Count(c => c.at.y < 0.3f)}");
        Check(lie.Count(c => Mathf.Abs(c.at.y - 2f) < 0.1f && c.at.z > 5f) == 8, "what lay beside it stays");
        Check(lie.Count(c => Mathf.Abs(c.at.y - 5f) < 0.1f) == 8, "and so does what lay far over it");
    }

    StaticBody3D Shelf(Vector3 at)
    {
        var shelf = new StaticBody3D { Position = at };
        shelf.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2f, 1f, 1f) } });
        AddChild(shelf);
        return shelf;
    }

    /// <summary>The same blows on the rubble end in the same place in every round.</summary>
    [Test]
    public async Task RubbleThatBreaksEndsTheSame()
    {
        var tower = StandToBreakAgain();
        AddChild(new RuptureRepeat());
        await Steps(3);
        var sums = new List<uint>();
        for (int round = 0; round < 3; round++)
        {
            RuptureBuilding.RestoreAll();
            await Steps(10 + (3 * round));
            await BringDownAndMerge(tower);
            var dice = new System.Random(7);
            for (int blow = 0; blow < 10; blow++)
            {
                var at = new Vector3((float)(dice.NextDouble() - 0.5) * 14f, 0.6f, (float)(dice.NextDouble() - 0.5) * 14f);
                var way = new Vector3((float)(dice.NextDouble() - 0.5), -0.4f, (float)(dice.NextDouble() - 0.5)).Normalized();
                var ball = Ball(at - way * 8f, way * 30f, 2000f);
                await Clocked(tower, 0.4f);
                ball.QueueFree();
            }

            await Clocked(tower, 6f);
            uint sum = 2166136261;
            foreach (var body in tower.Live.bodies.all)
            {
                if (!body.active) continue;
                var at = body.transform.position;
                foreach (float f in new[] { at.x, at.y, at.z }) sum = (sum ^ (uint)System.BitConverter.SingleToInt32Bits(f)) * 16777619;
            }

            GD.Print($"rubble again, round {round + 1}: {tower.Live.memory.Count} merged, {LooseOnes(tower)} loose, {sum:x8}");
            sums.Add(sum);
        }

        Check(sums.Distinct().Count() == 1, $"every round ends the same: {string.Join(", ", sums)}");
    }

    /// <summary>A loose piece goes into the smaller ones it was cut into at the bake, also after the bake was saved and read again, and one of those to crumbs.</summary>
    [Test]
    public async Task ALoosePieceGoesIntoSmallerOnes()
    {
        var tower = StandToBreakAgain(2);
        await Steps(3);
        var (live, pieces) = (tower.Live, tower.Live.pieces);
        Check(live.structure.HasSmallerPieces, "smaller pieces are baked, and read");
        tower.Break(new Vector3(-3f, 1.5f, 0f), 2f, Vector3.Left * 6f);
        await Clocked(tower, 3f);
        var lone = live.bodies.all.First(b => b.active && b.elements.Count == 0 && b.pieces.Count == 1 && pieces.SmallerOf(PartShapes.Only(b.pieces)).end > 0);
        int g = PartShapes.Only(lone.pieces);
        var (first, end) = pieces.SmallerOf(g);
        live.rubbleBreaks = false;
        Hit(lone);
        Check(pieces.state[g] == lone.id, "off, a blow only pushes it");
        live.rubbleBreaks = true;
        Hit(lone);
        var bodies = Enumerable.Range(first, end - first).Where(s => pieces.state[s] >= 0).ToList();
        Check(pieces.state[g] == Gone && bodies.Count > 1, $"it is in pieces: {bodies.Count} of {end - first}");
        var small = live.bodies.all[pieces.state[bodies[0]]];
        Hit(small);
        Check(pieces.state[bodies[0]] == small.id, "what has only just come loose is not broken again");
        await Clocked(tower, 2f);
        Hit(small);
        Check(pieces.state[bodies[0]] == Gone, "and later it goes to crumbs");
    }

    static void Hit(BakedBody body)
    {
        var ball = new UnityEngine.GameObject("Striker").AddComponent<UnityEngine.Rigidbody>();
        ball.mass = 500f;
        ball.linearVelocity = UnityEngine.Vector3.down * 15f;
        body.StruckBy(ball, body.Centre, UnityEngine.Vector3.up, 15f, 0.3f);
        UnityEngine.Object.Destroy(ball.gameObject);
    }
}
