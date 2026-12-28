using Godot;

namespace Rupture.Showcase;

/// <summary>What the dozer looks like. Its front is +Z.</summary>
sealed class TruckLook
{
    static readonly Material paint = HallLooks.Painted(Look.Orange, 0.4f), black = HallLooks.Painted(new Color("1d1f22"), 0.82f), pale = HallLooks.Painted(Look.Cream, 0.45f);

    readonly SoftMesh body = new(paint), dark = new(black), worn = new(ToolLooks.Steel), cream = new(pale), lamp = new(ToolLooks.Glow(new Color("fff0d2"), 5f)), red = new(ToolLooks.Glow(new Color("ff2a14"), 2.2f));
    readonly Node3D truck;

    TruckLook(Node3D truck) => this.truck = truck;

    /// <summary>Puts all of it under the truck.</summary>
    /// <param name="truck">It.</param>
    internal static void Dress(Node3D truck)
    {
        var look = new TruckLook(truck);
        look.Chassis();
        look.Engine();
        look.Fenders();
        look.Cab();
        look.Lamps();
        look.Blade();
        look.Names();
        foreach (var one in new[] { look.body, look.dark, look.worn, look.cream, look.lamp, look.red }) one.Finish(truck);
    }

    static Transform3D At(float x, float y, float z) => new(Basis.Identity, new Vector3(x, y, z));

    static Transform3D Leaning(Vector3 at, float lean) => new(new Basis(Vector3.Right, lean), at);

    void Chassis()
    {
        dark.Housing(At(0f, 0f, 0f), [new(-2.3f, 0.72f), new(-2.3f, 1.12f), new(2f, 1.12f), new(2.2f, 0.95f), new(2.2f, 0.72f)], 1.05f, 0.04f);
        // (The weight at the back, which keeps the blade off the ground.)
        dark.Housing(At(0f, 0f, 0f), [new(-2.72f, 0.72f), new(-2.78f, 1.3f), new(-2.62f, 1.42f), new(-2.28f, 1.42f), new(-2.28f, 0.6f), new(-2.6f, 0.6f)], 2.15f, 0.07f);
        dark.Housing(At(0f, 0f, 0f), [new(0.75f, 1.02f), new(0.75f, 1.5f), new(1.9f, 1.42f), new(2.05f, 1.02f)], 1.2f, 0.06f);
        foreach (float z in new[] { -1.45f, 1.45f }) Rod(new Vector3(-0.95f, 0.72f, z), new Vector3(0.95f, 0.72f, z), 0.12f, black);
        foreach (float side in new[] { -1f, 1f })
        {
            for (int step = 0; step < 3; step++) worn.Block(new Vector3(side * 1.0f, 0.5f + step * 0.3f, 0.08f), new Vector3(0.42f, 0.045f, 0.46f), 0.015f);
            foreach (float z in new[] { -0.17f, 0.33f }) dark.Block(new Vector3(side * 0.95f, 0.82f, z), new Vector3(0.34f, 0.75f, 0.03f), 0.012f);
        }
    }

