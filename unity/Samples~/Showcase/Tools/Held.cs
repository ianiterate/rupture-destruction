using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The gun in the hands of whoever walks. It is seen where their hands are, comes up as it is taken, sways as they go, and kicks as it fires.</summary>
    public sealed class Held : MonoBehaviour
    {
        const float Below = 0.32f, FlameTime = 0.045f;      // m, s
        const int Readies = 60;     // frames

        static readonly int seed = Shader.PropertyToID("_Seed"), age = Shader.PropertyToID("_Age");

        Grip grip;
        Eye eye;
        MeshFilter shape;
        Transform flame;
        Material flare;
        ParticleSystem smoke;
        Cases cases;
        MeshRenderer look, fire;
        float back, low, burns, steps;
        int shots, comes;

        /// <summary>Puts it there, with nothing in it.</summary>
        /// <param name="eye">The camera it goes with.</param>
        internal static Held Put(Eye eye)
        {
            var made = Made.Of<Held>(eye.transform, "Held");
            made.eye = eye;
            made.shape = made.gameObject.AddComponent<MeshFilter>();
            made.look = made.gameObject.AddComponent<MeshRenderer>();
            made.look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.flare = new Material(Stores.Look("Flare")) { name = "Flare", hideFlags = HideFlags.DontSave };
            made.flame = Made.Place(made.transform, "Flame");
            made.flame.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            made.fire = made.flame.gameObject.AddComponent<MeshRenderer>();
            (made.fire.sharedMaterial, made.fire.shadowCastingMode, made.fire.enabled) = (made.flare, UnityEngine.Rendering.ShadowCastingMode.Off, false);
            made.smoke = Puffs.Make(made.transform, "Smoke", new Cloud
            {
                Look = "Smoke", Count = 40, Life = 0.9f, Spread = 10f, Speed = (0.4f, 1.6f), Drag = 3f, Rises = 0.5f, Size = (0.05f, 0.11f), Grows = (0.4f, 2.4f), Stays = true,
                Colours = new Color[] { new(0.6f, 0.6f, 0.6f, 0.2f), new(0.6f, 0.6f, 0.6f, 0.08f), new(0.6f, 0.6f, 0.6f, 0f) },
            });
            var comes = made.smoke.emission;
            comes.enabled = false;
            made.cases = Cases.Put(made.transform, Made.Place(eye.transform.parent, "Floor of the cases"));
            made.gameObject.SetActive(false);
            return made;
        }

        /// <summary>Takes a gun in hand.</summary>
        /// <param name="what">It; null for none.</param>
        internal void Take(Grip what)
        {
            (grip, low, back, burns, comes) = (what, Below, 0f, 0f, Readies);
            gameObject.SetActive(grip != null);
            if (grip == null) return;
            shape.sharedMesh = Stores.Get<Mesh>(grip.Model);
            look.sharedMaterials = grip.Looks;
            flame.localPosition = smoke.transform.localPosition = grip.Muzzle;
            cases.transform.localPosition = grip.Port ?? Vector3.zero;
            Move(0f);
        }

        /// <summary>Has all that is seen of a shot ready before the first one, which would else hold up the picture.</summary>
        /// <param name="impacts">What shows its hits.</param>
        internal void Ready(Impacts impacts)
        {
            var at = eye.transform.TransformPoint(Vector3.forward);
            impacts.Ready(at);
            smoke.Ready(at);
            cases.Ready(at);
            Tracer.Ready(eye.transform);
        }

        /// <summary>A shot: it kicks, and flares at its muzzle.</summary>
        /// <param name="aim">Where the eyes look.</param>
        /// <returns>Where the round leaves it.</returns>
        internal Vector3 Fire(in Aim aim)
        {
            shots++;
            (back, burns) = (grip.Push, FlameTime);
            flare.SetFloat(seed, shots * 1.37f % 40f);
            smoke.Emit(2);
            if (grip.Port != null) cases.One();
            eye.Walker.Kick(new Vector2(shots % 2 == 0 ? 0.25f : -0.25f, 1f) * grip.Kick);
            // (With the muzzle in a wall, or against it, the round leaves from the eyes.)
            var muzzle = transform.TransformPoint(grip.Muzzle);
            bool near = aim.Met && Vector3.Distance(aim.From, aim.Point) < 1.5f;
            return near || Physics.Linecast(aim.From, muzzle, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? aim.From + aim.Way * 0.05f : muzzle;
        }

        /// <summary>What was thrown does not strike whoever threw it.</summary>
        /// <param name="what">It, on its way.</param>
        internal void Spare(Rigidbody what)
        {
            if (what.TryGetComponent<Collider>(out var one)) Physics.IgnoreCollision(one, eye.Walker.Body);
        }

        void LateUpdate() => Move(Clock.Real);

        void Move(float time)
        {
            var walker = eye.Walker;
            look.enabled = walker && !eye.Flies;
            if (!walker) return;
            back = Mathf.Lerp(back, 0f, 1f - Mathf.Exp(-14f * time));
            low = Mathf.Lerp(low, 0f, 1f - Mathf.Exp(-9f * time));
            float close = 1f - (walker.Sees - Walker.Close) / (Walker.Wide - Walker.Close);
            burns -= time;
            float pace = walker.Pace;
            steps += time * Mathf.Lerp(1.2f, 11f, pace);
            var sway = new Vector3(Mathf.Sin(steps), -Mathf.Abs(Mathf.Cos(steps)), 0f) * Mathf.Lerp(0.0012f, 0.012f, pace);
            transform.SetLocalPositionAndRotation(grip.At + sway + new Vector3(0f, -low, -back) + close * new Vector3(0.03f, -0.045f, 0f), Quaternion.Euler(-back * 40f + Mathf.Max(0f, low) * 100f, 0f, sway.x * 60f));
            // (Just after a gun was taken its fire is there too, too small to see: it is ready before the first shot.)
            bool speck = burns <= 0f && comes-- > 0;
            fire.enabled = speck || burns > 0f;
            // (Looked at closely all of it would be larger: the gun gives way, and its fire stays as large as it was.)
            flame.localScale = Vector3.one * (speck ? 0.0005f : grip.Flare * walker.Sees / Walker.Wide);
            if (burns > 0f) flare.SetFloat(age, 1f - burns / FlameTime);
        }

        void OnDestroy() => Destroy(flare);
    }
}
