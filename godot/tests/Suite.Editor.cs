#if TOOLS
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.EditorSide;
using Rupture.Samples;

namespace Rupture.Tests;

/// <content>What the editor works out: the heat before play, the handles of an object, which settings it shows, and pieces saved as a scene.</content>
public partial class Suite
{
    /// <summary>The heat preview shows what the same flame does in play, and says beforehand when it softens.</summary>
    [Test]
    public async Task HeatPreviewShowsWhatPlayDoes()
    {
        const float seconds = 6f;
        Ground();
        foreach (float x in new[] { -1.8f, 1.8f }) Still(new Vector3(x, 0.5f, 0f), new Vector3(0.4f, 1f, 0.6f));
        var beam = Enter(Melting("Beam", new Vector3(4f, 0.16f, 0.3f), ("detail", 20), ("load", 600f)), new Vector3(0f, 1.08f, 0f));
        var flame = new RuptureFlame { Name = "Torch" };
        foreach (var (name, value) in new (string, Variant)[] { ("temperature", 1200f), ("radius", 1.4f) }) flame.Set(name, value);
        Enter(flame, new Vector3(0f, 0.9f, 0f));
        float previewed;
        using (var scene = new HeatScene(this))
        {
            Check(scene.Heaters.Count == 1 && scene.Meltables.Count == 1, $"it knows the flame and the beam: {scene.Heaters.Count}, {scene.Meltables.Count}");
            var says = scene.Describe(flame);
            Check(says.Count == 1 && says[0].StartsWith("Beam, Steel: softens after ", System.StringComparison.Ordinal), $"it says what the flame does: {string.Join(" | ", says)}");
            var (_, one, mesh) = scene.Meltables[0];
            using var melt = EditorSide.Melting.Of(one, mesh);
            for (bool more = true; more;) more = melt.Run(scene.Heaters, seconds, 1.0);
            previewed = melt.Lowest;
        }

        Check(previewed < 0.95f, $"it sags in the preview: {previewed}");
        await Steps((int)(seconds * Engine.PhysicsTicksPerSecond));
        float played = beam.Live.WorldBounds.min.y;
        Check(Mathf.Abs(played - previewed) < 0.06f, $"as much as in play: {previewed} m, {played} m");
    }

    static bool IsShown(RuptureNode one, string setting) => one.GetPropertyList().Any(p => p["name"].AsString() == setting && (p["usage"].AsInt64() & (long)PropertyUsageFlags.Editor) != 0);

    /// <summary>The inspector shows the settings that do something, and no others.</summary>
    [Test]
    public static void OnlySettingsThatMatterAreShown()
    {
        var one = Column();
        Check(IsShown(one, "pieces") && !IsShown(one, "rings") && !IsShown(one, "pattern") && !IsShown(one, "break_region"), "a column as its matter breaks");
        one.Set("own_style", true);
        one.Set("pattern", (int)FracturePattern.Radial);
        Check(IsShown(one, "rings") && IsShown(one, "focus") && !IsShown(one, "pieces") && !IsShown(one, "cell_size"), "a web has rings, and no number of pieces");
        one.Set("pattern", (int)FracturePattern.Hexagon);
        Check(IsShown(one, "cell_size") && IsShown(one, "pieces"), "a honeycomb has cells");
        one.Set("cell_size", 0.1f);
        Check(!IsShown(one, "pieces"), "of a set size: the number of pieces does nothing");
        one.Set("use_break_region", true);
        one.Set("piece_life", 5f);
        Check(IsShown(one, "break_region") && IsShown(one, "piece_end"), "and what another setting switches on");
        one.Free();
    }

