using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// A gun held in view. What it fires is a real body: a bullet with a <see cref="RuptureProjectile"/>, which breaks what it
    /// has the energy for and leaves its mark on the rest, or a grenade that ends in a <see cref="RuptureBlast"/>.
    /// </summary>
    public class DemoGun : MonoBehaviour
    {
        /// <summary>Its name, as shown on screen.</summary>
        [Tooltip("Its name, as shown on screen.")]
        public string title = "Rifle";
        /// <summary>A line on what it does.</summary>
        [Tooltip("A line on what it does.")]
        public string about = "";

        /// <summary>How thick its round is, m.</summary>
        [Header("The round")]
        [Tooltip("How thick its round is, m.")]
        public float calibre = 0.012f;
        /// <summary>What its round weighs, kg.</summary>
        [Tooltip("What its round weighs, kg.")]
        public float mass = 0.02f;
        /// <summary>How fast its round leaves, m/s.</summary>
        [Tooltip("How fast its round leaves, m/s.")]
        public float speed = 400f;
        /// <summary>Energy of the blast its round ends in, J. 0: none, it is a bullet.</summary>
        [Tooltip("Energy of the blast its round ends in, J. 0: none, it is a bullet.")]
        public float blast;
        /// <summary>Rounds a second while the trigger is held.</summary>
        [Tooltip("Rounds a second while the trigger is held.")]
        public float rate = 10f;
        /// <summary>How far rounds stray from where it points, degrees.</summary>
        [Tooltip("How far rounds stray from where it points, degrees.")]
        public float spread = 0.35f;

        /// <summary>Where its round leaves.</summary>
        [Header("How it looks")]
        [Tooltip("Where its round leaves.")]
        public Transform muzzle;
        /// <summary>The light of a shot.</summary>
        [Tooltip("The light of a shot.")]
        public Light flash;
        /// <summary>The fire of a shot.</summary>
        [Tooltip("The fire of a shot.")]
        public Renderer fire;
        /// <summary>What its round is drawn with.</summary>
        [Tooltip("What its round is drawn with.")]
        public Material round;
        /// <summary>What the streak behind its round is drawn with.</summary>
        [Tooltip("What the streak behind its round is drawn with.")]
        public Material streak;
        /// <summary>How far a shot throws up the view, degrees.</summary>
        [Tooltip("How far a shot throws up the view, degrees.")]
        public float kick = 0.5f;
        /// <summary>How far a shot pushes the gun back, m.</summary>
        [Tooltip("How far a shot pushes the gun back, m.")]
        public float push = 0.04f;

        /// <summary>How many rounds it has fired.</summary>
        public int Fired { get; private set; }

        const float FlashTime = 0.05f;      // s

        Vector3 held;           // where it is held, in the camera's space
        float back, sway, sinceShot = 10f, brightness;
        AudioSource voice;

        void Awake()
        {
            held = transform.localPosition;
            brightness = flash ? flash.intensity : 0f;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.clip = blast > 0f ? DemoNoise.Thump : calibre > 0.02f ? DemoNoise.HeavyShot : DemoNoise.Shot;
        }

        void OnEnable()
        {
            // (Brought up from below.)
            back = 0f;
            sway = -0.25f;
            sinceShot = Mathf.Max(sinceShot, 1f);
            Shine();
        }

        /// <summary>Whether it is ready for the next round.</summary>
        public bool IsReady => sinceShot * rate >= 1f;

        /// <summary>Fires a round at what is in the middle of the view.</summary>
        /// <param name="eyes">The camera.</param>
        /// <param name="dice">Where the round strays to: any two numbers from -1 to 1.</param>
        /// <returns>The round.</returns>
        public Rigidbody Fire(Transform eyes, Vector2 dice)
        {
            Fired++;
            sinceShot = 0f;
            back = push;
            voice.pitch = 1f + 0.06f * dice.x;
            voice.PlayOneShot(voice.clip);
            Vector3 way = eyes.rotation * Quaternion.Euler(spread * dice.y, spread * dice.x, 0f) * Vector3.forward;
            // From the muzzle to what the eyes see, so that it strikes what the cross is on; from the eyes when the muzzle is in a wall.
            Vector3 at = Physics.Raycast(eyes.position, way, out var hit, 300f) ? hit.point : eyes.position + way * 300f;
            Vector3 from = Physics.Linecast(eyes.position, muzzle.position) || hit.distance is > 0f and < 1.5f ? eyes.position + way * 0.05f : muzzle.position;
            return blast > 0f ? Grenade(from, (at - from).normalized) : Bullet(from, (at - from).normalized);
        }

        Rigidbody Bullet(Vector3 from, Vector3 way)
        {
            var body = Round("Bullet", from, way, calibre, 0.4f);
            body.gameObject.AddComponent<RuptureProjectile>();      // breaks what it is strong enough for, and marks the rest
            Destroy(body.gameObject, 1.5f);
            return body;
        }

        Rigidbody Grenade(Vector3 from, Vector3 way)
        {
            // (Thrown a little up, for it falls on its way.)
            var body = Round("Grenade", from, (way + Vector3.up * 0.03f).normalized, calibre, 0.9f);
            var grenade = body.gameObject.AddComponent<DemoGrenade>();
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;     // or it would fly through a thin wall
            grenade.energy = blast;
            grenade.fire = fire ? fire.sharedMaterial : null;
            Destroy(body.gameObject, 8f);
            return body;
        }

        Rigidbody Round(string name, Vector3 from, Vector3 way, float wide, float streakTime)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.localScale = Vector3.one * wide;
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
            if (round) go.GetComponent<Renderer>().sharedMaterial = round;
            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearVelocity = way * speed;
            if (streak)
            {
                var trail = go.AddComponent<TrailRenderer>();
                trail.sharedMaterial = streak;
                trail.time = Mathf.Min(streakTime, 8f / speed);
                trail.startWidth = Mathf.Max(wide, 0.012f);
                trail.endWidth = 0f;
                trail.startColor = blast > 0f ? new Color(0.9f, 0.88f, 0.85f, 0.5f) : new Color(1f, 0.78f, 0.4f, 0.9f);
                trail.endColor = new Color(trail.startColor.r, trail.startColor.g, trail.startColor.b, 0f);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return body;
        }

        void Update()
        {
            sinceShot += Time.deltaTime;
            back = Mathf.Lerp(back, 0f, 1f - Mathf.Exp(-14f * Time.deltaTime));
            sway = Mathf.Lerp(sway, 0f, 1f - Mathf.Exp(-10f * Time.deltaTime));
            transform.SetLocalPositionAndRotation(held + new Vector3(0f, sway, -back), Quaternion.Euler(-back * 40f + sway * 90f, 0f, 0f));
            Shine();
        }

        void Shine()
        {
            float left = Mathf.Clamp01(1f - sinceShot / FlashTime);
            if (flash)
            {
                flash.enabled = left > 0f;
                flash.intensity = brightness * left;
            }
            if (!fire) return;
            fire.enabled = left > 0f;
            fire.transform.localRotation = Quaternion.Euler(0f, 0f, Fired * 137f);
        }
    }
}
