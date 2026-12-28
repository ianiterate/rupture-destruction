using System.Linq;
using Godot;

namespace Rupture.Demo;

/// <summary>
/// A column that takes several blows before it gives (damage_adds_up), one whose pieces break again when struck (break_again), and three
/// whose pieces leave in different ways (piece_end). Key 1 deals each a blow with <see cref="RuptureObject.ApplyDamage(float, Vector3, Vector3)"/>.
/// </summary>
public partial class DamageDemo : DemoStage
{
    const float Push = 4f;      // m/s

    /// <summary>The share of what breaks an object that key 1 deals it.</summary>
    [Export(PropertyHint.Range, "0.05,1")] public float Blow { get; set; } = 0.34f;

    /// <inheritdoc />
    protected override string Keys => "1  Strike each with a third of what breaks it\n2  Put everything back\nClick  Fire a slug at the mouse";

    /// <inheritdoc />
    protected override string Status => string.Join('\n', Things<RuptureObject>().Select(one => $"{one.Name}: {(one.IsBroken ? "broken" : $"{one.DamageShare:P0} damaged")}"));

    /// <inheritdoc />
    protected override void Act(int key)
    {
        if (key == 1) foreach (var one in Things<RuptureObject>().Where(one => !one.IsBroken)) one.ApplyDamage(one.BreakEnergy * Blow, MiddleOf(one), Ahead * Push);
        if (key == 2) RuptureObject.RestoreAll();
    }
}
