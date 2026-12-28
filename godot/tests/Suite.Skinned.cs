using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Rupture.Tests;

/// <content>Objects with a skeleton: they break where their bones have them.</content>
public partial class Suite
{
    static readonly float[] onOne = { 0f, 1f, 0f, 0f }, onTwo = { 0.2f, 0.8f, 0f, 0f };

    // A post 0.4 m wide and 2 m tall about the middle, its halves moved by a bone each. The upper one may hang from the lower.
    static (RuptureObject post, Skeleton3D bones) Post(bool upperOnLower, params (string name, Variant value)[] set)
    {
        var bones = new Skeleton3D { Name = "Bones" };
        bones.AddBone("Lower");
        bones.AddBone("Upper");
        if (upperOnLower) bones.SetBoneParent(1, 0);
        bones.SetBoneRest(0, new Transform3D(Basis.Identity, new Vector3(0f, -0.5f, 0f)));
        bones.SetBoneRest(1, new Transform3D(Basis.Identity, new Vector3(0f, upperOnLower ? 1f : 0.5f, 0f)));
        bones.ResetBonePoses();
        using var arrays = new Godot.BoxMesh { Size = new Vector3(0.4f, 2f, 0.4f), SubdivideHeight = 5 }.GetMeshArrays();
        var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        arrays[(int)Mesh.ArrayType.Bones] = points.SelectMany(p => new[] { 0, p.Y > 0f ? 1 : 0, 0, 0 }).ToArray();
        arrays[(int)Mesh.ArrayType.Weights] = points.SelectMany(p => p.Y > 0f ? onOne : onTwo).ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var shown = new MeshInstance3D { Name = "Shape", Mesh = mesh, Skeleton = new NodePath(".."), MaterialOverride = grey };
        bones.AddChild(shown);
        var post = new RuptureObject { Name = "Post" };
        foreach (var (name, value) in set) post.Set(name, value);
        post.AddChild(bones);
        return (post, bones);
    }