    void Engine()
    {
        body.Housing(At(0f, 0f, 0f), [new(-2.42f, 1.36f), new(-2.36f, 1.86f), new(-2.18f, 2.02f), new(-0.66f, 2.1f), new(-0.66f, 1.14f), new(-2.25f, 1.14f)], 1.72f, 0.075f);
        dark.Housing(At(0f, 0f, 0f), [new(-2.445f, 1.44f), new(-2.4f, 1.8f), new(-2.3f, 1.8f), new(-2.3f, 1.44f)], 1.42f, 0.02f);
        for (int i = 0; i < 5; i++) worn.Block(Leaning(new Vector3(0f, 1.48f + i * 0.068f, -2.44f + i * 0.0085f), -0.12f), new Vector3(1.36f, 0.018f, 0.035f), 0.008f);
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 7; i++) dark.Block(new Transform3D(new Basis(Vector3.Forward, side * 0.5f), new Vector3(side * 0.862f, 1.8f, -2.05f + i * 0.09f)), new Vector3(0.02f, 0.2f, 0.045f), 0.008f);
        Rod(new Vector3(-0.52f, 1.95f, -1.15f), new Vector3(-0.52f, 2.62f, -1.15f), 0.085f, black);
        Rod(new Vector3(-0.52f, 2.58f, -1.15f), new Vector3(-0.52f, 2.95f, -1.22f), 0.05f, ToolLooks.Steel);
        Rod(new Vector3(0.48f, 1.98f, -1.35f), new Vector3(0.48f, 2.26f, -1.35f), 0.075f, black);
        Rod(new Vector3(0.48f, 2.24f, -1.35f), new Vector3(0.48f, 2.42f, -1.35f), 0.17f, black);
    }

    // Over each wheel a plate that is bent down before and behind it.
    void Fenders()
    {
        foreach (float side in new[] { -1f, 1f })
            foreach (float z in new[] { -1.45f, 1.45f })
            {
                body.Block(new Vector3(side * 1.12f, 1.47f, z), new Vector3(0.6f, 0.055f, 0.95f), 0.022f);
                foreach (float end in new[] { -1f, 1f }) body.Block(Leaning(new Vector3(side * 1.12f, 1.36f, z + end * 0.63f), end * 0.72f), new Vector3(0.6f, 0.055f, 0.4f), 0.022f);
                dark.Block(new Vector3(side * 0.78f, 1.32f, z), new Vector3(0.1f, 0.3f, 0.5f), 0.02f);
            }
    }

    void Cab()
    {
        body.Housing(At(0f, 0f, 0f), [new(-0.6f, 1.12f), new(-0.6f, 1.78f), new(0.86f, 1.78f), new(0.98f, 1.5f), new(0.98f, 1.12f)], 1.62f, 0.06f);
        body.Housing(At(0f, 0f, 0f), [new(-0.78f, 2.82f), new(-0.72f, 2.94f), new(0.72f, 2.98f), new(1.05f, 2.9f), new(1.05f, 2.82f)], 1.78f, 0.05f);
        dark.Block(new Vector3(0f, 2.8f, 0.05f), new Vector3(1.58f, 0.07f, 1.5f), 0.02f);
        // (The posts lean in a little, the front ones most.)
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (var (low, high) in new[] { (-0.55f, -0.62f), (0.12f, 0.12f), (0.86f, 0.72f) })
                dark.Block(Leaning(new Vector3(side * 0.755f, 2.29f, (low + high) / 2f), Mathf.Atan2(high - low, 1.05f)), new Vector3(0.07f, 1.06f, 0.075f), 0.02f);
            Rod(new Vector3(side * 0.8f, 2.42f, 0.8f), new Vector3(side * 1.1f, 2.45f, 0.95f), 0.016f, black);
            dark.Block(new Vector3(side * 1.12f, 2.4f, 0.96f), new Vector3(0.2f, 0.36f, 0.06f), 0.025f);
            Rod(new Vector3(side * 0.86f, 1.2f, 0.42f), new Vector3(side * 0.86f, 2.2f, 0.42f), 0.016f, ToolLooks.Steel);
        }

        dark.Block(new Vector3(0f, 1.98f, -0.02f), new Vector3(0.5f, 0.75f, 0.14f), 0.05f).Block(new Vector3(0f, 1.82f, 0.2f), new Vector3(0.5f, 0.13f, 0.5f), 0.04f);
        Rod(new Vector3(0f, 1.78f, 0.66f), new Vector3(0f, 2.1f, 0.5f), 0.03f, black);
        var glass = new SoftMesh(Glass());
        glass.Housing(At(0f, 0f, 0f), [new(-0.58f, 1.76f), new(-0.64f, 2.8f), new(0.72f, 2.8f), new(0.86f, 1.76f)], 1.52f, 0.02f);
        glass.Finish(truck);
    }

    static StandardMaterial3D Glass()
    {
        var look = HallLooks.Plain(new Color(0.09f, 0.12f, 0.13f, 0.5f), 0.04f);
        (look.Transparency, look.MetallicSpecular) = (BaseMaterial3D.TransparencyEnum.Alpha, 0.9f);
        return look;
    }

    void Lamps()
    {
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (var (at, wide) in new[] { (new Vector3(side * 0.6f, 2.88f, 1.08f), 0.26f), (new Vector3(side * 0.44f, 1.3f, 2.02f), 0.24f) })
            {
                dark.Block(at, new Vector3(wide, 0.17f, 0.12f), 0.03f);
                lamp.Block(at + Vector3.Back * 0.055f, new Vector3(wide - 0.06f, 0.11f, 0.03f), 0.012f);
            }

            truck.AddChild(new SpotLight3D { Position = new Vector3(side * 0.44f, 1.3f, 2.2f), Rotation = new Vector3(-0.12f, Mathf.Pi, 0f), SpotRange = 16f, SpotAngle = 34f, LightEnergy = 3f, LightColor = new Color("fff0d2") });
            dark.Block(new Vector3(side * 0.86f, 1.18f, -2.77f), new Vector3(0.34f, 0.17f, 0.06f), 0.025f);
            red.Block(new Vector3(side * 0.92f, 1.18f, -2.795f), new Vector3(0.16f, 0.1f, 0.03f), 0.012f);
            cream.Block(new Vector3(side * 0.77f, 1.18f, -2.795f), new Vector3(0.09f, 0.1f, 0.03f), 0.012f);
        }

        Rod(new Vector3(0.62f, 2.92f, -0.5f), new Vector3(0.62f, 3f, -0.5f), 0.07f, black);
        Rod(new Vector3(0.62f, 3f, -0.5f), new Vector3(0.62f, 3.13f, -0.5f), 0.055f, ToolLooks.Glow(new Color("ff7a1a"), 3f));
    }

    // A hollow blade between two cheeks, on two arms, with the rams that lift it.
    void Blade()
    {
        const float wide = 3.05f;
        var line = new Vector2[13];
        for (int i = 0; i < line.Length; i++)
        {
            float round = Mathf.Lerp(-0.85f, 0.72f, i / (line.Length - 1f));
            line[i] = new Vector2(3.72f - Mathf.Cos(round) * 0.98f, 0.95f + Mathf.Sin(round) * 0.98f);
        }

        body.Bent(line, wide, 0.05f);
        worn.Block(Leaning(new Vector3(0f, 0.2f, 3.1f), 0.62f), new Vector3(wide + 0.04f, 0.22f, 0.05f), 0.01f);
        body.Block(new Vector3(0f, 1.6f, 2.94f), new Vector3(wide, 0.07f, 0.12f), 0.025f);
        foreach (float y in new[] { 0.62f, 1.25f }) dark.Block(new Vector3(0f, y, 2.66f), new Vector3(wide - 0.3f, 0.16f, 0.12f), 0.03f);
        foreach (float side in new[] { -1f, 1f })
        {
            dark.Housing(At(side * wide / 2f, 0f, 0f), [new(2.7f, 0.5f), new(2.7f, 1.4f), new(2.86f, 1.62f), new(3.02f, 1.62f), new(3.1f, 1.1f), new(3.2f, 0.2f), new(3f, 0.14f)], 0.05f, 0.015f);
            dark.Housing(At(side * 0.68f, 0f, 0f), [new(1.1f, 0.84f), new(1.1f, 1.06f), new(2.66f, 0.76f), new(2.66f, 0.48f)], 0.16f, 0.03f);
            Rod(new Vector3(side * 0.42f, 1.36f, 1.7f), new Vector3(side * 0.42f, 1.32f, 2.3f), 0.075f, black);
            Rod(new Vector3(side * 0.42f, 1.32f, 2.3f), new Vector3(side * 0.42f, 1.27f, 2.68f), 0.038f, ToolLooks.Steel);
        }
    }

    void Names()
    {
        foreach (float side in new[] { -1f, 1f })
        {
            var name = Stock.Name(truck, "Rupture", new Vector3(side * 0.868f, 1.76f, -1.05f), 0.2f, Look.Cream);
            name.Rotation = new Vector3(0f, side * Mathf.Pi / 2f, 0f);
        }

        Stock.Name(truck, "Rupture", new Vector3(0f, 1.18f, -2.79f), 0.17f, Look.Cream).Rotation = new Vector3(0f, Mathf.Pi, 0f);

        var number = Stock.Name(truck, "12", new Vector3(0f, 2.955f, 0.05f), 0.7f, Look.Cream);
        number.Rotation = new Vector3(-Mathf.Pi / 2f, Mathf.Pi, 0f);
        number.Position += Vector3.Up * 0.02f;
    }

    // A round bar from here to there.
    void Rod(Vector3 from, Vector3 to, float radius, Material look)
    {
        var along = to - from;
        var made = Stock.Turned(Stock.Bar(radius, along.Length()), look, 24);
        made.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, along.Normalized())), from);
        truck.AddChild(made);
    }
}
