using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Grenades for whoever walks: each flies in an arc and goes off on what it meets. Its blast is a bomb of Rupture's.</summary>
    public sealed class GrenadeTool : HandTool
    {
        const float Speed = 38f, Mass = 0.3f, Wide = 0.045f, Every = 0.55f, Life = 8f;       // m/s, kg, m, s, s

        RuptureBomb bomb;
        Explosion look;
        Shape shape;
        Flash flash;
        Grip grip;
        float ready;

        /// <inheritdoc />
        internal override string Title => "Grenade";

        /// <inheritdoc />
        internal override string Hint => "Click: fire";

        /// <inheritdoc />
        internal override Grip Grip => grip ??= new Grip
        {
            Model = "Launcher", Looks = new[] { Paints.Gun, Stores.Look("Orange"), Paints.Rubber },
            At = new Vector3(0.155f, -0.225f, 0.33f), Muzzle = new Vector3(0f, 0.092f, 0.45f), Kick = 1.8f, Push = 0.06f, Flare = 0.22f,
        };

        /// <inheritdoc />
        private protected override object Works => bomb;

        /// <inheritdoc />
        private protected override string[] First => new[] { "energy", "options.radius", "options.falloff", "options.chaos" };

        void Awake()
        {
            bomb = Made.Of<RuptureBomb>(transform, "Bomb", default, one => (one.energy, one.options.radius) = (9e5f, 2.4f));
            look = Made.Of<Explosion>(transform, "Explosion");
            flash = Made.Of<Flash>(transform, "Flash");
            shape = new Shape().Turn(Stores.Look("Bright"), Stock.Ball(Wide / 2f, 12), 20);
            bomb.Exploded += (_, _) => look.At(bomb.transform.position, bomb.Radius);
        }

        /// <inheritdoc />
        internal override void Press(in Aim aim)
        {
            if (Time.unscaledTime < ready) return;
            ready = Time.unscaledTime + Every;
            var body = Thrown.Make("Grenade", Mass, aim.From, Life);
            var solid = body.gameObject.AddComponent<SphereCollider>();
            solid.radius = Wide / 2f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;     // (or it would fly through a thin wall)
            var from = Leaves(aim);
            body.transform.position = from;
            shape.Under(body.transform, "Look");
            body.gameObject.AddComponent<Grenade>().Met = GoOff;
            Throw(body, Lob(aim.Point - from) * Speed);
            In.Common.Sounds.Play("grenade", from, 0.5f, 0.04f);
            flash.At(from, 2f, 4f, 0.05f);
        }

        /// <inheritdoc />
        internal override void Clear() => look.Clear();

        // Thrown so high that it comes down where one aims; as far as it can when that is farther.
        static Vector3 Lob(Vector3 way)
        {
            float far = new Vector2(way.x, way.z).magnitude, fall = -Physics.gravity.y, square = Speed * Speed;
            float root = square * square - fall * (fall * far * far + 2f * way.y * square);
            if (far < 0.5f) return way.normalized;
            float slope = root < 0f ? 1f : (square - Mathf.Sqrt(root)) / (fall * far);
            return new Vector3(way.x / far, slope, way.z / far).normalized;
        }

        void GoOff(Vector3 at)
        {
            bomb.transform.position = at;
            bomb.Explode();
            float near = Vector3.Distance(at, In.Common.Eye.transform.position);
            In.Common.Eye.Shake(Mathf.Clamp01(6f / Mathf.Max(near, 1f)));
        }
    }
}