    // Moves the upper bone to the side, one physics step after another.
    async Task Carry(Skeleton3D bones, float speed, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            bones.SetBonePosePosition(1, bones.GetBonePosePosition(1) + new Vector3(speed / 50f, 0f, 0f));
            await Steps(1);
        }
    }

    static Vector3 Middle(UnityEngine.Component of) => of.GetComponent<UnityEngine.Renderer>().bounds.center.G;

    /// <summary>Cut ahead at rest, each piece is put where its bone is when it breaks, and flies on with it.</summary>
    [Test]
    public async Task AnimatedObjectBreaksWhereItsBonesAre()
    {
        var (post, bones) = Post(false, ("pieces", 24), ("hold_together", false));
        Enter(post, new Vector3(0f, 20f, 0f));
        await UntilCut(post);
        Check(Mathf.Abs(post.Mass - 768f) < 8f, $"it weighs what its mesh makes it weigh: {post.Mass}");
        bones.SetBonePosePosition(1, new Vector3(2f, 0.5f, 0f));
        await Carry(bones, 3f, 6);
        float at = bones.GetBonePosePosition(1).X;
        post.Break(new Vector3(0f, 10f, 0f));
        float mass = 0f, moved = 0f, carried = 0f;
        int n = 0;
        foreach (var piece in Loose(post))
        {
            mass += piece.mass;
            float x = Middle(piece).X;
            if (x < 1f) { Check(Mathf.Abs(x) < 0.25f, $"the lower half stays where its bone is: {x}"); continue; }
            Check(Mathf.Abs(x - at) < 0.35f, $"the upper half is where its bone has gone: {x}, not {at}");
            moved += piece.mass;
            carried += piece.linearVelocity.x;
            n++;
        }

        Check(Mathf.Abs(mass - 768f) < 24f, $"all of the post, at its real size: {mass}");
        Check(Mathf.Abs((moved / mass) - 0.5f) < 0.15f, $"about half of it went with the upper bone: {moved / mass}");
        Check(Mathf.Abs((carried / n) - 3f) < 1.2f, $"and flies on with the bone's own speed: {carried / n}");
        var shape = bones.GetChild<MeshInstance3D>(0);
        Check(shape.Layers == 0, "the whole one is not drawn");
        post.Restore();
        Check(shape.Layers == 1 && !post.IsBroken, "put back, it is");
        post.Break(new Vector3(0f, 20f, 0f));
        Check(Loose(post).Count > 10, "and it breaks again");
    }

    /// <summary>Its bones are solid: a ball that meets one breaks it.</summary>
    [Test]
    public async Task AnimatedObjectIsStruckWhereItsBonesAre()
    {
        var (post, bones) = Post(false, ("pieces", 24));
        post.Matter = RuptureMatter.Preset("brick");
        Enter(post, new Vector3(0f, 20f, 0f));
        await UntilCut(post);
        bones.SetBonePosePosition(1, new Vector3(4f, 0.5f, 0f));
        await Steps(3);
        var past = Ball(new Vector3(2f, 20.5f, 5f), new Vector3(0f, 0f, -30f));
        await Steps(12);
        Check(!post.IsBroken && past.Position.Z < -1f, "where the upper half was not, nothing is struck");
        Ball(new Vector3(4f, 20.5f, 5f), new Vector3(0f, 0f, -30f));
        await Steps(12);
        Check(post.IsBroken, "where it is, it breaks");
    }

    /// <summary>With Follow Bones its pieces ride the bones, and what a blow cuts off from the root bone falls.</summary>
    [Test]
    public async Task PiecesRideTheBonesUntilNothingHoldsThem()
    {
        var (post, bones) = Post(true, ("pieces", 24), ("hold_together", true), ("follow_bones", true));
        Enter(post, new Vector3(0f, 20f, 0f));
        await UntilCut(post);
        // A blow too weak to free a piece: it is in pieces, every one riding its bone.
        post.Strike(new Vector3(0f, 25f, 0f), Vector3.Zero, 1f);
        post.Break(new Vector3(0f, 30f, 0f));
        var held = post.Live.GetComponentsInChildren<RupturePiece>();
        Check(held.Length > 15, $"its pieces are on its bones: {held.Length}");
        var upper = held.Where(p => p.transform.parent.gameObject.name == "Upper").ToList();
        var lower = held.Where(p => p.transform.parent.gameObject.name == "Lower").ToList();
        Check(upper.Count > 3 && lower.Count > 3, $"on both: {lower.Count}, {upper.Count}");
        float before = Middle(upper[0]).X;
        await Carry(bones, 2f, 25);
        Check(Mathf.Abs(Middle(upper[0]).X - before - 1f) < 0.1f, $"and go where it goes: {Middle(upper[0]).X - before} m");
        foreach (var piece in lower) if (piece) post.Strike(Middle(piece), Vector3.Zero, post.BreakEnergy);
        Check(upper.All(p => !p || p.transform.parent?.gameObject.name != "Upper"), "what the root bone no longer holds leaves its bone");
        await Steps(25);
        Check(upper.Any(p => p && Middle(p).Y < 19.5f), "and falls");
    }

    /// <summary>Cut in its pose at the blow, the pieces are those of the bent mesh.</summary>
    [Test]
    public async Task AnimatedObjectCanBeCutInItsPose()
    {
        var (post, bones) = Post(false, ("pieces", 24), ("hold_together", false), ("skinned_cut", (int)SkinnedCut.InPose));
        Enter(post, new Vector3(0f, 20f, 0f));
        bones.SetBonePosePosition(1, new Vector3(2f, 0.5f, 0f));
        await Steps(3);
        post.Break(new Vector3(0f, 20f, 0f));
        float mass = Loose(post).Sum(p => p.mass);
        Check(mass > 768f * 0.9f, $"the stretched pose is cut as it stands: {mass}");
        Check(Loose(post).Any(p => Mathf.Abs(Middle(p).X - 1f) < 0.3f), "with pieces between the bones");
    }

    /// <summary>At another size, with a hat on a bone and a block beside it: all of it breaks, at its real size and where it is.</summary>
    [Test]
    public async Task WhatHangsOnABoneBreaksAlong()
    {
        var (post, bones) = Post(true, ("pieces", 24), ("hold_together", false));
        var hook = new BoneAttachment3D { BoneName = "Upper" };
        hook.AddChild(new MeshInstance3D { Name = "Hat", Mesh = new Godot.BoxMesh { Size = Vector3.One * 0.2f }, Position = new Vector3(0f, 0.6f, 0f), MaterialOverride = pink });
        bones.AddChild(hook);
        post.AddChild(new MeshInstance3D { Name = "Block", Mesh = new Godot.BoxMesh { Size = Vector3.One * 0.4f }, Position = new Vector3(-1f, 0f, 0f), MaterialOverride = grey });
        post.Scale = Vector3.One * 2f;
        Enter(post, new Vector3(0f, 20f, 0f));
        await UntilCut(post);
        float wanted = ((0.4f * 0.4f * 2f) + 0.008f + 0.064f) * 8f * 2400f;
        Check(Mathf.Abs(post.Mass - wanted) < wanted * 0.02f, $"{wanted:F0} kg wanted, {post.Mass:F0} found");
        await Carry(bones, 5f, 10);
        post.Break(new Vector3(0f, 10f, 0f));
        float mass = Loose(post).Sum(p => p.mass);
        Check(Mathf.Abs(mass - wanted) < wanted * 0.03f, $"all of it, at its real size: {mass:F0} of {wanted:F0}");
        var hat = Loose(post).Where(p => p.GetComponent<UnityEngine.MeshRenderer>().sharedMaterials.Any(m => m && m.look == pink)).Select(p => Middle(p)).ToList();
        Check(hat.Count > 0 && hat.All(p => Mathf.Abs(p.X - 2f) < 0.5f && p.Y > 21.5f), $"the hat is on the bone: {string.Join(' ', hat)}");
    }
}
