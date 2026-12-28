using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A wrecking ball, thrown where the mouse points.</summary>
    public sealed class BallTool : HandTool
    {
        const float Life = 14f;     // s

        /// <summary>What it weighs, kg.</summary>
        [Range(50f, 40000f)]
        [Tooltip("What the ball weighs, kg. The heavier it is, the more it takes along before it stops: it breaks things by its own weight and speed.")]
        public float mass = 6000f;
        /// <summary>How large it is, m.</summary>
        [Range(0.1f, 2f)]
        [Tooltip("The ball's radius, m. A small one goes through, a large one takes a whole wall along.")]
        public float radius = 0.9f;
        /// <summary>How fast it goes, m/s.</summary>
        [Range(5f, 90f)]
        [Tooltip("How fast it is thrown, m/s.")]
        public float speed = 27f;

        Shape look;

        /// <inheritdoc />
        internal override string Title => "Ball";

        /// <inheritdoc />
        internal override string Hint => "Click: throw it";

        /// <inheritdoc />
        private protected override string[] First => new[] { nameof(mass), nameof(radius), nameof(speed) };

        void Awake() => look = new Shape().Turn(Stores.Look("Iron"), Stock.Ball(1f, 32), 64);

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            // (From under the camera and a way ahead of it, or it would fill the picture.)
            float ahead = Mathf.Min(5f + radius * 2f, Vector3.Distance(aim.From, aim.Point) * 0.5f);
            var from = aim.From + aim.Way * ahead + Vector3.down * (0.8f + radius);
            from.y = Mathf.Max(from.y, radius + 0.05f);
            var ball = Thrown.Make("Ball", mass, from, Life);
            ball.gameObject.AddComponent<SphereCollider>().radius = radius;
            look.Under(ball.transform, "Look").transform.localScale = Vector3.one * radius;
            ball.gameObject.AddComponent<RuptureProjectile>();
            ball.gameObject.AddComponent<Thud>().By = In.Common.Sounds;
            // (Thrown to arrive there: the drop on the way is made up for.)
            float time = Mathf.Max(Vector3.Distance(aim.Point, from) / speed, 0.02f);
            Thrown.Throw(ball, (aim.Point - from) / time - Physics.gravity * (0.5f * time));
        }
    }
}
