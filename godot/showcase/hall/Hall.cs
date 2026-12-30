using Godot;

namespace Rupture.Showcase;

/// <summary>
/// The testing hall: a bay for a chapter each, along both long walls, an aisle between them, and a crane over it all. Behind the door in
/// its east end is the shooting range. Nothing of it breaks. It is put up as the demo starts.
/// </summary>
public partial class Hall : Node3D
{
    /// <summary>The hall's ends, along X, and its size, m.</summary>
    internal const float West = -84f, East = 84f, Deep = 76f, High = 25f;

    /// <summary>The far end of the shooting range, which begins where the hall ends, m.</summary>
    internal const float Far = 132f;

    /// <summary>The door between them, m.</summary>
    internal const float DoorWide = 12f, DoorHigh = 9f;

    /// <summary>A bay's size, m.</summary>
    internal const float BayWide = 18f, BayDeep = 20f;

    /// <summary>How many bays there are.</summary>
    internal const int Bays = 2 * Along;

    const int Along = 7;        // bays a wall

    const float Wide = Far - West, Middle = (Far + West) / 2f;
    const float Pitch = 23f, Row = 19f, LowWall = 5f, Frame = 12f;

    readonly HallLooks looks = new();
    HallMesh floor, wall, sheet, steel, orange, roof, lamps, blocks, cream, worn, bare;

    /// <summary>Where a bay is: its middle on the floor, turned so that its front (+Z) faces the aisle.</summary>
    /// <param name="bay">Which, from 0; the first ones stand along the back wall from left to right, the others across from them.</param>
    internal static Transform3D Bay(int bay)
    {
        bool across = bay >= Along;
        float along = (bay % Along - (Along - 1) / 2f) * Pitch;
        return across ? new Transform3D(new Basis(Vector3.Up, Mathf.Pi), new Vector3(-along, 0f, Row)) : new Transform3D(Basis.Identity, new Vector3(along, 0f, -Row));
    }

    /// <summary>The middle of the shooting range, turned so that its front faces the door.</summary>
    internal static Transform3D Range => new(new Basis(Vector3.Up, -Mathf.Pi / 2f), new Vector3((East + Far) / 2f, 0f, 0f));

    /// <summary>Where a chapter is played. (The last bay is a store; the chapter after those in the bays has the range.)</summary>
    /// <param name="chapter">Which, from 0.</param>
    internal static Transform3D Of(int chapter) => chapter < Bays - 1 ? Bay(chapter) : Range;

    /// <summary>The room a place is in: the hall, or the range behind it.</summary>
    /// <param name="x">Where along the hall.</param>
    internal static (float West, float East) Room(float x) => x < East ? (West, East) : (East, Far);

    /// <inheritdoc />
    public override void _Ready()
    {
        (floor, wall, sheet, steel, orange) = (new(looks.Floor), new(looks.Wall), new(looks.Sheet), new(looks.Steel), new(looks.Orange));
        (roof, lamps, blocks, cream, worn, bare) = (new(looks.Roof), new(looks.Lamp), new(looks.Block), new(looks.Cream), new(looks.Worn), new(looks.Steel));
        Shell();
        Bones();
        Lamps();
        Crane();
        for (int i = 0; i < Bays; i++) Mark(i);
        var props = new HallProps(this, blocks, steel, orange, worn, cream);
        props.Place();
        new RangeHall(this, props, blocks, orange, cream).Place();
        new Gate(this, blocks, steel, orange, worn, wall, bare).Place();
        foreach (var one in new[] { wall, steel, orange, blocks, worn }) one.Finish(this);
        // (The shadows of ribs 9 cm deep would only crawl.)
        foreach (var one in new[] { floor, roof, sheet, lamps, cream, bare }) one.Finish(this, false);
    }

    void Shell()
    {
        floor.Box(new Vector3(Middle, -0.05f, 0f), new Vector3(Wide, 0.1f, Deep));
        Solid(new Vector3(Middle, -1f, 0f), new Vector3(Wide + 40f, 2f, Deep + 40f));
        foreach (var (at, size) in Gate.Roof()) roof.Box(new Vector3(at.X, High + 0.1f, at.Y), new Vector3(size.X, 0.2f, size.Y));
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (var (from, to, low) in Stretches(side < 0f)) Long(from, to, low, side);
        }

