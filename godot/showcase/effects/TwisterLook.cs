using Godot;

namespace Rupture.Showcase;

/// <summary>What a whirlwind looks like: two funnels of dust, one in the other, that turn.</summary>
public partial class TwisterLook : Node3D
{
    const string Funnel = "res://showcase/effects/twister.gdshader";

    static readonly NoiseTexture2D noise = new() { Width = 256, Height = 256, Seamless = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Frequency = 0.02f, FractalOctaves = 4 } };

    readonly ShaderMaterial[] looks = new ShaderMaterial[2];
    readonly MeshInstance3D[] funnels = new MeshInstance3D[2];
    float share;

    /// <summary>Whether it blows.</summary>
    internal bool Blows { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        for (int i = 0; i < 2; i++)
        {
            looks[i] = new ShaderMaterial { Shader = GD.Load<Shader>(Funnel) };
            looks[i].SetShaderParameter("noise", noise);
            looks[i].SetShaderParameter("spin", i == 0 ? 1f : 1.7f);
            funnels[i] = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 1f, RadialSegments = 64, Rings = 40, CapTop = false, CapBottom = false },
                MaterialOverride = looks[i],
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(funnels[i]);
        }
    }

    /// <summary>As large as what it is the look of.</summary>
    /// <param name="radius">How far it reaches, m.</param>
    /// <param name="height">How high it stands, m.</param>
    /// <param name="swirl">How fast it turns, m/s.</param>
    internal void Fit(float radius, float height, float swirl)
    {
        for (int i = 0; i < 2; i++)
        {
            float wide = radius * (i == 0 ? 0.85f : 0.5f);
            funnels[i].Scale = new Vector3(wide * Mathf.Sign(swirl >= 0f ? 1f : -1f), height, wide);
            funnels[i].Position = Vector3.Up * (height / 2f);
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        share = Mathf.MoveToward(share, Blows ? 1f : 0f, (float)delta * 2f);
        for (int i = 0; i < 2; i++)
        {
            funnels[i].Visible = share > 0f;
            looks[i].SetShaderParameter("share", share);
        }
    }
}
