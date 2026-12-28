using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Things that are put in the scene first and in their place then, as most games do.</content>
public partial class Suite
{
    /// <summary>What stands goes along with its node, also within the step in which that is moved.</summary>
    [Test]
    public async Task BuildingGoesWithItsNode()
    {
        Ground();
        var frame = Stand(Frame());
        frame.Position = new Vector3(30f, 0f, 0f);
        Check(frame.RemoveBox(new Transform3D(Basis.Identity, new Vector3(28f, 1.5f, 0f)), new Vector3(1f, 0.3f, 6f)) > 0f, "it is met where it was put, at once");
        await Steps(3);
        frame.Position = new Vector3(0f, 0f, 30f);
        await Steps(3);
        Check(Mathf.Abs(frame.WorldBounds.GetCenter().Z - 30f) < 3f, $"it goes along later too: {frame.WorldBounds}");
        var ball = Ball(new Vector3(0f, 1.5f, 24f), new Vector3(0f, 0f, 20f));
        await Steps(40);
        Check(frame.StandingShare < 0.99f && ball.Position.Z > 24f, $"a ball meets it there: {frame.StandingShare} stands");
    }

    /// <summary>The same for a single object, whether it stands fast or can be pushed.</summary>
    [Test]
    public async Task ObjectGoesWithItsNode()
    {
        Ground();
        foreach (bool moves in new[] { false, true })
        {
            var column = Column();
            column.Moves = moves;
            AddChild(column);
            column.Position = new Vector3(20f, 0f, moves ? 10f : 0f);
            await UntilCut(column);
            Check(Mathf.Abs(column.Live.transform.position.x - 20f) < 0.5f, $"it is where it was put: {column.Live.transform.position}");
            column.Break(column.GlobalPosition + Vector3.Up, Vector3.Right);
            await Steps(2);
            Check(column.IsBroken, "and breaks there");
        }
    }
}
