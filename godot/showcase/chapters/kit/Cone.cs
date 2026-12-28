using Godot;

namespace Rupture.Showcase;

/// <summary>A traffic cone, light enough for the wind to take.</summary>
public partial class Cone : Loose
{
    const float High = 0.78f, Foot = 0.44f, Thick = 0.045f;     // m

    static readonly Material rubber = HallLooks.Plain(new Color("1b1c1f"), 0.85f), orange = HallLooks.Painted(Look.Orange, 0.5f), cream = HallLooks.Painted(Look.Cream, 0.35f);
    static ConvexPolygonShape3D solid;

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        Mass = 3f;
        AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(Foot, Thick, Foot), Material = rubber }, Position = Vector3.Up * Thick / 2f });
        AddChild(Stock.Turned([new(Thick, 0f, 0f), new(Thick, 0.17f, 0f), new(Thick + 0.02f, 0.155f, 0f), new(High - 0.012f, 0.03f, 0f), new(High, 0.022f, 0f), new(High, 0f, 0f)], orange, 36));
        // (Two bands of cream, a hair over the orange.)
        foreach (var (low, high) in new[] { (0.27f, 0.42f), (0.52f, 0.6f) }) AddChild(Stock.Turned([new(low, Wide(low), 0f), new(low, Wide(low) + 0.003f, 0f), new(high, Wide(high) + 0.003f, 0f), new(high, Wide(high), 0f)], cream, 36));
        AddChild(new CollisionShape3D { Shape = solid ??= Hull() });
    }

    static float Wide(float at) => Mathf.Lerp(0.155f, 0.03f, (at - Thick - 0.02f) / (High - Thick - 0.032f));

    static ConvexPolygonShape3D Hull()
    {
        const float edge = Foot / 2f;
        var points = new Vector3[8 + 8];
        for (int i = 0; i < 8; i++)
        {
            points[i] = new Vector3((i & 1) == 0 ? -edge : edge, (i & 2) == 0 ? 0f : Thick, (i & 4) == 0 ? -edge : edge);
            points[8 + i] = new Vector3(0.03f, High, 0f).Rotated(Vector3.Up, i * Mathf.Tau / 8f);
        }

        return new ConvexPolygonShape3D { Points = points };
    }
}
