using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>What falls is drawn between two physics steps, where the game asks Godot for that.</content>
public partial class Suite
{
    // Where a falling vase is drawn, frame by frame, with three frames to a physics step; and where its body is once the frame is over.
    async Task<(List<float> drawn, List<float> body)> Fall(bool between)
    {
        GetTree().PhysicsInterpolation = between;
        var vase = Vase();
        vase.Position = Vector3.Up * 20f;
        AddChild(vase);
        await Steps(5);
        var body = vase.Live.GetComponent<UnityEngine.Rigidbody>();
        var seen = body.gameObject.AddComponent<SeenLate>();
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        List<float> drawn = new(), over = new();
        for (int i = 0; i < 30; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            drawn.Add(seen.Height);
            over.Add(body.position.y);
        }

        GetTree().PhysicsInterpolation = false;
        vase.QueueFree();
        return (drawn, over);
    }

    /// <summary>With Physics Interpolation on, a falling thing goes down in every frame; the physics has it where it had it.</summary>
    [Test]
    public async Task FallsSmoothlyBetweenSteps()
    {
        int steps = Engine.PhysicsTicksPerSecond;
        Engine.PhysicsTicksPerSecond = 20;
        try
        {
            var (plain, _) = await Fall(false);
            var (smooth, body) = await Fall(true);
            Check(Halts(plain) > 5, $"without it, it hangs still in most frames: {Halts(plain)} of {plain.Count}");
            Check(Halts(smooth) <= 2, $"with it, it falls in every frame: it hung still in {Halts(smooth)} of {smooth.Count}");
            Check(Enumerable.Range(0, body.Count).All(i => smooth[i] >= body[i] - 1e-3f), "it is drawn on its way to where the physics has it");
            Check(Halts(body) > 5, $"the body itself moves in the steps only: {Halts(body)}");
        }
        finally
        {
            Engine.PhysicsTicksPerSecond = steps;
        }
    }

    static int Halts(List<float> heights) => Enumerable.Range(1, heights.Count - 1).Count(i => MathF.Abs(heights[i] - heights[i - 1]) < 1e-5f);

    // Notes where its object is when the frame is drawn.
    sealed class SeenLate : UnityEngine.MonoBehaviour
    {
        internal float Height { get; private set; }

        void LateUpdate() => Height = transform.position.y;
    }
}
