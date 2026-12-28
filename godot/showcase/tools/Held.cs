using Godot;

namespace Rupture.Showcase;

/// <summary>The gun in the hands of whoever walks. It is seen where their hands are, comes up as it is taken, sways as they go, and kicks as it fires.</summary>
public partial class Held : MeshInstance3D
{
    const float Below = 0.32f, FlameTime = 0.045f;      // m, s
    const uint Own = 1u << 19;      // the layer of what only its own light shines on

    readonly MeshInstance3D flame = new() { Name = "Flame", Mesh = Star.Make(), CastShadow = ShadowCastingSetting.Off, Visible = false };
    Grip grip;
    Eye eye;
    float back, low, burns, steps;
    int shots;

    /// <inheritdoc />
    public override void _Ready()
    {
        eye = GetParent<Eye>();
        // (After the camera it goes with.)
        ProcessPriority = eye.ProcessPriority + 1;
        (CastShadow, GIMode, Visible) = (ShadowCastingSetting.Off, GIModeEnum.Disabled, false);
        AddChild(flame);
        // (There is no bright sky for its edges to show against. A soft light of its own brings them out, wherever one stands.)
        Layers = 1 | Own;
        eye.AddChild(new OmniLight3D { Name = "OnTheGun", Position = new Vector3(-1.3f, 1.5f, 0.9f), OmniRange = 5f, LightEnergy = 1.1f, LightSpecular = 0.03f, LightColor = new Color("e6ecf5"), LightSize = 0.6f, LightCullMask = Own, LightVolumetricFogEnergy = 0f, LightIndirectEnergy = 0f });
    }

    /// <summary>Takes a gun in hand.</summary>
    /// <param name="what">It; null for none.</param>
    internal void Take(Grip what)
    {
        (grip, low, back, burns) = (what, Below, 0f, 0f);
        Visible = false;
        if (grip == null) return;
        Mesh = GD.Load<Mesh>($"res://showcase/tools/models/{grip.Model}.obj");
        for (int i = 0; i < grip.Looks.Length; i++) SetSurfaceOverrideMaterial(i, grip.Looks[i]);
        flame.Position = grip.Muzzle;
        Move(0f);
    }

    /// <summary>A shot: it kicks, and flares at its muzzle.</summary>
    /// <param name="aim">Where the eyes look.</param>
    /// <returns>Where the round leaves it.</returns>
    internal Vector3 Fire(in Aim aim)
    {
        shots++;
        (back, burns) = (grip.Push, FlameTime);
        eye.Walker.Kick(new Vector2(shots % 2 == 0 ? 0.25f : -0.25f, 1f) * grip.Kick);
        // (With the muzzle in a wall, or against it, the round leaves from the eyes.)
        var muzzle = GlobalTransform * grip.Muzzle;
        bool near = aim.Met && aim.From.DistanceTo(aim.Point) < 1.5f;
        return near || IsBlocked(aim.From, muzzle) ? aim.From + aim.Way * 0.05f : muzzle;
    }

    bool IsBlocked(Vector3 from, Vector3 to)
    {
        using var ask = PhysicsRayQueryParameters3D.Create(from, to, uint.MaxValue, [eye.Walker.GetRid()]);
        return GetWorld3D().DirectSpaceState.IntersectRay(ask).Count > 0;
    }

    /// <summary>What was thrown does not strike whoever threw it.</summary>
    /// <param name="what">It, about to go.</param>
    internal void Spare(PhysicsBody3D what) => what.AddCollisionExceptionWith(eye.Walker);

    /// <inheritdoc />
    public override void _Process(double delta) => Move((float)Clock.Real(delta));

    void Move(float time)
    {
        var walker = eye.Walker;
        Visible = grip != null && walker != null && !eye.Flies && eye.Strolls == null;
        if (!Visible) return;
        back = Mathf.Lerp(back, 0f, 1f - Mathf.Exp(-14f * time));
        low = Mathf.Lerp(low, 0f, 1f - Mathf.Exp(-9f * time));
        burns -= time;
        float close = 1f - (walker.Sees - Walker.Close) / (Walker.Wide - Walker.Close), pace = walker.Pace;
        steps += time * Mathf.Lerp(1.2f, 11f, pace);
        var sway = new Vector3(Mathf.Sin(steps), -Mathf.Abs(Mathf.Cos(steps)), 0f) * Mathf.Lerp(0.0012f, 0.012f, pace);
        var turn = new Vector3(Mathf.DegToRad(back * 40f - low * 100f), 0f, -Mathf.DegToRad(sway.X * 60f));
        Transform = new Transform3D(Basis.FromEuler(turn), grip.At + sway + new Vector3(close * 0.03f, -low - close * 0.045f, back));
        // (Looked at closely all of it would be larger: the gun gives way, and its fire stays as large as it was.)
        flame.Visible = burns > 0f;
        flame.Basis = new Basis(Vector3.Back, Mathf.DegToRad(shots * 137f)).Scaled(Vector3.One * (grip.Flare * walker.Sees / Walker.Wide));
    }
}
