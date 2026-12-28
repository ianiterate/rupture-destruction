using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>
/// The light: three large lamps on the bay that is played in, which go out there and on again at the next, and small ones on the names along
/// the walls. All of it is worked out as it plays, so what breaks changes the light.
/// </summary>
public partial class Rig : Node3D
{
    static readonly Color warm = new("fff0da"), cool = new("dfeaff");

    // The three on a bay, and those on the range, which is wider and is seen from its middle: where they hang, what they shine on, half their angle.
    static readonly Hung[] bay =
    [
        new(new(-22f, 21f, 24f), new(0f, 4.5f, 0f), 30f, warm, 46f, 1.4f, 1.4f), new(new(20f, 20f, 22f), new(1f, 4.5f, 0f), 30f, cool, 12f, 1.2f, 0.5f), new(new(-2f, 21f, -17f), new(0f, 6f, 1f), 36f, warm, 26f, 1f, 1.6f),
    ];

    static readonly Hung[] range =
    [
        new(new(-9f, 22f, 21f), new(-0.5f, 1f, 5f), 47f, warm, 25f, 1.4f, 0.9f), new(new(15f, 21f, 20f), new(2f, 1f, 6f), 47f, cool, 8f, 1.2f, 0.4f), new(new(-7f, 22f, 6f), new(0f, 2.5f, -11f), 40f, warm, 26f, 1f, 1f),
    ];

    readonly List<SpotLight3D> big = new();
    readonly WorldEnvironment air = new();
    Transform3D next;
    float share;
    bool here = true;

    // Soft: how large the lamp is, m; Fog: how much of its light hangs in the air.
    readonly record struct Hung(Vector3 At, Vector3 To, float Angle, Color Colour, float Strength, float Soft, float Fog);

    Hung[] Now => next.Origin.X > Hall.East ? range : bay;

    /// <summary>The air and how the picture is developed.</summary>
    internal Environment Air => air.Environment;

    /// <summary>The large lamps.</summary>
    internal IEnumerable<SpotLight3D> Lamps => big;

    /// <inheritdoc />
    public override void _Ready()
    {
        air.Environment = Made();
        AddChild(air);
        foreach (var one in bay) big.Add(Spot(this, one.At, one.To, one.Angle, one.Colour, 80f, one.Soft, true, one.Fog));
        for (int i = 0; i < Chapters.All.Count; i++)
        {
            var place = Hall.Of(i);
            Spot(this, place * new Vector3(0f, 21f, -6f), place * new Vector3(-1f, 9.5f, -18.6f), 32f, warm, 40f, 0.6f, false, 0.3f).LightEnergy = 7f;
            Spot(this, place * new Vector3(0f, 21.4f, 3f), place * Vector3.Zero, 30f, warm, 32f, 0.6f, false, 0.25f).LightEnergy = 4f;
        }
    }

    static Environment Made() => new()
    {
        BackgroundMode = Environment.BGMode.Color,
        BackgroundColor = new Color("0c0d10"),
        AmbientLightSource = Environment.AmbientSource.Color,
        AmbientLightColor = new Color("c9d2e0"),
        AmbientLightEnergy = 0.12f,
        TonemapMode = Environment.ToneMapper.Agx,
        TonemapExposure = 1.02f,
        SsaoEnabled = true,
        SsaoRadius = 1.2f,
        SsaoIntensity = 2f,
        GlowEnabled = true,
        GlowIntensity = 0.5f,
        GlowBloom = 0.03f,
        SdfgiEnabled = true,
        SdfgiUseOcclusion = true,
        SdfgiMinCellSize = 0.25f,
        SdfgiYScale = Environment.SdfgiyScale.Scale100Percent,
        VolumetricFogEnabled = true,
        VolumetricFogDensity = 0.0014f,
        VolumetricFogAlbedo = new Color("fff4e6"),
        VolumetricFogLength = 90f,
        AdjustmentEnabled = true,
        AdjustmentContrast = 1.18f,
        AdjustmentSaturation = 1.08f,
    };

    static SpotLight3D Spot(Node3D under, Vector3 at, Vector3 to, float angle, Color colour, float reach, float soft, bool shadow, float fog)
    {
        var lamp = new SpotLight3D
        {
            LightColor = colour,
            SpotRange = reach,
            SpotAngle = angle,
            SpotAngleAttenuation = 0.7f,
            SpotAttenuation = 0.8f,
            LightSize = soft,
            LightSpecular = 0.25f,
            ShadowEnabled = shadow,
            ShadowBlur = 1.5f,
            LightVolumetricFogEnergy = fog,
            Position = at,
            Basis = Basis.LookingAt(to - at, Mathf.Abs((to - at).Normalized().Y) < 0.99f ? Vector3.Up : Vector3.Right),
        };
        under.AddChild(lamp);
        return lamp;
    }

    /// <summary>Lights a bay, and puts out the one before.</summary>
    /// <param name="place">Where it is.</param>
    /// <param name="atOnce">Not one after the other, but now.</param>
    internal void Light(Transform3D place, bool atOnce)
    {
        next = place;
        here = false;
        if (atOnce) share = 0f;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float time = (float)Clock.Real(delta);
        share = Mathf.MoveToward(share, here ? 1f : 0f, time * (here ? 1.1f : 2.2f));
        if (!here && share <= 0f) Settle();
        for (int i = 0; i < big.Count; i++) big[i].LightEnergy = Now[i].Strength * share * share * (3f - 2f * share) * Nearer(big[i], Now[i].At);
    }

    // (One that hangs nearer than it should shines less.)
    float Nearer(SpotLight3D lamp, Vector3 at) => Mathf.Clamp(((next.AffineInverse() * lamp.GlobalPosition) with { Y = 0f }).Length() / (at with { Y = 0f }).Length(), 0.4f, 1f);

    // (At the ends of the hall a lamp would hang outside it.)
    void Settle()
    {
        here = true;
        // (On the range stand painted steel and brick wherever one looks: at its full strength their bounce would have everything grey look pink.)
        air.Environment.SdfgiEnergy = Now == range ? 0.55f : 1f;
        var (west, east) = Hall.Room(next.Origin.X);
        for (int i = 0; i < big.Count; i++)
        {
            var (at, to, angle, colour, _, soft, fog) = Now[i];
            var from = next * at;
            from.X = Mathf.Clamp(from.X, west + 2f, east - 2f);
            big[i].LookAtFromPosition(from, next * to);
            (big[i].SpotAngle, big[i].LightColor, big[i].LightSize, big[i].LightVolumetricFogEnergy) = (angle, colour, soft, fog);
        }
    }
}
