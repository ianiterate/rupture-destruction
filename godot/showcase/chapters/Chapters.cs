using System;
using System.Collections.Generic;

namespace Rupture.Showcase;

/// <summary>All chapters, in the order of the list and of the bays.</summary>
static class Chapters
{
    /// <summary>One line of that list.</summary>
    /// <param name="Name">Its name.</param>
    /// <param name="Says">What it shows, in a sentence.</param>
    /// <param name="Make">Makes it.</param>
    internal sealed record Entry(string Name, string Says, Func<Chapter> Make);

    /// <summary>They.</summary>
    internal static IReadOnlyList<Entry> All { get; } =
    [
        new("Break", "One node on a mesh, and it breaks where it is struck. Nothing was prepared: each is cut as the hall opens.", () => new BreakChapter()),
        new("Patterns", "Twelve ways to cut a mesh. Set one of your own on the large slab, and it is cut again at once.", () => new PatternsChapter()),
        new("Glass", "Glass breaks in a web of rings and rays round where it is hit. Laminated glass stays in its frame.", () => new GlassChapter()),
        new("Cut", "Draw a laser across, push a saw in, carve a shape out. Each part can be cut and broken again.", () => new CutChapter()),
        new("Marks and dents", "What does not break yet shows what it went through. Marks stay on their piece when it breaks off.", () => new MarksChapter()),
        new("Fire", "Heat makes steel soft. It sags, melts from the side the heat comes from, and in a building it carries less and less.", () => new FireChapter()),
        new("Buildings", "A brick house of thousands of bonded pieces. Nothing about its fall is animated: take away what carries it and it comes down.", () => new BuildingsChapter()),
        new("Loads", "What every part carries, live. Take a column away and its load goes to those beside it, until one is asked for too much.", () => new LoadsChapter()),
        new("Blasts and wind", "A blast breaks what it sees. What stands behind a wall is shielded. Wind takes along what is loose.", () => new BlastChapter()),
        new("Fields", "A zone does something to all that is in it: a wave that runs through, a quake that finds the building that sways at its rate.", () => new FieldsChapter()),
        new("Rubble", "Dust, chips and hundreds of falling parts, kept within the limits you set.", () => new RubbleChapter()),
        new("Replay", "All that breaks is recorded. See it again from the first crack to the last stone, slowly, backwards, or draw along the line.", () => new ReplayChapter()),
        new("Playground", "Every tool at once, and a dozer. Drive it out of the bay: the rest of the hall breaks as well.", () => new PlaygroundChapter()),
        new("Shooting range", "Walk in and shoot. What a shot does follows from the blow and the material: brick is marked, glass stars, steel dents.", () => new RangeChapter()),
    ];
}
