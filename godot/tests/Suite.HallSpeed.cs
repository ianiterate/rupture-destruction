#if TOOLS
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Showcase;

namespace Rupture.Tests;

/// <content>What once made the testing hall slow on a laptop, and stand still at its first start.</content>
public partial class Suite
{
    /// <summary>On a laptop's sharp screen Medium, which it begins with, draws a share of the pixels and does without what costs most.</summary>
    [Test]
    public async Task MediumIsLightOnASharpScreen()
    {
        var made = await Showcased();
        var rig = made.FindChildren("*", "", true, false).OfType<Showcase.Rig>().First();
        var laptop = new SubViewport { Size = new Vector2I(3456, 2160) };
        AddChild(laptop);
        await Frames(2);
        using var choices = new Choices(laptop, rig, Picture.Medium, false);
        Check(Drawn() < 2e6f, $"pixels that are drawn at Medium: {Drawn()}");
        Check(!rig.Air.SdfgiEnabled, "no bounced light at Medium");
        Check(laptop.Scaling3DMode is not (Viewport.Scaling3DModeEnum.MetalfxTemporal or Viewport.Scaling3DModeEnum.Fsr2) && !laptop.UseTaa, $"nothing is made from the frames before at Medium: {laptop.Scaling3DMode}");
        choices.Picture = Picture.High;
        Check(Drawn() < 3e6f, $"pixels that are drawn at High: {Drawn()}");
        Check(rig.Air.SdfgiEnabled, "High has the bounced light");

        float Drawn() => laptop.Scaling3DScale * laptop.Scaling3DScale * laptop.Size.X * laptop.Size.Y;
    }

    /// <summary>The hall is not drawn before all of it stands: else a Mac makes the shaders of every chapter by itself, and nothing moves meanwhile.</summary>
    [Test]
    public async Task TheHallIsNotDrawnBeforeItStands()
    {
        var made = ResourceLoader.Load<PackedScene>(ShowcaseScene).Instantiate<Showcase.Showcase>();
        AddChild(made);
        Check(GetViewport().Disable3D, "nothing of the hall is drawn as it begins");
        await Until(() => made.Screen.Title.IsReady, "the hall is furnished behind the title");
        Check(!GetViewport().Disable3D, "and then it is");
    }

    /// <summary>Hundreds of puffs of dust lie over each other: light is not worked out for each pixel of them.</summary>
    [Test]
    public async Task DustIsLitAtItsCorners()
    {
        Check(Looks.Shader("dust").Code.Contains("vertex_lighting", System.StringComparison.Ordinal), "it is lit at its corners");
        var before = UnityEngine.Many.all.ToHashSet();
        var cloud = new RuptureDustCloud();
        AddChild(cloud);
        await Frames(3);
        var made = UnityEngine.Many.all.Where(one => !before.Contains(one)).ToArray();
        Check(made.Length > 0, "what draws it is there before the first break");
        Check(made.Any(one => one.IsPlain), "and leaves out the light that comes back");
    }
}
#endif
