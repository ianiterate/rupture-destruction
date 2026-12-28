using System.Collections.Generic;

namespace Rupture.Baked;

/// <summary>One pool for all buildings of the same bake.</summary>
static class MergedPools
{
    static readonly Dictionary<BakedStructure, MergedShapes> all = new();

    // (forCard: whether the graphics card puts them together. Here it always does.)
    internal static MergedShapes Take(BakedStructure s, bool forCard)
    {
        if (!all.TryGetValue(s, out var pool)) all[s] = pool = new MergedShapes(s);
        pool.users++;
        return pool;
    }
    internal static void Give(BakedStructure s, MergedShapes pool)
    {
        if (--pool.users > 0) return;
        all.Remove(s);
        pool.Dispose();
    }
}
