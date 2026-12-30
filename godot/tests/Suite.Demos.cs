using System.Linq;
using System.Threading.Tasks;
using Godot;
using Rupture.Demo;
using Rupture.EditorSide;

namespace Rupture.Tests;

/// <content>What a buyer opens first: the demos, the skills for an AI agent, and the buttons that work in play.</content>
public partial class Suite
{
    const string FromGdscript = "res://tests/from_gdscript.gd", BridgeDemo = "res://demo/bridge.tscn";

    /// <summary>Every demo of the list can be opened and plays for some seconds without an error.</summary>
    [Test]
    public async Task EveryDemoPlays()
    {
        var wrong = new ErrorCount();
        OS.AddLogger(wrong);
        try
        {
            foreach (string scene in DemoMenu.Scenes)
            {
                var demo = ResourceLoader.Load<PackedScene>(scene).Instantiate();
                AddChild(demo);
                await Steps(200);
                Check(GetViewport().GetCamera3D() != null, $"{scene} is seen through a camera");
                Check(wrong.All.Count == 0, $"{scene} plays without an error: {string.Join("; ", wrong.All)}");
                demo.Free();
                RuptureBuilding.RestoreAll();
                RuptureObject.RestoreAll();
                await Steps(2);
            }
        }
        finally { OS.RemoveLogger(wrong); }
    }

    /// <summary>One slug knocks the middle out of the bridge demo's wall, and the beam next to it stays up.</summary>
    [Test]
    public async Task OneSlugBreaksTheBridgesWall()
    {
        var demo = ResourceLoader.Load<PackedScene>(BridgeDemo).Instantiate();
        AddChild(demo);
        var wall = demo.GetNode<RuptureObject>("Wall");
        await UntilCut(wall);
        Vector3 from = GetViewport().GetCamera3D().GlobalPosition, way = (wall.GlobalPosition + Vector3.Up * 1.75f - from).Normalized();
        var slug = Ball(from + way * 2f, way * 120f, 60f);
        await Steps(30);
        Check(wall.IsBroken, "the wall is broken");
        foreach (var other in demo.GetChildren()) if (other is RuptureObject one && one != wall) Check(!one.IsBroken, $"{one.Name} is not");
        slug.Free();
        demo.Free();
    }

    /// <summary>What the inspector's buttons ask of the game is done, and nothing else is.</summary>
    [Test]
    public async Task ButtonsInPlayWork()
    {
        Ground();
        var frame = Stand(Frame());
        await Steps(5);
        PlayTalk.Obey(frame, frame, "QueueFree");
        await Steps(2);
        Check(IsInstanceValid(frame), "only what it offers is done");
        Check(((IPlayed)frame).Doing.StartsWith("Standing: ", System.StringComparison.Ordinal), "it says how it stands");
        PlayTalk.Obey(frame, frame, nameof(RuptureBuilding.Collapse));
        await Steps(200);
        Check(frame.StandingShare < 0.5f, $"it came down: {frame.StandingShare}");
    }

    /// <summary>The skills go where an agent finds them, each with its name and what it is for.</summary>
    [Test]
    public static void SkillsAreInstalled()
    {
        string to = OwnFile("skills");
        Check(RuptureSkills.Install(to) == 8, "all eight are copied");
        var ours = new System.Collections.Generic.HashSet<string>();
        foreach (var type in typeof(RuptureNode).Assembly.GetTypes()) ours.Add(type.Name);
        foreach (string skill in DirAccess.GetDirectoriesAt(to))
        {
            string text = Godot.FileAccess.GetFileAsString(to.PathJoin(skill).PathJoin("SKILL.md"));
            Check(skill.StartsWith("rupture-godot", System.StringComparison.Ordinal), $"{skill} says for which engine it is");
            Check(text.StartsWith($"---\nname: {skill}\ndescription: ", System.StringComparison.Ordinal), $"an agent can read what {skill} is for");
            foreach (System.Text.RegularExpressions.Match name in OurNames().Matches(text)) Check(ours.Contains(name.Value.TrimEnd('s')) || ours.Contains(name.Value), $"{skill} names what there is: {name.Value}");
        }
    }

