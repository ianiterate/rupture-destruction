using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// Where the hall is open: over the bay of the buildings its roof is slid aside, and behind it the great gate is up. Daylight comes in there, and
/// one sees the yard, and the town behind it.
/// </summary>
sealed class Gate
{
    /// <summary>The bay it is at, from 0.</summary>
    internal const int Bay = 6;

    /// <summary>The gate's ends, along X, and how high it is, m.</summary>
    internal const float From = 57.5f, To = 81.5f, High = 19.6f;

    /// <summary>Where the light comes from.</summary>
    internal static readonly Vector3 Sun = new Vector3(-0.42f, 0.66f, 0.62f).Normalized();

    // The opening in the roof; the yard, which ends at a wall; how far off the town is drawn, m.
    const float Left = 38f, Right = 82f, Front = 24f, Back = -32f, YardWest = 20f, YardEast = 131f, YardEnd = -57f, Off = 240f;

    readonly Hall hall;
    readonly HallMesh blocks, steel, orange, worn, wall, bare;

    /// <summary>Initializes a new instance of the <see cref="Gate"/> class.</summary>
    internal Gate(Hall hall, HallMesh blocks, HallMesh steel, HallMesh orange, HallMesh worn, HallMesh wall, HallMesh bare)
        => (this.hall, this.blocks, this.steel, this.orange, this.worn, this.wall, this.bare) = (hall, blocks, steel, orange, worn, wall, bare);

    /// <summary>Is the roof open here?</summary>
    internal static bool IsOpen(float x, float z) => x is > Left and < Right && z is > Back and < Front;

    /// <summary>The parts of the roof that are there: their middles, and their sizes along X and Z.</summary>
    internal static IEnumerable<(Vector2 At, Vector2 Size)> Roof()
    {
        const float end = Hall.Deep / 2f;
        foreach (var (west, east, from, to) in new[] { (Hall.West, Left, -end, end), (Right, Hall.Far, -end, end), (Left, Right, Front, end), (Left, Right, -end, Back) })
            yield return (new Vector2((west + east) / 2f, (from + to) / 2f), new Vector2(east - west, to - from));
    }

    /// <summary>The stretches of a rafter along the hall that lie under the roof.</summary>
    /// <param name="z">Where it runs.</param>
    internal static (float From, float To)[] Rails(float z) => z is > Back and < Front ? [(Hall.West, Left), (Right, Hall.Far)] : [(Hall.West, Hall.Far)];

    /// <summary>Puts all of it up.</summary>
    internal void Place()
    {
        Rafters();
        Kerb();
        Frame();
        Yard();
        Kept();
        Shade();
        Town();
        Breeze();
    }

    // The steel in the opening. It casts no shadow: it would lie across the house as heavy bars.
    void Rafters()
    {
        for (float z = -Hall.Deep / 2f + 4f; z < Hall.Deep / 2f; z += 8.5f)
            if (z is > Back and < Front) bare.Beam(new Vector3(Left, Hall.High, z), new Vector3(Right, Hall.High, z), 0.2f, 0.3f);
    }

    // What closes the edge of the opening in the roof.
    void Kerb()
    {
        const float at = Hall.High + 0.35f;
        foreach (float z in new[] { Front, Back }) orange.Box(new Vector3((Left + Right) / 2f, at, z), new Vector3(Right - Left + 0.3f, 0.7f, 0.3f));
        foreach (float x in new[] { Left, Right }) orange.Box(new Vector3(x, at, (Front + Back) / 2f), new Vector3(0.3f, 0.7f, Front - Back));
    }

    // The gate's frame, and its leaf, rolled up under the beam.
    void Frame()
    {
        const float z = -Hall.Deep / 2f, middle = (From + To) / 2f, wide = To - From;
        foreach (float x in new[] { From, To })
        {
            steel.Beam(new Vector3(x, 0f, z + 0.5f), new Vector3(x, Hall.High, z + 0.5f), 0.7f, 1f);
            blocks.Box(new Vector3(x, 0.55f, z + 0.6f), new Vector3(1.1f, 1.1f, 1.4f));
            for (int i = 0; i < 7; i++) OneOf(i).Box(new Vector3(x, 1.4f + i * 0.6f, z + 0.5f), new Vector3(0.74f, 0.6f, 1.04f));
        }

        orange.Box(new Vector3(middle, High + 0.35f, z + 0.3f), new Vector3(wide, 0.7f, 0.9f));
        for (int i = 0; i < 4; i++) worn.Box(new Vector3(middle, High - 0.2f - i * 0.36f, z - 0.12f), new Vector3(wide - 0.6f, 0.32f, 0.12f));
        hall.Say("07", new Transform3D(Basis.Identity, new Vector3(From + 4.2f, High + 2.9f, z + 0.32f)), 2.9f, Look.Ink);
        hall.Say("BUILDINGS", new Transform3D(Basis.Identity, new Vector3(From + 7.4f, High + 2.9f, z + 0.32f)), 1.9f, Look.Orange, true);
    }

    // Stripes: orange and dark in turns.
    HallMesh OneOf(int stripe) => stripe % 2 == 0 ? orange : steel;

