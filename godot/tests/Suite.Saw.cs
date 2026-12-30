using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>What a saw does to a building: it goes through its pieces, and does not take them out.</content>
public partial class Suite
{
    // A wall of 6 by 3 m, and a saw as wide as asked, 5 cm thick.
    RuptureBuilding SawnWall()
    {
        var made = new RuptureBuilding { Name = "Wall" };
        Part(made, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 0.25f), "brick");
        return Stand(made);
    }

    RuptureSaw LevelSaw(float wide)
    {
        var saw = new RuptureSaw { Size = new Vector3(wide, 0.03f, 1f), Position = new Vector3(0f, 20f, 0f) };
        saw.Set("plane_axis", (int)BladeAxis.Y);
        saw.Set("kerf_width", 0.05f);
        AddChild(saw);
        return saw;
    }

    bool SeesThrough(float high, float x = 0f)
    {
        var ray = PhysicsRayQueryParameters3D.Create(new Vector3(x, high, 2f), new Vector3(x, high, -2f));
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    /// <summary>A blade leaves a slot as wide as its kerf in a wall: nothing beside it goes, and nothing falls.</summary>
    [Test]
    public async Task SawLeavesASlotInAWall()
    {
        Ground();
        var wall = SawnWall();
        var saw = LevelSaw(1.5f);
        await Steps(3);
        Check(!SeesThrough(1.7f), "the wall is there");
        int pieces = wall.Live.StandingPieces;
        saw.Position = new Vector3(0f, 1.7f, 0f);
        Check(saw.Cut(wall), "it cuts");
        await Steps(60);
        Check(SeesThrough(1.7f), "there is a slot");
        foreach (float beside in new[] { 1.6f, 1.65f, 1.75f, 1.8f }) Check(!SeesThrough(beside), $"and nothing but that: it is open at {beside} m");
        Check(!SeesThrough(1.7f, 2.5f), "and no farther than the blade goes");
        Check(wall.Live.StandingPieces == pieces, $"no piece is lost: {wall.Live.StandingPieces} of {pieces}");
        Check(wall.StandingShare > 0.97f, $"nor much of its weight: {wall.StandingShare}");
        saw.Position = new Vector3(0f, 20f, 0f);
        wall.Restore();
        await Steps(3);
        Check(!SeesThrough(1.7f), "restored, it is whole");
    }

    /// <summary>A blade that goes right through the columns under a floor lets it down by the width of its kerf, and it stands there.</summary>
    [Test]
    public async Task SawnRightThroughItComesDownByTheKerf()
    {
        Ground();
        var frame = Stand(Frame(1));
        var saw = LevelSaw(6f);
        saw.Size = new Vector3(6f, 0.03f, 6f);
        await Steps(3);
        saw.Position = new Vector3(0f, 1.2f, 0f);
        Check(saw.Cut(frame), "it cuts");
        saw.Position = new Vector3(0f, 20f, 0f);
        await Steps(150);
        var ray = PhysicsRayQueryParameters3D.Create(new Vector3(0f, 9f, 0f), new Vector3(0f, 0.05f, 0f));
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        float top = hit.Count == 0 ? 0f : ((Vector3)hit["position"]).Y;
        Check(top is > 3.05f and < 3.19f, $"its roof, at 3.2 m before, is at {top} m");
        Check(frame.StandingShare < 0.5f, $"what is above the cut does not stand on the ground: {frame.StandingShare}");
    }

    /// <summary>Asked to, a blade takes out every piece it touches, as wide as they are.</summary>
    [Test]
    public async Task SawTakesWholePiecesIfAsked()
    {
        Ground();
        var wall = SawnWall();
        var saw = LevelSaw(1.5f);
        saw.Set("whole_pieces", true);
        await Steps(3);
        int pieces = wall.Live.StandingPieces;
        saw.Position = new Vector3(0f, 1.7f, 0f);
        Check(saw.Cut(wall), "it cuts");
        await Steps(3);
        Check(wall.Live.StandingPieces < pieces, $"pieces are gone: {wall.Live.StandingPieces} of {pieces}");
        Check(wall.StandingShare < 0.97f, $"a real gap: {wall.StandingShare}");
    }

    /// <summary>A blade that stays in its own cut does not shave what lies beside it, and cuts again once it is turned.</summary>
    [Test]
    public async Task SawDoesNotCutTwiceInItsOwnSlot()
    {
        Ground();
        var column = Enter(Column(), Vector3.Zero);
        var saw = LevelSaw(2f);
        await Steps(3);
        saw.Position = new Vector3(0f, 1.4f, 0f);
        for (int i = 0; i < 60; i++) { saw.Position += Vector3.Right * 0.005f; await Steps(1); }
        await Until(() => column.IsBroken, "it is cut");
        Check(column.LoosePieces == 2, $"one cut, two parts: {column.LoosePieces}");
        Check(saw.Cuts == 1, $"it leaves its own cut alone: {saw.Cuts}");
        saw.Rotation = new Vector3(0f, 0f, 0.9f);
        await Until(() => saw.Cuts > 1, "turned, it cuts on");
    }
}
