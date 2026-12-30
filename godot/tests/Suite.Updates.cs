#if TOOLS
using System.Collections.Generic;
using System.Threading.Tasks;
using Rupture.Editor;

namespace Rupture.Tests;

/// <content>The look for a newer version. What it works out is tested with the Unity version, UpdateTests.</content>
public partial class Suite
{
    sealed class Kept : IUpdateNotes
    {
        readonly Dictionary<string, string> all = [];

        public string Read(string name) => all.TryGetValue(name, out string text) ? text : string.Empty;

        public void Write(string name, string text) => all[name] = text;
    }

    /// <summary>It reads the addon's own plugin.cfg, and tells of a newer version once.</summary>
    [Test]
    public static async Task UpdatesAreToldOnce()
    {
        string own = UpdateCheck.VersionIn(Godot.FileAccess.GetFileAsString("res:" + "//addons/rupture/plugin.cfg"));
        Check(own != null, "the addon names its version");
        var now = System.DateTime.UtcNow;
        var same = new UpdateCheck(own, new Kept(), () => Task.FromResult($"version=\"{own}\"\n"));
        Check(same.IsDue(now) && await same.Look(now) && !same.IsBehind && !same.TellOnce() && !same.IsDue(now), $"nothing to tell of the version one has: {same.Words}");
        var behind = new UpdateCheck(own, new Kept(), () => Task.FromResult("version=\"99.0.0\"\n"));
        Check(await behind.Look(now) && behind.TellOnce() && !behind.TellOnce(), $"a newer one is told of once: {behind.Words}");
    }
}
#endif
