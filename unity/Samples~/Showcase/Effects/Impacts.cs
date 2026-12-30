using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// What is seen where a bullet hits: dust and chips in the colour of what it hit, splinters of timber, sparks off steel, glitter of glass.
    /// All hits share a few clouds of particles, so that a burst costs no more than a single shot.
    /// </summary>
    public sealed class Impacts : MonoBehaviour
    {
        /// <summary>Layers whose things a bullet does not meet.</summary>
        internal const int Unseen = 1 << 2;

        const int Most = 220;
        static readonly HashSet<string> metals = new() { "Steel", "Iron", "Bright" };       // looks

        readonly Dictionary<string, (ParticleSystem Of, int Count)[]> all = new();
        Flash flash;

        void Awake()
        {
            Color concrete = new(0.95f, 0.92f, 0.86f), brick = new(0.85f, 0.5f, 0.38f), wood = new(0.42f, 0.27f, 0.14f), glass = new(0.7f, 0.82f, 0.85f);
            all["Concrete"] = new[] { (Dust("Concrete dust", concrete, 0.7f), 12), (Jet("Concrete jet", concrete), 7), (Chips("Concrete chips", concrete * 0.4f), 12) };
            all["Brick"] = new[] { (Dust("Brick dust", brick, 0.7f), 12), (Jet("Brick jet", brick), 7), (Chips("Brick chips", brick * 0.45f), 14) };
            all["Timber"] = new[] { (Dust("Wood dust", wood * 1.35f, 0.5f), 7), (Jet("Wood jet", wood * 1.5f), 6), (Splinters(wood), 18) };
            all["Glass"] = new[] { (Dust("Glass dust", glass, 0.2f), 4), (Glitter(), 18) };
            all["Steel"] = new[] { (Sparks(), 20), (Jet("Steel smoke", new Color(0.3f, 0.3f, 0.3f)), 3) };
            flash = Made.Of<Flash>(transform, "Flash");
        }

        /// <summary>Has all their looks ready before the first hit, which would else hold up the picture.</summary>
        /// <param name="at">A point in sight.</param>
        internal void Ready(Vector3 at)
        {
            foreach (var kind in all.Values)
                foreach (var (cloud, _) in kind) cloud.Ready(at);
        }

        /// <summary>Something was hit.</summary>
        /// <param name="hit">What and where.</param>
        internal void At(RaycastHit hit)
        {
            string kind = KindOf(hit);
            transform.SetPositionAndRotation(hit.point + hit.normal * 0.02f, Quaternion.LookRotation(hit.normal, Mathf.Abs(hit.normal.y) > 0.99f ? Vector3.forward : Vector3.up));
            foreach (var (cloud, count) in all[kind]) cloud.Emit(count);
            if (kind == "Steel") flash.At(hit.point + hit.normal * 0.15f, 0.7f, 2.5f, 0.05f);
        }

        // (What is only there to hold something up, or a part of the hall, is what it looks like.)
        string KindOf(RaycastHit hit)
        {
            if (!hit.collider) return "Concrete";
            if (hit.collider.GetComponentInParent<DentableObject>()) return "Steel";
            var matter = RuptureMaterial.Of(hit);
            if (matter) return matter.behaviour == BreakBehaviour.Ductile ? "Steel" : all.ContainsKey(matter.name) ? matter.name : "Concrete";
            string look = hit.collider.TryGetComponent<MeshRenderer>(out var shown) && shown.sharedMaterial ? shown.sharedMaterial.name : hit.collider.name;
            return metals.Contains(look) ? "Steel" : "Concrete";
        }

        // They come only when they are told to, and stay where they came from.
        ParticleSystem Cloud(string name, Cloud how, float stretched = 0f)
        {
            (how.Count, how.Stays) = (Most, true);
            var made = Puffs.Make(transform, name, how);
            var comes = made.emission;
            comes.enabled = false;
            if (stretched <= 0f) return made;
            var drawn = made.GetComponent<ParticleSystemRenderer>();
            (drawn.renderMode, drawn.lengthScale, drawn.velocityScale) = (ParticleSystemRenderMode.Stretch, 1f, stretched);
            return made;
        }

        static Color Of(Color colour, float covers) => new(colour.r, colour.g, colour.b, covers);

        ParticleSystem Dust(string name, Color colour, float covers) => Cloud(name, new Cloud
        {
            Look = "Smoke", Life = 1.1f, Spread = 50f, Speed = (0.3f, 2.4f), Drag = 3.2f, Rises = 0.12f, Size = (0.25f, 0.7f), Grows = (0.3f, 1.7f),
            Colours = new[] { Of(colour, covers), Of(colour, covers * 0.6f), Of(colour, covers * 0.2f), Of(colour, 0f) },
        });

        ParticleSystem Jet(string name, Color colour) => Cloud(name, new Cloud
        {
            Look = "Smoke", Life = 0.45f, Spread = 14f, Speed = (2f, 7.5f), Drag = 6f, Size = (0.08f, 0.2f), Grows = (0.5f, 2.2f),
            Colours = new[] { Of(colour, 0.75f), Of(colour, 0.4f), Of(colour, 0f) },
        });

        ParticleSystem Chips(string name, Color colour) => Cloud(name, new Cloud
        {
            Look = "Smoke", Life = 0.9f, Spread = 55f, Speed = (1.5f, 6.5f), Rises = -9.8f, Size = (0.02f, 0.07f), Colours = new[] { Of(colour, 1f), Of(colour, 1f), Of(colour, 0f) },
        });

        ParticleSystem Splinters(Color colour) => Cloud("Splinters", new Cloud
        {
            Look = "Smoke", Life = 0.85f, Spread = 48f, Speed = (1.5f, 6f), Rises = -9.8f, Size = (0.02f, 0.045f), Colours = new[] { Of(colour * 1.3f, 1f), Of(colour, 1f), Of(colour, 0f) },
        }, 0.035f);

        ParticleSystem Glitter() => Cloud("Glitter", new Cloud
        {
            Life = 0.8f, Spread = 60f, Speed = (1f, 5f), Rises = -9.8f, Size = (0.02f, 0.05f), Colours = new Color[] { new(1.6f, 2f, 2.1f, 1f), new(0.7f, 0.9f, 1f, 0.8f), new(0.3f, 0.4f, 0.45f, 0f) },
        });

        ParticleSystem Sparks() => Cloud("Sparks", new Cloud
        {
            Life = 0.4f, Spread = 62f, Speed = (3f, 13f), Drag = 1.2f, Rises = -9.8f, Size = (0.014f, 0.03f), Colours = new Color[] { new(11f, 7f, 3f, 1f), new(7f, 2.4f, 0.5f, 1f), new(1.5f, 0.2f, 0f, 0f) },
        }, 0.03f);
    }
}