    // Slabs of concrete before the gate, gravel beside them, and the wall round it.
    void Yard()
    {
        const float start = -Hall.Deep / 2f - 0.2f, middle = (YardWest + YardEast) / 2f, wide = YardEast - YardWest;
        HallMesh slabs = new(Stock.Hall.Floor), gravel = new(Stock.Hall.Gravel);
        for (float x = From - 6f; x < To + 6f; x += 6f)
            for (float z = start; z > YardEnd + 1f; z -= 4.6f) slabs.Box(new Vector3(x + 3f, -0.06f, z - 2.3f), new Vector3(5.96f, 0.12f, 4.56f));
        gravel.Box(new Vector3(middle, -0.12f, (start + YardEnd) / 2f), new Vector3(wide, 0.12f, start - YardEnd));
        foreach (var one in new[] { slabs, gravel }) one.Finish(hall, false);
        for (float x = YardWest; x < YardEast; x += 4f)
        {
            wall.Box(new Vector3(x + 2f, 1.3f, YardEnd), new Vector3(3.94f, 2.6f, 0.25f));
            blocks.Box(new Vector3(x + 2f, 2.68f, YardEnd), new Vector3(3.98f, 0.16f, 0.42f));
        }

        hall.Solid(new Vector3(middle, 4f, YardEnd - 1f), new Vector3(wide, 8f, 2f));
    }

    // What is kept in the yard, and a lamp at each side.
    void Kept()
    {
        var size = HallProps.Container;
        foreach (var (paint, x, level, z, turn) in new[] { (new Color("2f4a5c"), 53.5f, 0, -53.4f, 1f), (Look.Orange, 54.1f, 1, -53.4f, -0.5f), (new Color("5b6b4a"), 86.4f, 0, -53.2f, -2f), (Look.Cream, 47f, 0, -53.6f, 0f) })
            HallProps.Put(hall, ContainerMesh.Make(size, HallLooks.Painted(paint, 0.55f)), new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(turn)), new Vector3(x, level * size.Y, z)));
        foreach (float x in new[] { From - 4f, To + 4f })
        {
            blocks.Box(new Vector3(x, 0.4f, -47f), new Vector3(0.9f, 0.8f, 0.9f));
            steel.Box(new Vector3(x, 5.4f, -47f), new Vector3(0.2f, 10f, 0.2f)).Box(new Vector3(x, 10.4f, -46.2f), new Vector3(0.5f, 0.16f, 1.8f));
        }

        foreach (float x in new[] { 66f, 70.4f, 74.8f })
        {
            blocks.Box(new Vector3(x, 0.62f, -51f), new Vector3(2.7f, 0.56f, 0.45f)).Box(new Vector3(x, 0.17f, -51f), new Vector3(2.7f, 0.34f, 0.8f));
            orange.Box(new Vector3(x, 0.66f, -51f), new Vector3(1.3f, 0.2f, 0.47f));
        }
    }

    // The hall is drawn without shadows where they would only crawl. These boxes are seen by the sun alone.
    void Shade()
    {
        const float end = Hall.Deep / 2f, high = Hall.High;
        foreach (var (at, size) in Roof()) Box(new Vector3(at.X, high + 0.6f, at.Y), new Vector3(size.X, 0.3f, size.Y));
        Box(new Vector3((Hall.West + Hall.Far) / 2f, high / 2f, end + 0.5f), new Vector3(Hall.Far - Hall.West, high + 1f, 0.3f));
        Box(new Vector3(Hall.West - 0.5f, high / 2f, 0f), new Vector3(0.3f, high + 1f, Hall.Deep));

        void Box(Vector3 at, Vector3 size) => hall.AddChild(new MeshInstance3D
        {
            Mesh = new Godot.BoxMesh { Size = size },
            Position = at,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
            GIMode = GeometryInstance3D.GIModeEnum.Disabled,
        });
    }

    // A picture on a wide bow behind the yard: from 60 degrees left to 60 right, from 3 below the horizon to 23 over it.
    void Town()
    {
        const int parts = 24;
        const float middle = (From + To) / 2f, eye = 6f;
        using var made = new SurfaceTool();
        made.Begin(Mesh.PrimitiveType.TriangleStrip);
        for (int i = 0; i <= parts; i++)
        {
            float share = i / (float)parts, turn = Mathf.DegToRad(Mathf.Lerp(-60f, 60f, share));
            var foot = new Vector3(middle + Mathf.Sin(turn) * Off, eye, -Mathf.Cos(turn) * Off);
            foreach (var (up, degrees) in new[] { (1f, -3f), (0f, 23f) })
            {
                made.SetUV(new Vector2(share, up));
                made.AddVertex(foot + Vector3.Up * (Off * Mathf.Tan(Mathf.DegToRad(degrees))));
            }
        }

        made.SetMaterial(HallLooks.Town());
        hall.AddChild(new MeshInstance3D { Mesh = made.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled });
    }

    // Specks of dust that drift in the sun under the opening, and the air outside, heard near the gate.
    void Breeze()
    {
        const float middle = (From + To) / 2f;
        Color none = new(1f, 0.93f, 0.8f, 0f), some = new(1f, 0.93f, 0.8f, 0.5f);
        hall.AddChild(new GpuParticles3D
        {
            Position = new Vector3(middle, 9f, -6f),
            Amount = 160,
            Lifetime = 14f,
            Preprocess = 14f,
            VisibilityAabb = new Aabb(new Vector3(-14f, -10f, -15f), new Vector3(28f, 20f, 30f)),
            DrawPass1 = Puffs.Quad(1f, true),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
                EmissionBoxExtents = new Vector3(12f, 8f, 13f),
                Spread = 180f,
                Gravity = Vector3.Zero,
                InitialVelocityMin = 0.05f,
                InitialVelocityMax = 0.2f,
                ScaleMin = 0.02f,
                ScaleMax = 0.05f,
                ColorRamp = Puffs.Over(none, some, some, none),
            },
        });
        hall.AddChild(new Hum("wind", 0.1f) { Position = new Vector3(middle, 8f, -Hall.Deep / 2f), Strength = 1f, Fade = 2f });
    }
}
