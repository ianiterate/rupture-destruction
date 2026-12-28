// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Asset that holds generated meshes as sub-assets (written by the building importer).</summary>
#pragma warning disable S2094 // Empty on purpose: a typed asset for meshes to be saved into as sub-assets.
    public class MeshStore : ScriptableObject { }
#pragma warning restore S2094
}
