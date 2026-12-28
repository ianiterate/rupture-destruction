// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture
{
    /// <summary>The light that a glowing object throws on what is round it: one point, without shadows. Made when it is first needed.</summary>
    sealed class GlowLight
    {
        readonly HideFlags flags;
        Light light;

        /// <summary>Initializes a new instance of the <see cref="GlowLight"/> class.</summary>
        /// <param name="flags">How it stands in the scene: hidden, for a preview.</param>
        internal GlowLight(HideFlags flags = HideFlags.None) => this.flags = flags;

        /// <summary>Shines as what it belongs to glows now, or not at all.</summary>
        /// <param name="hot">What glows. Null: nothing does.</param>
        /// <param name="strength">1 as usual.</param>
        /// <param name="name">What its object is called.</param>
        /// <param name="scene">The scene it belongs in.</param>
        internal void Show(HotMesh hot, float strength, string name, Scene scene)
        {
            if (hot == null || !hot.TryGetLight(strength, out Vector3 at, out Color colour, out float bright, out float reach))
            {
                if (light) light.enabled = false;
                return;
            }
            if (!light)
            {
                // (Not under the object: that may be scaled, or switched off and on.)
                var go = new GameObject(name + " glow") { hideFlags = flags };
                if (flags == HideFlags.None) SceneManager.MoveGameObjectToScene(go, scene);
                light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
            }
            light.enabled = true;
            light.transform.position = at;
            light.color = colour; light.intensity = bright; light.range = reach;
        }

        /// <summary>Takes the light out of the scene.</summary>
        internal void Remove()
        {
            if (light) Disposal.Destroy(light.gameObject);
        }
    }
}
