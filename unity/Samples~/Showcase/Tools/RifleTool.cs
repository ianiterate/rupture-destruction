using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A rifle: real bullets, as fast as it fires while the button is held.</summary>
    public class RifleTool : HandTool
    {
        /// <summary>How thick a bullet is, m.</summary>
        [Range(0.005f, 0.06f)]
        [Tooltip("How thick a bullet is, m. Its mark is as large as it is.")]
        public float calibre = 0.012f;
        /// <summary>What a bullet weighs, kg.</summary>
        [Range(0.004f, 1f)]
        [Tooltip("What a bullet weighs, kg. Its weight and speed say what it breaks; what is too strong for it gets a mark.")]
        public float bulletMass = 0.04f;
        /// <summary>How fast a bullet leaves, m/s.</summary>
        [Range(50f, 900f)]
        [Tooltip("How fast a bullet leaves the barrel, m/s.")]
        public float muzzleSpeed = 400f;
        /// <summary>How fast it fires.</summary>
        [Range(60f, 1200f)]
        [Tooltip("How many rounds it fires each minute while the button is held.")]
        public float roundsPerMinute = 540f;
        /// <summary>How far bullets stray, degrees.</summary>
        [Range(0f, 4f)]
        [Tooltip("How far bullets stray from where it points, degrees.")]
        public float spread = 0.35f;
        /// <summary>Whether bullets leave marks.</summary>
        [Tooltip("Whether a bullet leaves a mark on what it strikes and does not break.")]
        public bool leavesMarks = true;

        readonly System.Random dice = new(7);
        Flash flash;
        Grip grip;
        float wait;

        /// <inheritdoc />
        internal override string Title => "Rifle";

        /// <inheritdoc />
        internal override string Hint => "Hold: fire";

        /// <inheritdoc />
        private protected override string[] First => new[] { nameof(muzzleSpeed), nameof(calibre), nameof(bulletMass), nameof(roundsPerMinute), nameof(spread), nameof(leavesMarks) };

        /// <inheritdoc />
        internal override Grip Grip => grip ??= Holds();

        /// <summary>How it is held.</summary>
        private protected virtual Grip Holds() => new()
        {
            Model = "Rifle", Looks = new[] { Paints.Gun, Paints.Rubber, Stores.Look("Orange"), Stores.Look("Glass") },
            At = new Vector3(0.135f, -0.165f, 0.3f), Muzzle = new Vector3(0f, 0.043f, 0.57f), Port = new Vector3(0.012f, 0.05f, 0.02f), Kick = 0.35f, Push = 0.022f, Flare = 0.42f,
        };

        /// <summary>What a shot sounds like: the clip, and how loud.</summary>
        private protected virtual (string Clip, float Loud) Sound => ("rifle", 0.4f);

        /// <summary>It is made.</summary>
        private protected virtual void Awake() => flash = Made.Of<Flash>(transform, "Flash");

        /// <inheritdoc />
        internal override void Press(in Aim aim) => wait = 0f;

        /// <inheritdoc />
        internal override void Hold(in Aim aim, float step)
        {
            for (wait -= step; wait < 0f; wait += 60f / roundsPerMinute) Fire(aim);
        }

        void Fire(in Aim aim)
        {
            var from = Leaves(aim);
            var way = (aim.Point - from).normalized;
            way = (way + (aim.Right * Strays() + Vector3.Cross(way, aim.Right) * Strays()) * (spread * Mathf.Deg2Rad * 0.5f)).normalized;
            var bullet = Thrown.Make("Bullet", bulletMass, from, 1.2f);
            bullet.useGravity = false;
            bullet.transform.rotation = Quaternion.LookRotation(way);
            bullet.gameObject.AddComponent<SphereCollider>().radius = calibre / 2f;
            bullet.gameObject.AddComponent<RuptureProjectile>().leavesMarks = leavesMarks;
            Tracer.Give(bullet, way * muzzleSpeed, In.Common.Impacts);
            Throw(bullet, way * muzzleSpeed);
            In.Common.Sounds.Play(Sound.Clip, from, Sound.Loud, 0.04f);
            flash.At(from + way * 0.3f, 4f, 6f, 0.05f);
        }

        // (Most of them near the middle.)
        float Strays() => (float)(dice.NextDouble() + dice.NextDouble() + dice.NextDouble() - 1.5) * 2f;
    }
}
