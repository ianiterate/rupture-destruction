#if TOOLS
using System;
using System.Linq;
using Godot;
using Rupture.EditorSide;

namespace Rupture.Showcase;

/// <summary>Writes options/words.json: what the options do that only Rupture's source says. Run the scene options/words_page.tscn after changing one.</summary>
public partial class WordsPage : Node
{
    /// <summary>The page as it should be now.</summary>
    /// <returns>JSON.</returns>
    public static string Text()
    {
        var all = new Godot.Collections.Dictionary();
        var kinds = typeof(RuptureNode).Assembly.GetTypes().Where(one => one.Namespace == nameof(Rupture) && !one.IsAbstract && one.IsDefined(typeof(GlobalClassAttribute), false));
        foreach (var kind in kinds.OrderBy(one => one.Name, StringComparer.Ordinal))
        {
            var made = (GodotObject)Activator.CreateInstance(kind);
            foreach (string name in made.GetPropertyList().Select(one => one["name"].AsString()))
                if (SourceWords.Of(made, name) is { Length: > 0 } says) all[$"{kind.Name}.{name}"] = says;
            if (made is Node node) node.Free();
        }

        return Json.Stringify(all, "  ", true) + "\n";
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath(OptionWords.Kept), Text());
        GetTree().Quit();
    }
}
#endif
