using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A rocket that flies where the mouse pointed and goes off on what it meets. Its blast is a bomb of Rupture's.</summary>
    public sealed class RocketTool : HandTool
    {
        const float Speed = 55f;    // m/s

        RuptureBomb bomb;
        Explosion look;
        Shape shape;

        /// <inheritdoc />
        internal override string Title => "Rocket";

        /// <inheritdoc />
        internal override string Hint => "Click: fire";

        /// <inheritdoc />
        private protected override object Works => bomb;

        /// <inheritdoc />
        private protected override string[] First => new[] { "energy", "options.radius", "options.falloff", "options.chaos" };

        void Awake()
        {
            bomb = Made.Of<RuptureBomb>(transform, "Bomb", default, one => (one.energy, one.options.radius) = (3e6f, 3.4f));
            look = Made.Of<Explosion>(transform, "Explosion");
            shape = Rocket.Shape();
            bomb.Exploded += (_, _) => look.At(bomb.transform.position, bomb.Radius);
        }

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            var from = aim.From + aim.Way * 1.4f + aim.Right * 0.4f + Vector3.down * 0.3f;
            In.Common.Sounds.Play("rocket_launch", from, 0.55f);
            var way = aim.Point - from;
            Rocket.Fly(Thrown.transform, new Pose(from, Quaternion.LookRotation(way, Mathf.Abs(way.normalized.y) > 0.98f ? Vector3.right : Vector3.up)), Speed, shape, GoOff);
        }

        /// <inheritdoc />
        internal override void Clear() => look.Clear();

        void GoOff(Vector3 at)
        {
            bomb.transform.position = at;
            bomb.Explode();
            In.Common.Eye.Shake(0.75f);
        }
    }
}
