using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The gun in the hands of whoever walks. It is seen where their hands are, comes up as it is taken, sways as they go, and kicks as it fires.</summary>
    public sealed class Held : MonoBehaviour
    {
        const float Below = 0.32f, FlameTime = 0.045f;      // m, s

        Grip grip;
        Eye eye;
        MeshFilter shape, flame;
        MeshRenderer look, fire;
        float back, low, burns, steps;
        int shots;

        /// <summary>Puts it there, with nothing in it.</summary>
        /// <param name="eye">The camera it goes with.</param>
        internal static Held Put(Eye eye)
        {
            var made = Made.Of<Held>(eye.transform, "Held");
            made.eye = eye;
            made.shape = made.gameObject.AddComponent<MeshFilter>();
            made.look = made.gameObject.AddComponent<MeshRenderer>();
            made.look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.flame = Made.Of<MeshFilter>(made.transform, "Flame");
            made.flame.sharedMesh = Star.Make();
            made.fire = made.flame.gameObject.AddComponent<MeshRenderer>();
            (made.fire.sharedMaterial, made.fire.shadowCastingMode, made.fire.enabled) = (Stores.Look("Haze"), UnityEngine.Rendering.ShadowCastingMode.Off, false);
            made.gameObject.SetActive(false);
            return made;
        }

        /// <summary>Takes a gun in hand.</summary>
        /// <param name="what">It; null for none.</param>
        internal void Take(Grip what)
        {
            (grip, low, back, burns) = (what, Below, 0f, 0f);
            gameObject.SetActive(grip != null);
            if (grip == null) return;
            shape.sharedMesh = Stores.Get<Mesh>(grip.Model);
            look.sharedMaterials = grip.Looks;
            flame.transform.localPosition = grip.Muzzle;
            Move(0f);
        }

        /// <summary>A shot: it kicks, and flares at its muzzle.</summary>
        /// <param name="aim">Where the eyes look.</param>
        /// <returns>Where the round leaves it.</returns>
        internal Vector3 Fire(in Aim aim)
        {
            shots++;
            (back, burns) = (grip.Push, FlameTime);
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
            fire.enabled = burns > 0f;
            // (Looked at closely all of it would be larger: the gun gives way, and its fire stays as large as it was.)
            flame.transform.localScale = Vector3.one * (grip.Flare * walker.Sees / Walker.Wide);
            flame.transform.localRotation = Quaternion.Euler(0f, 0f, shots * 137f);
        }
    }
}
