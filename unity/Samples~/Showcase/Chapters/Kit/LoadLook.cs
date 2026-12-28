using Rupture.Baked;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Showcase
{
    /// <summary>Lays a colour over every part of a building that stands: what it carries now.</summary>
    public sealed class LoadLook : MonoBehaviour
    {
        const float Every = 0.1f, Inside = 0.05f;    // s, m
        const float Light = 0.12f, Usual = 0.3f, Full = 0.75f;   // how solid it is drawn: with no load, with what it was made for, at its limit

        static readonly int colour = Shader.PropertyToID("_BaseColor");
        static readonly Collider[] met = new Collider[16];

        MeshRenderer[] covers;
        MaterialPropertyBlock paint;
        BakedBuilding of;
        Legend legend;
        float due;

        /// <summary>Lays them over it.</summary>
        /// <param name="building">It.</param>
        /// <param name="legend">The colours, from what a part was made for to the most it can carry.</param>
        internal static LoadLook Over(BakedBuilding building, Legend legend)
        {
            var made = Made.Of<LoadLook>(building.transform, "What it carries");
            (made.of, made.legend, made.paint) = (building, legend, new MaterialPropertyBlock());
            var look = Stores.Look("Cover");
            made.covers = System.Array.ConvertAll(building.structure.elements, one =>
            {
                var place = Made.Place(made.transform, one.name, one.toStructure.GetColumn(3)).gameObject;
                place.transform.localRotation = one.toStructure.rotation;
                place.AddComponent<MeshFilter>().sharedMesh = building.structure.shapes[one.shape].whole;
                var drawn = place.AddComponent<MeshRenderer>();
                (drawn.sharedMaterial, drawn.shadowCastingMode, drawn.receiveShadows, drawn.enabled) = (look, ShadowCastingMode.Off, false, false);
                return drawn;
            });
            return made;
        }

        void OnDisable() { foreach (var one in covers) if (one) one.enabled = false; }

        void Update()
        {
            due -= Time.deltaTime;
            if (due > 0f) return;
            due = Every;
            var elements = of.structure.elements;
            for (int i = 0; i < covers.Length; i++)
            {
                var at = of.transform.TransformPoint(elements[i].bounds.center);
                bool stands = Stands(at);
                covers[i].enabled = stands;
                if (!stands) continue;
                paint.SetColor(colour, Colour(of.StrainAt(at)));
                covers[i].SetPropertyBlock(paint);
            }
        }

        // Where the middle of a column is gone there is no column.
        bool Stands(Vector3 at)
        {
            int count = Physics.OverlapSphereNonAlloc(at, Inside, met, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!met[i].attachedRigidbody && BakedBuilding.Of(met[i]) == of) return true;
            return false;
        }

        // Green up to what it was made for, whatever its margin; from there to its limit through yellow to red.
        Color Colour(float carries)
        {
            float made = 1f / Mathf.Max(1.01f, of.safety), used = Mathf.Clamp01((carries - made) / (1f - made));
            var tint = legend.At(used);
            tint.a = carries < made ? Mathf.Lerp(Light, Usual, carries / made) : Mathf.Lerp(Usual, Full, used);
            return tint;
        }
    }
}