        Across(West, -1f, false);
        Across(East, 1f, true);
        Across(Far, 1f, false);
        Solid(new Vector3(West - 1f, High / 2f, 0f), new Vector3(2f, High, Deep + 4f));
        Solid(new Vector3(Far + 1f, High / 2f, 0f), new Vector3(2f, High, Deep + 4f));
        foreach (var (from, to, low) in Beside(true)) Solid(new Vector3(East, (low + High) / 2f, (from + to) / 2f), new Vector3(0.4f, High - low, to - from));
    }

    // The stretches of a wall along the hall, and how high up each begins. The one behind the first row of bays has the gate.
    static (float From, float To, float Low)[] Stretches(bool gate) => gate ? [(West, Gate.From, 0f), (Gate.From, Gate.To, Gate.High), (Gate.To, Far, 0f)] : [(West, Far, 0f)];

    void Long(float from, float to, float low, float side)
    {
        float z = side * Deep / 2f, middle = (from + to) / 2f, wide = to - from, foot = Mathf.Max(low, LowWall), rest = High - foot;
        sheet.Box(new Vector3(middle, foot + rest / 2f, z + side * 0.1f), new Vector3(wide, rest, 0.2f));
        // (The sheet is corrugated: a rib each 0.6 m.)
        for (float at = from + 0.3f; at < to; at += 0.6f) sheet.Box(new Vector3(at, foot + rest / 2f + 0.15f, z - side * 0.04f), new Vector3(0.22f, rest - 0.3f, 0.09f));
        Solid(new Vector3(middle, (low + High) / 2f, z + side), new Vector3(wide, High - low, 2f));
        if (low > 0f) return;
        wall.Box(new Vector3(middle, LowWall / 2f, z), new Vector3(wide, LowWall, 0.4f));
        orange.Box(new Vector3(middle, LowWall + 0.1f, z - side * 0.2f), new Vector3(wide, 0.3f, 0.12f));
    }

    // A wall from side to side. The one with the door in it is seen from both sides.
    void Across(float x, float side, bool door)
    {
        Part(wall, x, 0.4f, 0f, LowWall);
        Part(sheet, x + side * 0.1f, 0.2f, LowWall, High);
        Face(-side, false);
        if (door) Face(side, true);

        void Part(HallMesh of, float at, float thick, float low, float high)
        {
            foreach (var (from, to, foot) in Beside(door))
            {
                float least = Mathf.Max(low, foot);
                if (high > least) of.Box(new Vector3(at, (least + high) / 2f, (from + to) / 2f), new Vector3(thick, high - least, to - from));
            }
        }

        // (On its outside the sheet lies farther out than the wall.)
        void Face(float face, bool outside)
        {
            Part(orange, x + face * 0.2f, 0.12f, LowWall - 0.05f, LowWall + 0.25f);
            float ribs = x + face * (outside ? 0.24f : 0.04f);
            for (float at = -Deep / 2f + 0.3f; at < Deep / 2f; at += 0.6f)
            {
                float low = door && Mathf.Abs(at) < DoorWide / 2f ? DoorHigh : LowWall + 0.3f;
                sheet.Box(new Vector3(ribs, (low + High) / 2f, at), new Vector3(0.09f, High - low, 0.22f));
            }
        }
    }

    // The stretches of such a wall, along Z, and how high up each begins.
    static (float From, float To, float Low)[] Beside(bool door)
    {
        const float end = Deep / 2f, half = DoorWide / 2f;
        return door ? [(-end, -half, 0f), (-half, half, DoorHigh), (half, end, 0f)] : [(-end, end, 0f)];
    }

    // Columns along the walls, and a truss from each to the one across.
    void Bones()
    {
        const float top = High - 0.2f, low = High - 2.6f, end = Deep / 2f;
        const int fields = 18;
        for (float x = West; x <= Far + 0.1f; x += Frame)
        {
            foreach (float z in new[] { -end + 0.6f, end - 0.6f })
            {
                if (z < 0f && x is > Gate.From and < Gate.To) continue;
                steel.Beam(new Vector3(x, 0f, z), new Vector3(x, High, z), 0.5f, 0.8f);
                Solid(new Vector3(x, High / 2f, z), new Vector3(0.5f, High, 0.8f));
                steel.Box(new Vector3(x, 0.03f, z), new Vector3(0.9f, 0.06f, 1.1f));
            }

            var truss = Gate.IsOpen(x, 0f) ? bare : steel;
            truss.Beam(new Vector3(x, top, -end), new Vector3(x, top, end), 0.4f, 0.4f);
            truss.Beam(new Vector3(x, low, -end), new Vector3(x, low, end), 0.3f, 0.3f);
            for (int k = 0; k < fields; k++)
            {
                float z = -end + k * Deep / fields, next = z + Deep / fields;
                bool falls = k % 2 == 1;
                truss.Beam(new Vector3(x, falls ? top : low, z), new Vector3(x, falls ? low : top, next), 0.14f, 0.14f);
            }
        }

        for (float z = -end + 4f; z < end; z += 8.5f)
            foreach (var (from, to) in Gate.Rails(z)) steel.Beam(new Vector3(from, High, z), new Vector3(to, High, z), 0.2f, 0.3f);
    }

    void Lamps()
    {
        for (float x = West + Frame / 2f; x < Far; x += Frame)
            foreach (float z in new[] { -28f, -14f, 0f, 14f, 28f })
            {
                if (Gate.IsOpen(x, z)) continue;
                steel.Box(new Vector3(x, High - 2.9f, z), new Vector3(0.7f, 0.2f, 9f));
                lamps.Box(new Vector3(x, High - 3.02f, z), new Vector3(0.5f, 0.06f, 8.8f));
                foreach (float end in new[] { -4f, 4f }) steel.Box(new Vector3(x, High - 1.5f, z + end), new Vector3(0.03f, 2.8f, 0.03f));
            }
    }

    // It runs along the hall on two rails.
    void Crane()
    {
        const float rail = High - 4.6f, at = 23f;
        foreach (float side in new[] { -1f, 1f })
        {
            float z = side * (Deep / 2f - 1.7f);
            steel.Beam(new Vector3(West, rail, z), new Vector3(East, rail, z), 0.5f, 0.8f);
            orange.Box(new Vector3(at, rail + 0.75f, z), new Vector3(4.6f, 0.7f, 0.6f));
        }

        foreach (float x in new[] { at - 1f, at + 1f }) orange.Box(new Vector3(x, rail + 1.5f, 0f), new Vector3(0.55f, 1.1f, Deep - 3f));
        steel.Box(new Vector3(at, rail + 2.4f, 2f), new Vector3(3f, 0.7f, 2.4f));
        worn.Box(new Vector3(at, rail + 2.2f, 2f), new Vector3(1.2f, 0.9f, 1.8f));
        steel.Box(new Vector3(at, rail - 1.2f, 2f), new Vector3(0.06f, 5.4f, 0.06f));
        orange.Box(new Vector3(at, rail - 4.1f, 2f), new Vector3(0.7f, 0.9f, 0.35f));
        foreach (float side in new[] { -1f, 1f })
            Say("RUPTURE  20 t", new Transform3D(new Basis(Vector3.Up, side * Mathf.Pi / 2f), new Vector3(at + side * 1.29f, rail + 1.5f, side * -14f)), 0.75f, Look.Cream);
    }

    // The tape round a bay, its number and name on the floor before it and on the wall behind it.
    void Mark(int bay)
    {
        var place = Bay(bay);
        void Tape(float x, float z, float wide, float deep, HallMesh of) => of.Box(place * new Transform3D(Basis.Identity, new Vector3(x, 0.004f, z)), new Vector3(wide, 0.008f, deep));
        foreach (float side in new[] { -1f, 1f })
        {
            Tape(side * BayWide / 2f, 0f, 0.18f, BayDeep, orange);
            Tape(0f, side * BayDeep / 2f, BayWide + 0.18f, 0.18f, orange);
        }

        // (A scale along the front, a mark each metre.)
        for (int i = 0; i <= (int)BayWide; i++) Tape(i - BayWide / 2f, BayDeep / 2f + (i % 5 == 0 ? 0.45f : 0.3f), 0.05f, i % 5 == 0 ? 0.6f : 0.3f, cream);
        if (bay == Bays - 1) return;
        string name = Chapters.All[bay].Name, number = $"{bay + 1:00}";
        var flat = new Basis(Vector3.Right, -Mathf.Pi / 2f);
        Say(number, place * new Transform3D(flat, new Vector3(-7.1f, 0.012f, BayDeep / 2f + 2.4f)), 2.6f, Look.Cream);
        Say(name.ToUpperInvariant(), place * new Transform3D(flat, new Vector3(-5.2f, 0.012f, BayDeep / 2f + 2.65f)), 1.6f, Look.Cream, true);
        if (bay == Gate.Bay) return;
        float back = -(Deep / 2f - Row) + 0.32f;
        Say(number, place * new Transform3D(Basis.Identity, new Vector3(-6f, 15.2f, back)), 6.5f, Look.Ink);
        Say(name.ToUpperInvariant(), place * new Transform3D(Basis.Identity, new Vector3(-9.2f, 9.4f, back)), 1.9f, Look.Orange, true);
    }

    /// <summary>Paints words on something.</summary>
    /// <param name="text">They.</param>
    /// <param name="at">Where; they face its +Z.</param>
    /// <param name="high">How tall capitals are, m.</param>
    /// <param name="colour">The paint.</param>
    /// <param name="fromLeft">Whether they begin there; else that is their middle.</param>
    internal void Say(string text, Transform3D at, float high, Color colour, bool fromLeft = false) => AddChild(new Label3D
    {
        Text = text,
        Font = Look.Heavy,
        FontSize = 192,
        OutlineSize = 0,
        PixelSize = high / 135f,
        Modulate = colour,
        Transform = at,
        Shaded = true,
        AlphaCut = Label3D.AlphaCutMode.OpaquePrepass,
        DoubleSided = false,
        HorizontalAlignment = fromLeft ? HorizontalAlignment.Left : HorizontalAlignment.Center,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        GIMode = GeometryInstance3D.GIModeEnum.Disabled,
    });

    /// <summary>Something that stops what flies about, and never breaks.</summary>
    /// <param name="at">Its middle.</param>
    /// <param name="size">Its size.</param>
    internal void Solid(Vector3 at, Vector3 size) => Solid(new Transform3D(Basis.Identity, at), size);

    /// <summary>The same, turned.</summary>
    internal void Solid(Transform3D at, Vector3 size)
    {
        var body = new StaticBody3D { Transform = at };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        AddChild(body);
    }
}