    /// <summary>A handle is dragged to where the mouse is.</summary>
    [Test]
    public void HandlesGoWhereTheMouseGoes()
    {
        var one = Enter(Column(), Vector3.Zero);
        foreach (var (name, value) in new (string, Variant)[] { ("focus_strength", 0.5f), ("focus", new Vector3(0f, 1f, 0f)), ("use_break_region", true), ("break_region", new Aabb(-1f, 0f, -1f, 2f, 2f, 2f)) }) one.Set(name, value);
        // (Seen along -z from 5 m away, through a point 0.5 m to the right and 1.5 m up at the object.)
        var eye = new Vector3(0f, 1f, 5f);
        var sight = new Sight(eye, (new Vector3(0.5f, 1.5f, 0f) - eye).Normalized(), Vector3.Forward);
        var focus = new FocusGrip();
        var region = new RegionGrip();
        Check(focus.IsFor(one) && region.IsFor(one) && !new CellGrip().IsFor(one), "the focus and the region have handles, and there are no cells");
        Check(focus.Drag(one, 0, sight).AsVector3().IsEqualApprox(new Vector3(0.5f, 1.5f, 0f)), $"the focus: {focus.Drag(one, 0, sight)}");
        var box = region.Drag(one, 3, sight).AsAabb();     // (its top)
        Near(box.End.Y, 1.5f, "the top of the box");
        Near(box.Position.Y, 0f, "its bottom stays");
        Near(region.Drag(one, 2, new Sight(eye, new Vector3(0f, 0.9f, -1f).Normalized(), Vector3.Forward)).AsAabb().Size.Y, 0.01f, "and is never dragged through its top");
    }

    /// <summary>The pieces saved as a scene stand where the object did, and another object breaks into them.</summary>
    [Test]
    public async Task PiecesSavedAsASceneBreakAgain()
    {
        Ground();
        var one = Enter(Column(), new Vector3(0f, 0f, 3f));
        var scene = PiecesScene.Of(one);
        Check(scene != null, "it can be cut");
        var placed = scene.Instantiate<Node3D>();
        Enter(placed, one.Position);
        var round = default(Aabb);
        foreach (var piece in placed.GetChildren().Cast<MeshInstance3D>()) round = round.Size == Vector3.Zero ? piece.GlobalTransform * piece.GetAabb() : round.Merge(piece.GlobalTransform * piece.GetAabb());
        var whole = (MeshInstance3D)one.GetChild(0);
        var own = whole.GlobalTransform * whole.GetAabb();
        Check((round.Position - own.Position).Length() < 0.03f && (round.End - own.End).Length() < 0.03f, $"the pieces fill what it was: {round}, {own}");
        int pieces = placed.GetChildCount();
        placed.Free();
        one.Free();
        var other = Column();
        other.BrokenVersions.Add(scene);
        Enter(other, Vector3.Zero);
        await UntilCut(other);
        other.Break(new Vector3(0f, 1f, 0f));
        await Steps(2);
        Check(other.LoosePieces == pieces, $"another breaks into them: {other.LoosePieces} of {pieces}");
    }

    /// <summary>A building says how it is doing, and tells what happens to it.</summary>
    [Test]
    public async Task BuildingTellsHowItIsDoing()
    {
        Ground();
        var tower = RuptureSamples.Tower(4);
        tower.BakeParts();
        int began = 0, restored = 0;
        tower.CollapseStarted += () => began++;
        tower.Restored += () => restored++;
        Enter(tower, Vector3.Zero);
        await Steps(3);
        Check(tower.IsReady && tower.StandingShare > 0.99f && tower.Hottest < 30f, "it stands, cold");
        Check(tower.Collapse(1f, 1f, Baked.CollapseOrder.TopDown, 0) > 0, "it is told to come down");
        await Steps(100);
        Check(began == 1 && RuptureBuilding.MovingParts > 0 && tower.StandingShare < 0.9f, $"it does: {began} began, {RuptureBuilding.MovingParts} move, {tower.StandingShare} stands");
        Check(tower.Restore() && restored == 1 && tower.StandingShare > 0.99f, "and is put back");
    }
}
#endif
