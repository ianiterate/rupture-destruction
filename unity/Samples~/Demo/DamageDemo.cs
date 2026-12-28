using System.Text;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The damage scene: a column that takes several blows before it gives (Damage Adds Up), one whose pieces
    /// break again when struck (Break Again), and three whose pieces leave in different ways (Piece End).
    /// Key 1 deals each a blow of a third of what breaks it, with <see cref="BreakableObject.ApplyDamage"/>.
    /// </summary>
    public class DamageDemo : DemoStage
    {
        /// <summary>The objects key 1 strikes.</summary>
        [Header("Damage")]
        [Tooltip("The objects key 1 strikes.")]
        public BreakableObject[] targets = System.Array.Empty<BreakableObject>();
        /// <summary>The share of an object's breaking energy that key 1 deals it.</summary>
        [Range(0.05f, 1f), Tooltip("The share of an object's breaking energy that key 1 deals it.")]
        public float blow = 0.34f;

        readonly StringBuilder text = new();

        /// <inheritdoc />
        protected override string Keys => "1  Strike each with a third of what breaks it\n2  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status
        {
            get
            {
                text.Clear();
                foreach (var target in targets)
                    if (target && target.damageAddsUp) text.Append(target.name).Append(": ").Append(target.IsBroken ? "broken" : $"{target.DamageShare:P0} damaged").Append('\n');
                return text.ToString().TrimEnd();
            }
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1)
            {
                foreach (var target in targets)
                    if (target && !target.IsBroken) target.ApplyDamage(target.BreakEnergy * blow, target.GetComponent<Renderer>().bounds.center, View.transform.forward * 4f);
            }
            else if (key == 2) BreakableObject.RestoreAll();
        }
    }
}