    /// <summary>The skills' copies under the names they had before go, and nothing that is somebody's own.</summary>
    [Test]
    public static void OldSkillsAreTakenAway()
    {
        string to = OwnFile("skills-before");
        string[] old = ["rupture", "rupture-breakable-object", "rupture-buildings", "rupture-heat", "rupture-impact", "rupture-scene", "rupture-troubleshooting", "rupture-weapons"];
        foreach (string name in old) Skill(to, name, $"---\nname: {name}\ndescription: Work with Rupture in Godot.\n---\n");
        Skill(to, "rupture-something", "---\nname: rupture-something\ndescription: Work with Rupture in Godot.\n---\n");
        Check(RuptureSkills.Install(to) == 8, "all eight are copied");
        foreach (string name in old) Check(!DirAccess.DirExistsAbsolute(to.PathJoin(name)), $"{name} is gone");
        Check(Stays(to, "rupture-something") && Stays(to, "rupture-godot") && DirAccess.GetDirectoriesAt(to).Length == 9, "a folder of somebody's own stays");

        Skill(to, "rupture", "---\nname: rupture\ndescription: My own notes.\n---\n");
        Skill(to, "rupture-scene", "---\nname: my-scene\ndescription: Rupture in Godot.\n---\n");
        Skill(to, "rupture-impact", "---\nname: rupture-impact\ndescription: Rupture in Unity.\n---\n");
        Skill(to, "rupture-heat", "---\nname: rupture-heat\ndescription: Rupture in Godot.\n---\n");
        System.IO.File.WriteAllText(to.PathJoin("rupture-heat").PathJoin("notes.md"), "mine");
        RuptureSkills.Install(to);
        foreach (string name in new[] { "rupture", "rupture-scene", "rupture-impact", "rupture-heat" }) Check(Stays(to, name), $"{name} is not Rupture's own or holds something else: it stays");
        System.IO.Directory.Delete(to, true);
    }

    static bool Stays(string folder, string skill) => System.IO.File.Exists(folder.PathJoin(skill).PathJoin("SKILL.md"));

    static void Skill(string folder, string name, string text)
    {
        System.IO.Directory.CreateDirectory(folder.PathJoin(name));
        System.IO.File.WriteAllText(folder.PathJoin(name).PathJoin("SKILL.md"), text);
    }

    [System.Text.RegularExpressions.GeneratedRegex("Rupture[A-Z][A-Za-z]+")]
    private static partial System.Text.RegularExpressions.Regex OurNames();

    /// <summary>The small debris follows the node that is in the scene.</summary>
    [Test]
    public async Task SmallDebrisDoesAsItsNodeSays()
    {
        Ground();
        var debris = new RuptureSmallDebris();
        debris.Set("capacity", 100);
        debris.Set("reserve", 0);
        AddChild(debris);
        await Steps(2);
        RuptureSmallDebris.Throw(new Vector3(0f, 2f, 0f), Vector3.Up, 400, new StandardMaterial3D());
        await Steps(5);
        Check(RuptureSmallDebris.Active is > 50 and <= 100, $"no more than it may have: {RuptureSmallDebris.Active}");
        int before = UnityEngine.Many.all.Sum(one => one.Shown);
        RuptureLimits.RestoreAll();
        await Steps(2);
        Check(before > 50 && UnityEngine.Many.all.Sum(one => one.Shown) <= before - 50, "it is off the screen as well once all is put back");
    }

    /// <summary>A game written in GDScript can do all of it: the calls, settings and signals of the manual's page on scripts.</summary>
    [Test]
    public async Task GameInGdscriptUsesIt()
    {
        Ground();
        var game = new Node3D();
        game.SetScript(GD.Load(FromGdscript));
        game = (Node3D)InstanceFromId(game.GetInstanceId());
        AddChild(game);
        var wrong = new ErrorCount();
        OS.AddLogger(wrong);
        bool done = false;
        game.Connect("done", Callable.From(() => done = true));
        game.Call("run");
        await Until(() => done || wrong.All.Count > 0, "the script came to its end");
        OS.RemoveLogger(wrong);
        Check(wrong.All.Count == 0, string.Join("; ", wrong.All));
        string[] said = game.Get("wrong").AsStringArray();
        Check(said.Length == 0, string.Join("; ", said));
    }
}
