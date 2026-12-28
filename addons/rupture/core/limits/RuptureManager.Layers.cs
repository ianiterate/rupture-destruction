// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // Which physics layers loose rubble goes on, and what those collide with.
    public partial class RuptureManager
    {
        /// <summary>Loose fragments lighter than this (kg) do not collide with each other (0: they do). They still land on the ground, on standing structure, on heavy fragments and on vehicles. Contacts between thousands of small pieces are most of a collapse's physics. Needs the rubble layer.</summary>
        [Header("Rubble against rubble")]
        [Tooltip("Loose fragments lighter than this (kg) do not collide with each other (0: they do). They still land on the ground, on standing structure, on heavy fragments and on vehicles. Contacts between thousands of small pieces are most of a collapse's physics. Needs the rubble layer.")]
        public float rubbleMass = 0f;
        /// <summary>The physics layer such rubble is put on (it is made not to collide with itself). -1: the layer named "Rubble" in the project's Tags and Layers, if there is one; without a layer this switch does nothing.</summary>
        [Tooltip("The physics layer such rubble is put on (it is made not to collide with itself). -1: the layer named \"Rubble\" in the project's Tags and Layers, if there is one; without a layer this switch does nothing.")]
        public int rubbleLayer = -1;

        /// <summary>Loose fragments lighter than this (kg) do not collide with vehicles (0: they do), so small rubble never wedges under a vehicle or stalls it. They still land on the ground, the structure and each other. Separate from rubbleMass. Needs the debris and vehicle layers.</summary>
        [Header("Rubble against vehicles")]
        [Tooltip("Loose fragments lighter than this (kg) do not collide with vehicles (0: they do), so small rubble never wedges under a vehicle or stalls it. They still land on the ground, the structure and each other. Separate from rubbleMass. Needs the debris and vehicle layers.")]
        public float vehicleIgnoresBelow = 250f;
        /// <summary>The physics layer of fragments that only vehicles ignore. -1: the layer named "Debris", if there is one.</summary>
        [Tooltip("The physics layer of fragments that only vehicles ignore. -1: the layer named \"Debris\", if there is one.")]
        public int debrisLayer = -1;
        /// <summary>The physics layer vehicles put their colliders on. -1: the layer named "Vehicle", if there is one.</summary>
        [Tooltip("The physics layer vehicles put their colliders on. -1: the layer named \"Vehicle\", if there is one.")]
        [UnityEngine.Serialization.FormerlySerializedAs("machineLayer")]
        public int vehicleLayer = -1;

        /// <summary>The names the layers are looked up by when their fields are -1.</summary>
        public const string RubbleLayerName = "Rubble", DebrisLayerName = "Debris";

        /// <summary>The name the vehicles' layer is looked up by when <see cref="vehicleLayer"/> is -1. "Vehicle" unless a game sets another, once, as it starts.</summary>
        public static string VehicleLayerName
        {
            get => vehicleLayerName;
            set { vehicleLayerName = value; if (instance) instance.vehicles.Forget(); }
        }
        const string UsualVehicleLayer = "Vehicle";

        static string vehicleLayerName = UsualVehicleLayer;

        /// <summary>The layer the lightest rubble goes on, or 0 when the project has none.</summary>
        public static int RubbleLayer => Instance ? instance.rubble.For(instance.rubbleLayer, RubbleLayerName) : 0;

        /// <summary>The layer of fragments vehicles pass through, or 0 when the project has none.</summary>
        public static int DebrisLayer => Instance ? instance.debris.For(instance.debrisLayer, DebrisLayerName) : 0;

        /// <summary>The layer a vehicle's colliders go on, so light rubble can be made to ignore them, or 0 when the project has none.</summary>
        public static int VehicleLayer => Instance ? instance.vehicles.For(instance.vehicleLayer, VehicleLayerName) : 0;

        // A layer as it was last looked up, and the setting that was looked up: a layer is read for every body and
        // fragment, so its name is looked up only when its setting changes.
        sealed class LayerFound
        {
            int setting = int.MinValue, layer;

            // (-1: the project's layer of that name. 0: none.)
            internal int For(int set, string name)
            {
                if (set == setting) return layer;
                setting = set;
                layer = set is > 0 and < 32 ? set : set < 0 ? Mathf.Max(0, LayerMask.NameToLayer(name)) : 0;
                return layer;
            }

            internal void Forget() => setting = int.MinValue;
        }

        readonly LayerFound rubble = new(), debris = new(), vehicles = new();

        /// <summary>Rupture's own layers in use (rubble, debris, vehicles): leave them out of a query that looks for standing structure.</summary>
        public static int OwnLayersMask
        {
            get
            {
                static int Bit(int layer) => layer > 0 ? 1 << layer : 0;
                return Bit(RubbleLayer) | Bit(DebrisLayer) | Bit(VehicleLayer);
            }
        }

        /// <summary>Everything a vehicle stands on and collides with: all layers but the rubble it ignores.</summary>
        public static int SolidMask
        {
            get
            {
                var m = Instance;
                if (!m || m.vehicleIgnoresBelow <= 0f) return ~0;
                int mask = ~0;
                if (DebrisLayer > 0) mask &= ~(1 << DebrisLayer);
                if (RubbleLayer > 0 && m.rubbleMass > 0f && m.rubbleMass <= m.vehicleIgnoresBelow) mask &= ~(1 << RubbleLayer);
                return mask;
            }
        }

        /// <summary>The layer a loose fragment of this mass belongs on (0: its own, the default).</summary>
        public static int LayerFor(float mass, bool anchored)
        {
            var m = Instance;
            if (!m || anchored) return 0;
            m.SetUpLayers();
            // One layer per fragment: the lightest rubble (not against itself) first, then what only vehicles ignore.
            if (m.rubbleMass > 0f && mass < m.rubbleMass && RubbleLayer > 0) return RubbleLayer;
            if (m.vehicleIgnoresBelow > 0f && mass < m.vehicleIgnoresBelow && DebrisLayer > 0 && VehicleLayer > 0) return DebrisLayer;
            return 0;
        }

        // Applies the three layer pairs whenever a switch changed (they can be set while playing), and
        // puts a pair back to colliding when its switch goes off. Layers the project lacks are left alone.
        void SetUpLayers()
        {
#pragma warning disable S1244 // Exact on purpose: did the setting change since it was applied.
            if (appliedRubble == rubbleMass && appliedVehicle == vehicleIgnoresBelow) return;
#pragma warning restore S1244
            appliedRubble = rubbleMass; appliedVehicle = vehicleIgnoresBelow;
            if (RubbleLayer > 0) Physics.IgnoreLayerCollision(RubbleLayer, RubbleLayer, rubbleMass > 0f);
            if (VehicleLayer > 0 && DebrisLayer > 0) Physics.IgnoreLayerCollision(VehicleLayer, DebrisLayer, vehicleIgnoresBelow > 0f);
            // The lightest rubble is ignored by vehicles too, where all of it is under the vehicles' limit.
            if (VehicleLayer > 0 && RubbleLayer > 0)
                Physics.IgnoreLayerCollision(VehicleLayer, RubbleLayer, vehicleIgnoresBelow > 0f && rubbleMass > 0f && rubbleMass <= vehicleIgnoresBelow);
        }
        float appliedRubble = -1f, appliedVehicle = -1f;
    }
}
