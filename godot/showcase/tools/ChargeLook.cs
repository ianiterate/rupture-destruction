using Godot;

namespace Rupture.Showcase;

/// <summary>A charge: two orange blocks in a frame of straps, and a lamp that blinks faster until it goes off.</summary>
public partial class ChargeLook : Node3D
{
    readonly OmniLight3D light = new() { LightColor = new Color(1f, 0.12f, 0.05f), OmniRange = 2.5f, Position = new Vector3(0f, 0.22f, 0.09f) };
    readonly StandardMaterial3D lamp = ToolLooks.Glow(new Color(1f, 0.1f, 0.04f), 6f);
    float age;

    /// <inheritdoc />
    public override void _Ready()
    {
        Box(new Vector3(-0.1f, 0.07f, 0f), new Vector3(0.18f, 0.14f, 0.34f), ToolLooks.Paint);
        Box(new Vector3(0.1f, 0.07f, 0f), new Vector3(0.18f, 0.14f, 0.34f), ToolLooks.Paint);
        foreach (float z in new[] { -0.1f, 0.1f }) Box(new Vector3(0f, 0.075f, z), new Vector3(0.4f, 0.16f, 0.035f), ToolLooks.Iron);
        Box(new Vector3(0f, 0.165f, 0f), new Vector3(0.13f, 0.05f, 0.18f), ToolLooks.Iron);
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.02f, Height = 0.04f }, MaterialOverride = lamp, Position = new Vector3(0f, 0.195f, 0.05f) });
        AddChild(light);
    }

    void Box(Vector3 at, Vector3 size, Material look) => AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = size }, MaterialOverride = look, Position = at });

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        age += (float)delta;
        bool lit = Mathf.PosMod(age * (3f + age * 3f), 1f) < 0.5f;
        lamp.EmissionEnergyMultiplier = lit ? 7f : 0.2f;
        light.LightEnergy = lit ? 1.6f : 0f;
    }
}
