using Godot;

namespace Rupture.Showcase;

/// <summary>A rifle: real bullets, as fast as it fires while the button is held.</summary>
public partial class RifleTool : HandTool
{
    readonly Flash flash = new();
    readonly RandomNumberGenerator dice = new() { Seed = 7 };
    Grip grip;
    float wait;

    /// <inheritdoc />
    internal override string Title => "Rifle";

    /// <inheritdoc />
    internal override string Hint => "Hold: fire";

    /// <inheritdoc />
    protected override string[] First => [nameof(MuzzleSpeed), nameof(Calibre), nameof(BulletMass), nameof(RoundsPerMinute), nameof(Spread), nameof(LeavesMarks)];

    /// <summary>How thick a bullet is, m.</summary>
    [Export(PropertyHint.Range, "0.005,0.06,0.001")]
    [Says("How thick a bullet is, m. Its mark is as large as it is.")]
    public float Calibre { get; set; } = 0.012f;

    /// <summary>What a bullet weighs, kg.</summary>
    [Export(PropertyHint.Range, "0.004,1,0.001")]
    [Says("What a bullet weighs, kg. Its weight and speed say what it breaks; what is too strong for it gets a mark.")]
    public float BulletMass { get; set; } = 0.04f;

    /// <summary>How fast a bullet leaves, m/s.</summary>
    [Export(PropertyHint.Range, "50,900,10")]
    [Says("How fast a bullet leaves the barrel, m/s.")]
    public float MuzzleSpeed { get; set; } = 400f;

    /// <summary>How fast it fires.</summary>
    [Export(PropertyHint.Range, "60,1200,10")]
    [Says("How many rounds it fires each minute while the button is held.")]
    public float RoundsPerMinute { get; set; } = 540f;

    /// <summary>How far bullets stray, degrees.</summary>
    [Export(PropertyHint.Range, "0,4,0.05")]
    [Says("How far bullets stray from where it points, degrees.")]
    public float Spread { get; set; } = 0.35f;

    /// <summary>Whether bullets leave marks.</summary>
    [Export]
    [Says("Whether a bullet leaves a mark on what it strikes and does not break.")]
    public bool LeavesMarks { get; set; } = true;

    /// <inheritdoc />
    internal override Grip Grip => grip ??= Holds();

    /// <summary>What a shot sounds like: the clip, and how loud.</summary>
    private protected virtual (string Clip, float Loud) Sound => ("rifle", 0.4f);

    /// <summary>How it is held.</summary>
    private protected virtual Grip Holds() => new()
    {
        Model = "rifle",
        Looks = [ToolLooks.Gun, ToolLooks.Rubber, ToolLooks.Paint, ToolLooks.Lens],
        At = new Vector3(0.135f, -0.165f, -0.3f),
        Muzzle = new Vector3(0f, 0.043f, -0.57f),
        Kick = 0.35f,
        Push = 0.022f,
        Flare = 0.26f,
    };

    /// <inheritdoc />
    public override void _Ready() => AddChild(flash);

    /// <inheritdoc />
    internal override void Press(in Aim aim) => wait = 0f;

    /// <inheritdoc />
    internal override void Hold(in Aim aim, float step)
    {
        for (wait -= step; wait < 0f; wait += 60f / RoundsPerMinute) Fire(aim);
    }

    void Fire(in Aim aim)
    {
        var across = aim.Right;
        var from = Leaves(aim);
        var way = (aim.Point - from).Normalized();
        way = (way + (across * dice.Randfn() + across.Cross(way) * dice.Randfn()) * Mathf.DegToRad(Spread) * 0.5f).Normalized();
        var bullet = new RigidBody3D { Name = "Bullet", Mass = BulletMass, ContinuousCd = true, GravityScale = 0f };
        bullet.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = Calibre / 2f } });
        bullet.AddChild(new RuptureStriker { LeavesMarks = LeavesMarks });
        bullet.AddChild(new Tracer(way * MuzzleSpeed));
        Throw(bullet, from, way * MuzzleSpeed, 1.2f);
        In.Common.Sounds.Play(Sound.Clip, from, Sound.Loud, 0.04f);
        flash.At(from + way * 0.3f, 1.6f, 6f, 0.05f);
    }
}
