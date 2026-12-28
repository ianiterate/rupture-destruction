using UnityEngine;

namespace Rupture
{
    // The chips: small bits thrown from every break, that fall, bounce and lie for a moment.
    public partial class RuptureDust
    {
        /// <summary>Chips thrown for each cubic metre that breaks (0: none).</summary>
        [Header("Chips")]
        [Min(0f), Tooltip("Chips thrown for each cubic metre that breaks (0: none).")]
        public float chipsPerCubicMetre = 40f;
        /// <summary>The most chips one break throws.</summary>
        [Range(0, 200), Tooltip("The most chips one break throws.")]
        public int mostChipsPerBreak = 30;
        /// <summary>The chips' colour; each is drawn a little lighter or darker.</summary>
        [Tooltip("The chips' colour; each is drawn a little lighter or darker.")]
        public Color chipColour = new(0.62f, 0.60f, 0.57f, 1f);

        /// <summary>How many chips it has thrown.</summary>
        public int ChipsThrown { get; private set; }

        ParticleSystem chips;

        void Chips(Vector3 at, int count, float spread)
        {
            if (count <= 0) return;
            Note(() => Chips(at, count, spread));
            if (!chips) chips = MakeChips();
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < count; i++)
            {
                emit.position = at + dice.InBall() * spread;
                emit.velocity = dice.InBall() * 3f + Vector3.up;
                emit.startSize = dice.Between(0.04f, 0.14f);
                emit.rotation3D = dice.InBall() * 180f;
                emit.startColor = chipColour * dice.Between(0.75f, 1.15f);
                chips.Emit(emit, 1);
            }
            ChipsThrown += count;
        }

        ParticleSystem MakeChips()
        {
            var system = Make("Rupture chips", 6000, DustLook.Chip);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startRotation3D = true;
            main.gravityModifier = 1f;
            var turn = system.rotationOverLifetime;
            turn.enabled = true;
            turn.separateAxes = true;
            turn.x = turn.y = turn.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.quality = ParticleSystemCollisionQuality.Low;
            collision.bounce = 0.2f;
            collision.dampen = 0.6f;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = DustLook.Wedge;
            renderer.alignment = ParticleSystemRenderSpace.World;
            system.Play();
            return system;
        }
    }
}
