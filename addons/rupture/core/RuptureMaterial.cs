// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A material for Rupture: mass, strength and how it breaks. The bake and a baked building's joints,
    /// loads and breaks by impact read their numbers from here.
    /// </summary>
    [CreateAssetMenu(menuName = "Rupture/Material", fileName = "RuptureMaterial")]
    [HelpURL(Manual.Components + "RuptureMaterial.md")]
    public class RuptureMaterial : ScriptableObject
    {
        /// <summary>Density, kg/m3.</summary>
        [Header("Mass and strength")]
        [Min(1f), Tooltip("How heavy it is, kg/m3. Heavier pieces hit harder and are harder to throw. Concrete 2400, brick 1900, glass 2500, timber 600, steel 7850.")] public float density = 2400f;
        /// <summary>Compressive strength, Pa.</summary>
        [Min(0f), Tooltip("How much weight it carries before it is crushed, Pa. Higher: a building's lower storeys hold more above them before they give way.")] public float compressive = 30e6f;
        /// <summary>Tensile strength, Pa.</summary>
        [Min(0f), Tooltip("How hard it is to pull apart, Pa. Higher: the joints between a building's pieces hold more before they let go.")] public float tensile = 3e6f;
        /// <summary>Shear strength, Pa.</summary>
        [Min(0f), Tooltip("How hard it is to shear, Pa. Kept for a game's own use: Rupture does not read it yet.")] public float shear = 4e6f;

        /// <summary>J/m3 to break the material apart into fragments.</summary>
        [Header("Energy")]
        [Min(0f), Tooltip("The energy it takes to break a cubic metre of it into fragments, J/m3. Higher: blows free fewer pieces.")] public float shatterEnergy = 1.5e5f;
        /// <summary>J/m3 to crush it to powder (a bore or crater).</summary>
        [Min(0f), Tooltip("The energy it takes to crush a cubic metre to powder (a bore or crater), J/m3. Kept for a game's own weapons: Rupture does not read it yet.")] public float crushEnergy = 2e8f;
        /// <summary>J/m3 a blade spends removing the kerf.</summary>
        [Min(0f), Tooltip("The energy a blade spends on each cubic metre it removes, J/m3. Kept for a game's own saws: Rupture does not read it yet.")] public float cutEnergy = 1.2e9f;

        /// <summary>From this temperature on it loses strength, degrees C. 0: what is usual for how it fails (steel 400, concrete 300, brick 500, glass 500, timber 200).</summary>
        [Header("Heat")]
        [Min(0f), Tooltip("From this temperature on it loses strength, degrees C. 0: what is usual for how it fails (steel 400, concrete 300, brick 500, glass 500, timber 200).")] public float softensAt;
        /// <summary>At this temperature none of its strength is left and it gives way, degrees C. 0: what is usual for how it fails (steel 900, concrete 1000, brick 1200, glass 700, timber 350).</summary>
        [Min(0f), Tooltip("At this temperature none of its strength is left and it gives way, degrees C. 0: what is usual for how it fails (steel 900, concrete 1000, brick 1200, glass 700, timber 350).")] public float failsAt;
        /// <summary>From this temperature on it runs like a thick liquid (see <see cref="MeltableObject"/>), degrees C. 0: what is usual for how it fails (steel 1400, concrete 1500, brick 1600, glass 1000; timber never does).</summary>
        [Min(0f), Tooltip("From this temperature on it runs like a thick liquid (see Meltable Object), degrees C. 0: what is usual for how it fails (steel 1400, concrete 1500, brick 1600, glass 1000; timber never does).")] public float meltsAt;
        /// <summary>How long it takes to take on two thirds of the heat it is held in, seconds. A game's time, much shorter than a real fire's. 0: what is usual for how it fails (steel 4, concrete 20, brick 25, glass 5, timber 8).</summary>
        [Min(0f), Tooltip("How long it takes to take on two thirds of the heat it is held in, seconds. A game's time, much shorter than a real fire's. 0: what is usual for how it fails (steel 4, concrete 20, brick 25, glass 5, timber 8).")] public float heatTime;

        /// <summary>How it fails: Brittle (concrete) chunks, Masonry comes apart along its joints, Glass shatters through, Fibrous (timber) splinters, Ductile (steel) bends and stays whole.</summary>
        [Header("Breaking")]
        [Tooltip("How it fails: Brittle (concrete) chunks, Masonry comes apart along its joints, Glass shatters through, Fibrous (timber) splinters, Ductile (steel) bends and stays whole.")]
        public BreakBehaviour behaviour = BreakBehaviour.Brittle;
        /// <summary>The pattern its pieces are pre-cut in.</summary>
        [Tooltip("The pattern its pieces are pre-cut in.")]
        public FractureStyle style = new();
        /// <summary>The shape its small visual debris is drawn with (see RuptureDebris).</summary>
        [Tooltip("The shape its small visual debris is drawn with (see RuptureDebris).")]
        public DebrisShape debris = DebrisShape.Chunk;
        /// <summary>What a bullet leaves on it (see <see cref="RuptureMarks"/>). Usual: as is usual for how it fails (concrete chipped, brick crumbled, glass a star, timber splintered, steel pierced).</summary>
        [Tooltip("What a bullet leaves on it (see Rupture Marks). Usual: as is usual for how it fails (concrete chipped, brick crumbled, glass a star, timber splintered, steel pierced).")]
        public MarkLook mark = MarkLook.Usual;
        /// <summary>What is heard when something of this breaks, one picked at random (see <see cref="RuptureSound"/>). None: that component's own Breaking clips.</summary>
        [Tooltip("What is heard when something of this breaks, one picked at random (see Rupture Sound). None: that component's own Breaking clips.")]
        public AudioClip[] sounds = System.Array.Empty<AudioClip>();

        /// <summary>The temperatures at which it softens, gives way and melts, degrees C, and how long it takes to warm, seconds: its own numbers, or the usual ones for how it fails where those are 0.</summary>
        public HeatLimits Heat
        {
            get
            {
                var usual = HeatLimits.UsualFor(behaviour);
                float softens = softensAt > 0f ? softensAt : usual.softens, fails = Mathf.Max(softens + 1f, failsAt > 0f ? failsAt : usual.fails);
                return new HeatLimits { softens = softens, fails = fails,
                    melts = Mathf.Max(fails, meltsAt > 0f ? meltsAt : usual.melts), seconds = heatTime > 0f ? heatTime : usual.seconds };
            }
        }

        /// <summary>The share of its strength it has left at a temperature: 1 cold, 0 from the temperature at which it gives way.</summary>
        /// <param name="temperature">Degrees C.</param>
        /// <returns>0 to 1.</returns>
        public float StrengthAt(float temperature) => Heat.StrengthAt(temperature);

        /// <summary>
        /// What a ray hit is made of, for the sparks, the dust or the sound of a shot: of an object, a loose piece, or that part of a building.
        /// </summary>
        /// <param name="hit">What the ray hit.</param>
        /// <returns>Its material. Null for what is not Rupture's, or was given none.</returns>
        public static RuptureMaterial Of(RaycastHit hit) => RuptureMarks.MatterAt(hit.collider, hit.point);

        /// <summary>Plain concrete, made in code: what Rupture falls back on when no material is given.</summary>
        /// <returns>A new material.</returns>
        public static RuptureMaterial CreateConcrete() =>
            Create("Concrete", 2400f, 30e6f, 3e6f, 4e6f, 1.5e5f, 2e8f, 1.2e9f, BreakBehaviour.Brittle, null);

        /// <summary>A material made in code (for games that keep their own material table).</summary>
        /// <param name="name">Its name.</param>
        /// <param name="density">kg/m3.</param>
        /// <param name="compressive">Compressive strength, Pa.</param>
        /// <param name="tensile">Tensile strength, Pa.</param>
        /// <param name="shear">Shear strength, Pa.</param>
        /// <param name="shatterEnergy">J/m3 to break it into fragments.</param>
        /// <param name="crushEnergy">J/m3 to crush it to powder.</param>
        /// <param name="cutEnergy">J/m3 a blade spends.</param>
        /// <param name="behaviour">How it fails.</param>
        /// <param name="style">The pattern its pieces are cut in. Null: plain Voronoi.</param>
        /// <returns>A new material.</returns>
        public static RuptureMaterial Create(string name, float density, float compressive, float tensile, float shear,
            float shatterEnergy, float crushEnergy, float cutEnergy, BreakBehaviour behaviour, FractureStyle style)
        {
            var m = CreateInstance<RuptureMaterial>();
            m.name = name;
            m.density = density; m.compressive = compressive; m.tensile = tensile; m.shear = shear;
            m.shatterEnergy = shatterEnergy; m.crushEnergy = crushEnergy; m.cutEnergy = cutEnergy;
            m.behaviour = behaviour; m.style = style ?? new FractureStyle();
            return m;
        }
    }
}
