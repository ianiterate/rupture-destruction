using System;
using System.Collections.Generic;

namespace Rupture.Showcase
{
    /// <summary>All chapters, in the order of the list and of the bays.</summary>
    static class Chapters
    {
        /// <summary>One line of that list.</summary>
        internal sealed class Entry
        {
            /// <summary>Initializes a new instance of the <see cref="Entry"/> class.</summary>
            /// <param name="name">Its name.</param>
            /// <param name="says">What it shows, in a sentence.</param>
            /// <param name="kind">The chapter itself.</param>
            internal Entry(string name, string says, Type kind) => (Name, Says, Kind) = (name, says, kind);

            /// <summary>Its name.</summary>
            internal string Name { get; }

            /// <summary>What it shows, in a sentence.</summary>
            internal string Says { get; }

            /// <summary>The chapter itself.</summary>
            internal Type Kind { get; }
        }

        /// <summary>They.</summary>
        internal static IReadOnlyList<Entry> All { get; } = new Entry[]
        {
            new("Break", "One component on a mesh, and it breaks where it is struck. Nothing was prepared: each is cut as the hall opens.", typeof(BreakChapter)),
            new("Patterns", "Twelve ways to cut a mesh. Set one of your own on the large slab, and it is cut again at once.", typeof(PatternsChapter)),
            new("Glass", "Glass breaks in a web of rings and rays round where it is hit. Laminated glass stays in its frame.", typeof(GlassChapter)),
            new("Cut", "Draw a laser across, push a saw in, carve a shape out. Each part can be cut and broken again.", typeof(CutChapter)),
            new("Marks and dents", "What does not break yet shows what it went through. Marks stay on their piece when it breaks off.", typeof(MarksChapter)),
            new("Fire", "Heat makes steel soft. It sags, melts from the side the heat comes from, and in a building it carries less and less.", typeof(FireChapter)),
            new("Buildings", "A brick house of thousands of bonded pieces. Nothing about its fall is animated: take away what carries it and it comes down.", typeof(BuildingsChapter)),
            new("Loads", "What every part carries, live. Take a column away and its load goes to those beside it, until one is asked for too much.", typeof(LoadsChapter)),
            new("Blasts and wind", "A blast breaks what it sees. What stands behind a wall is shielded. Wind takes along what is loose.", typeof(BlastChapter)),
            new("Fields", "A zone does something to all that is in it: a wave that runs through, a quake that finds the building that sways at its rate.", typeof(FieldsChapter)),
            new("Rubble", "Dust, chips and hundreds of falling parts, kept within the limits you set.", typeof(RubbleChapter)),
            new("Replay", "All that breaks is recorded. See it again from the first crack to the last stone, slowly, backwards, or draw along the line.", typeof(ReplayChapter)),
            new("Playground", "Every tool at once, and a dozer. Drive it out of the bay: the rest of the hall breaks as well.", typeof(PlaygroundChapter)),
            new("Shooting range", "Walk in and shoot. What a shot does follows from the blow and the material: brick is marked, glass stars, steel dents.", typeof(RangeChapter)),
        };
    }
}
