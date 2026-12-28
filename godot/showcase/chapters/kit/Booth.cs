using Godot;

namespace Rupture.Showcase;

/// <summary>A stand of the shooting range: a low platform with a sign over it that says what is on it.</summary>
static class Booth
{
    const float Wide = 4.7f, Deep = 3.4f, High = 3.45f, Post = 0.09f, Foot = 0.2f;        // m

    /// <summary>Puts one up.</summary>
    /// <param name="under">What it goes under.</param>
    /// <param name="at">Where, and turned so that its front (+Z) faces who shoots.</param>
    /// <param name="name">What is on it.</param>
    /// <param name="says">What it does when it is shot.</param>
    /// <returns>The top of its platform.</returns>
    internal static Node3D Put(Node under, Transform3D at, string name, string says)
    {
        var stand = new Node3D { Name = $"Stand{name}", Transform = at };
        under.AddChild(stand);
        Stock.Plinth(stand, new Vector3(0f, 0f, -0.1f), new Vector3(Wide, Foot, Deep));
        foreach (float x in new[] { -2.1f, 2.1f }) Stock.Solid(stand, new Vector3(x, Foot + High / 2f, -1.35f), new Vector3(Post, High, Post), Stock.Hall.Steel);
        Stock.Solid(stand, new Vector3(0f, Foot + High + Post / 2f, -1.35f), new Vector3(4.29f, Post, Post), Stock.Hall.Steel);
        Sign(stand, name, says);
        var top = new Node3D { Name = "OnIt", Position = Vector3.Up * Foot };
        stand.AddChild(top);
        return top;
    }

    // A plate of cream with an orange edge, its words from the left.
    static void Sign(Node3D stand, string name, string says)
    {
        const float wide = 3.6f, high = 0.82f, left = -wide / 2f, front = -1.265f, at = Foot + High - high / 2f - 0.06f;
        Stock.Solid(stand, new Vector3(0f, at, -1.29f), new Vector3(wide, high, 0.04f), Stock.Hall.Cream);
        stand.AddChild(new MeshInstance3D { Mesh = new Godot.BoxMesh { Size = new Vector3(0.16f, high, 0.045f), Material = Stock.Hall.Orange }, Position = new Vector3(left + 0.08f, at, -1.285f) });
        Say(name.ToUpperInvariant(), new Vector3(left + 0.3f, at + 0.14f, front), 0.36f);
        Say(says, new Vector3(left + 0.31f, at - 0.23f, front), 0.15f);

        void Say(string text, Vector3 where, float tall)
        {
            var made = Stock.Name(stand, "", where, tall, Look.Ink);
            (made.Text, made.HorizontalAlignment) = (text, HorizontalAlignment.Left);
        }
    }
}
