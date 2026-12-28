using Godot;

namespace Rupture.Showcase;

/// <summary>A wheel of the dozer: a tyre with a coarse tread, and its rim with a ring of bolts.</summary>
static class TruckWheel
{
    const float Wide = 0.52f;       // m
    const int Lugs = 22;

    static readonly Material rubber = HallLooks.Plain(new Color("151618"), 0.9f), rim = HallLooks.Painted(Look.Orange, 0.45f);

    /// <summary>Makes one, rolling round its X axis.</summary>
    /// <param name="radius">m.</param>
    /// <param name="left">Whether its outside is at +X.</param>
    internal static Node3D Make(float radius, bool left)
    {
        // (Turned shapes stand upright, so it is laid on its side.)
        var made = new Node3D { Rotation = new Vector3(0f, 0f, (left ? -1f : 1f) * Mathf.Pi / 2f) };
        float tread = radius * 0.93f, bead = radius * 0.54f;
        made.AddChild(Stock.Turned(
        [
            new(-Wide * 0.44f, bead, 0f), new(-Wide * 0.5f, bead * 1.12f, 0f), new(-Wide * 0.52f, radius * 0.76f, 0f), new(-Wide * 0.47f, radius * 0.88f, 0f), new(-Wide * 0.38f, tread, 0f), new(0f, tread * 1.01f, 0f),
            new(Wide * 0.38f, tread, 0f), new(Wide * 0.47f, radius * 0.88f, 0f), new(Wide * 0.52f, radius * 0.76f, 0f), new(Wide * 0.5f, bead * 1.12f, 0f), new(Wide * 0.44f, bead, 0f),
        ], rubber, 56));
        made.AddChild(Stock.Turned(
        [
            new(-Wide * 0.4f, 0f, 0f), new(-Wide * 0.4f, bead, 0f), new(Wide * 0.46f, bead, 0f), new(Wide * 0.49f, bead * 0.97f, 0f), new(Wide * 0.49f, bead * 0.9f, 0f), new(Wide * 0.4f, bead * 0.86f, 0f),
            new(Wide * 0.14f, bead * 0.74f, 0f), new(Wide * 0.14f, bead * 0.46f, 0f), new(Wide * 0.3f, bead * 0.4f, 0f), new(Wide * 0.32f, bead * 0.36f, 0f), new(Wide * 0.32f, 0f, 0f),
        ], rim, 48));
        SoftMesh lugs = new(rubber), bolts = new(ToolLooks.Steel);
        for (int i = 0; i < Lugs * 2; i++)
        {
            float side = i % 2 * 2 - 1;
            var turn = new Basis(Vector3.Up, i * Mathf.Pi / Lugs);
            // (Slanted, those of the one side between those of the other.)
            lugs.Block(new Transform3D(turn * new Basis(Vector3.Back, side * 0.55f), turn * new Vector3(0f, side * Wide * 0.24f, 0f) + turn * new Vector3(0f, 0f, radius * 0.955f)), new Vector3(0.062f, Wide * 0.56f, radius * 0.1f), 0.012f);
        }

        for (int i = 0; i < 10; i++)
        {
            var turn = new Basis(Vector3.Up, i * Mathf.Tau / 10f);
            bolts.Block(new Transform3D(turn, turn * new Vector3(0f, Wide * 0.155f, bead * 0.6f)), new Vector3(0.036f, 0.035f, 0.036f), 0.01f);
        }

        lugs.Finish(made);
        bolts.Finish(made);
        return made;
    }
}
