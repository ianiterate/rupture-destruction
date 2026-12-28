using Godot;

namespace Rupture.Showcase;

/// <summary>What the hall has for the shooting range behind its door: the line and the distances on the floor, its name on the far wall, blocks that stop what is shot, and stores along the sides.</summary>
sealed class RangeHall
{
    /// <summary>Where one stands to shoot, m before the middle of the range.</summary>
    internal const float Line = 18f;

    const float Wide = 30f, End = (Hall.Far - Hall.East) / 2f;       // m

    static readonly Basis flat = new(Vector3.Right, -Mathf.Pi / 2f);

    readonly Hall hall;
    readonly HallProps props;
    readonly HallMesh blocks, orange, cream;

    /// <summary>Initializes a new instance of the <see cref="RangeHall"/> class.</summary>
    internal RangeHall(Hall hall, HallProps props, HallMesh blocks, HallMesh orange, HallMesh cream) => (this.hall, this.props, this.blocks, this.orange, this.cream) = (hall, props, blocks, orange, cream);

    /// <summary>Puts all of it in its place.</summary>
    internal void Place()
    {
        Floor();
        Name();
        Stop();
        foreach (float side in new[] { -1f, 1f })
        {
            props.Rack(new Vector3(Hall.East + 9f, 0f, side * 35.6f));
            props.Pallets(new Vector3(Hall.East + 19f, 0f, side * 35.4f), 20 + (int)side);
            props.Rack(new Vector3(Hall.East + 29f, 0f, side * 35.6f));
            props.Pallets(new Vector3(Hall.East + 39f, 0f, side * 35.4f), 30 + (int)side);
        }
    }

    static Transform3D At(float x, float y, float z) => Hall.Range * new Transform3D(Basis.Identity, new Vector3(x, y, z));

    static Transform3D Flat(float x, float z) => Hall.Range * new Transform3D(flat, new Vector3(x, 0.012f, z));

    // The line to shoot from, the sides of the range, and how far off things are.
    void Floor()
    {
        static void Tape(HallMesh of, float x, float z, float wide, float deep) => of.Box(At(x, 0.004f, z), new Vector3(wide, 0.008f, deep));
        const float last = -20f, front = Line - 1f;
        Tape(orange, 0f, front, Wide, 0.3f);
        foreach (float side in new[] { -1f, 1f }) Tape(orange, side * Wide / 2f, (front + last) / 2f, 0.18f, front - last);
        hall.Say("FIRING LINE", Flat(0f, Line + 0.1f), 0.8f, Look.Cream);
        for (int far = 5; far <= 35; far += 5)
            foreach (float side in new[] { -1f, 1f })
            {
                Tape(cream, side * (Wide / 2f - 0.8f), front - far, 1.2f, 0.08f);
                hall.Say($"{far} m", Flat(side * (Wide / 2f - 0.8f), front - far - 0.6f), 0.6f, Look.Cream);
            }
    }

    void Name()
    {
        string number = $"{Chapters.All.Count:00}", name = Chapters.All[^1].Name.ToUpperInvariant();
        hall.Say(number, At(-13.4f, 16.6f, 0.32f - End), 6.5f, Look.Ink);
        hall.Say(name, At(-9f, 15f, 0.32f - End), 3.2f, Look.Orange, true);
        hall.Say(name, Flat(0f, Line + 3.6f), 1.6f, Look.Cream);
    }

    // Concrete blocks across the far end, four high, each row half a block along.
    void Stop()
    {
        const float block = 2.4f, high = 0.8f, deep = 1.2f, wide = Wide + 4f, at = 1.3f - End;
        for (int row = 0; row < 4; row++)
            for (float x = -wide / 2f + row % 2 * block / 2f; x < wide / 2f; x += block)
                blocks.Box(At(x + block / 2f, (row + 0.5f) * high, at), new Vector3(block - 0.03f, high - 0.02f, deep));
        hall.Solid(At(block / 4f, 2f * high, at), new Vector3(wide + block, 4f * high, deep));
    }
}
