using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Dust and chips for everything that breaks. One anywhere in the scene is enough: every break puffs dust where it happens,
/// more the more broke, and every blast a larger cloud.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureDustCloud : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureDustCloud"/> class.</summary>
    public RuptureDustCloud() : base(new RuptureDust()) { }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureDust>();

    /// <summary>How many puffs are in the air.</summary>
    public int InTheAir => Component is RuptureDust dust ? dust.InTheAir : 0;
}
