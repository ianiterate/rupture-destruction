using Godot;

namespace Rupture.Showcase;

/// <summary>What the tools threw. Each thing leaves by itself after a while, and all of it when everything is put back.</summary>
public partial class Thrown : Node3D
{
    /// <summary>Throws something.</summary>
    /// <param name="what">It.</param>
    /// <param name="at">Where it is let go.</param>
    /// <param name="speed">How fast it goes, m/s.</param>
    /// <param name="life">How long it stays, s.</param>
    internal void Throw(RigidBody3D what, Vector3 at, Vector3 speed, float life)
    {
        what.Position = ToLocal(at);
        what.LinearVelocity = speed;
        what.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On;
        what.AddChild(new Fading { Life = life });
        AddChild(what);
    }

    /// <summary>Takes all of it away, at once: a ball that still rolled for one more step would strike what has just been put back.</summary>
    internal void Clear()
    {
        foreach (var one in GetChildren())
        {
            RemoveChild(one);
            one.QueueFree();
        }
    }
}
