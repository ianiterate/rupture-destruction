// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // What a field can be told: where it works, what it does there, when, and to what.
    public partial class RuptureField
    {
        /// <summary>The zone it works in: a ball, a box, an upright column, all that is in front of it, or a path along its children.</summary>
        [Header("Where"), Tooltip("The zone it works in: a ball, a box, an upright column, all that is in front of it, or a path along its children.")]
        public FieldShape shape = FieldShape.Ball;
        /// <summary>How far it reaches, m: from the middle of a ball, the axis of a column or the line of a path, or forward from a plane. It may be much smaller than what it is on, a corner of a window or one part of a wall: it breaks the parts that it touches. The object's scale does not count.</summary>
        [Min(0.01f), Tooltip("How far it reaches, m: from the middle of a ball, the axis of a column or the line of a path, or forward from a plane. It may be much smaller than what it is on, a corner of a window or one part of a wall: it breaks the parts that it touches. The object's scale does not count.")]
        public float radius = 10f;
        /// <summary>With Box: its size, m.</summary>
        [Tooltip("With Box: its size, m.")]
        public Vector3 size = new(10f, 10f, 10f);
        /// <summary>With Column: how tall it is from this object upward, m.</summary>
        [Min(0.01f), Tooltip("With Column: how tall it is from this object upward, m.")]
        public float height = 10f;
        /// <summary>How it weakens from its middle to its edge.</summary>
        [Tooltip("How it weakens from its middle to its edge.")]
        public BlastFalloff falloff = BlastFalloff.Even;
        /// <summary>How far from the middle it stays at full strength before it begins to weaken, as a share of the way to the edge, 0 to 1.</summary>
        [Range(0f, 1f), Tooltip("How far from the middle it stays at full strength before it begins to weaken, as a share of the way to the edge, 0 to 1.")]
        public float core;
        /// <summary>How uneven it is, 0 to 1. At 1 some patches get nothing and others up to twice as much.</summary>
        [Range(0f, 1f), Tooltip("How uneven it is, 0 to 1. At 1 some patches get nothing and others up to twice as much.")]
        public float noise;
        /// <summary>How large those patches are, m.</summary>
        [Min(0.1f), Tooltip("How large those patches are, m.")]
        public float noiseSize = 5f;
        /// <summary>How fast those patches move, m/s.</summary>
        [Min(0f), Tooltip("How fast those patches move, m/s.")]
        public float noiseSpeed = 1f;

        /// <summary>How hard it pushes loose things away from its middle, m/s2. Negative: it pulls them in. Light and heavy ones speed up alike.</summary>
        [Header("What it does to loose things"), Tooltip("How hard it pushes loose things away from its middle, m/s2. Negative: it pulls them in. Light and heavy ones speed up alike.")]
        public float outward = 20f;
        /// <summary>How hard it pushes loose things forward, m/s2: the way it faces (Z), or along its path. Negative: backward.</summary>
        [Tooltip("How hard it pushes loose things forward, m/s2: the way it faces (Z), or along its path. Negative: backward.")]
        public float forward;
        /// <summary>How hard it swings loose things round its upright axis (Y), or round its path, m/s2. Negative: the other way.</summary>
        [Tooltip("How hard it swings loose things round its upright axis (Y), or round its path, m/s2. Negative: the other way.")]
        public float spin;
        /// <summary>How hard it lifts loose things, m/s2. Above 9.8 they rise: that is what gravity pulls them down with. Negative: it presses them down.</summary>
        [Tooltip("How hard it lifts loose things, m/s2. Above 9.8 they rise: that is what gravity pulls them down with. Negative: it presses them down.")]
        public float lift;
        /// <summary>It stops loose things where they are, in mid-air too, and lets them go on as they went once it ends or they are out of it.</summary>
        [Tooltip("It stops loose things where they are, in mid-air too, and lets them go on as they went once it ends or they are out of it.")]
        public bool hold;

        /// <summary>How much it damages what stands, kJ/m3 (for each cubic metre of it). What has taken half of what breaks its material lets go of the parts beside it, and at all of it goes to pieces: glass at 2, brick at 40, concrete at 150, timber at 200, steel at 2000. A field that ends, or passes as a wave, gives this once; one that stays gives it every second, and it adds up.</summary>
        [Header("What it does to buildings and objects"), Min(0f), Tooltip("How much it damages what stands, kJ/m3 (for each cubic metre of it). What has taken half of what breaks its material lets go of the parts beside it, and at all of it goes to pieces: glass at 2, brick at 40, concrete at 150, timber at 200, steel at 2000. A field that ends, or passes as a wave, gives this once; one that stays gives it every second, and it adds up.")]
        public float damage;
        /// <summary>The share of its strength that it takes from every part it reaches, 0 to 1, until the building or object is restored. What cannot carry its load any more gives way: with Strain on a building part by part, without it a storey at a time.</summary>
        [Range(0f, 1f), Tooltip("The share of its strength that it takes from every part it reaches, 0 to 1, until the building or object is restored. What cannot carry its load any more gives way: with Strain on a building part by part, without it a storey at a time.")]
        public float weaken;
        /// <summary>How much more all that stands in it weighs on what carries it, times its own weight, as long as it acts: 1 makes it twice as heavy.</summary>
        [Min(0f), Tooltip("How much more all that stands in it weighs on what carries it, times its own weight, as long as it acts: 1 makes it twice as heavy.")]
        public float load;
        /// <summary>How hot it is in the middle, degrees C: what it reaches gets hot as in the heat of a Rupture Heater. 0: it heats nothing.</summary>
        [Min(0f), Tooltip("How hot it is in the middle, degrees C: what it reaches gets hot as in the heat of a Rupture Heater. 0: it heats nothing.")]
        public float temperature;
        /// <summary>How hard it shakes the ground, as a share of gravity: 0.1 is a light earthquake, 0.3 a strong one, and at 0.6 little stays up. It pushes every storey of a building sideways, the higher ones more, and what cannot carry that gives way: with Strain on part by part, without it only what tips over. Loose things slide and tumble.</summary>
        [Min(0f), Tooltip("How hard it shakes the ground, as a share of gravity: 0.1 is a light earthquake, 0.3 a strong one, and at 0.6 little stays up. It pushes every storey of a building sideways, the higher ones more, and what cannot carry that gives way: with Strain on part by part, without it only what tips over. Loose things slide and tumble.")]
        public float shake;
        /// <summary>How quickly it shakes to and fro, times a second. It shakes hardest the way it faces (Z). A building suffers most from a rate near its own: about 3.5 for one of 10 m, 1.3 for one of 40 m.</summary>
        [Min(0.1f), Tooltip("How quickly it shakes to and fro, times a second. It shakes hardest the way it faces (Z). A building suffers most from a rate near its own: about 3.5 for one of 10 m, 1.3 for one of 40 m.")]
        public float shakeRate = 2f;

        /// <summary>It acts from the start of the scene, or whenever it is switched on. Off: it waits until Fire() is called.</summary>
        [Header("When"), Tooltip("It acts from the start of the scene, or whenever it is switched on. Off: it waits until Fire() is called.")]
        public bool fromStart = true;
        /// <summary>The time before it begins, seconds. It is counted in physics steps, so it begins in the same step whatever the frame rate.</summary>
        [Min(0f), Tooltip("The time before it begins, seconds. It is counted in physics steps, so it begins in the same step whatever the frame rate.")]
        public float delay;
        /// <summary>How long it acts, seconds. 0: until it is stopped or switched off, or its wave has passed.</summary>
        [Min(0f), Tooltip("How long it acts, seconds. 0: until it is stopped or switched off, or its wave has passed.")]
        public float lasts;
        /// <summary>It goes through its zone as a wave of this speed, m/s. 0: it acts everywhere at once.</summary>
        [Min(0f), Tooltip("It goes through its zone as a wave of this speed, m/s. 0: it acts everywhere at once.")]
        public float waveSpeed;
        /// <summary>How long that wave is, m: it acts on what is this far behind its front. 0: on all that is behind it.</summary>
        [Min(0f), Tooltip("How long that wave is, m: it acts on what is this far behind its front. 0: on all that is behind it.")]
        public float waveLength = 5f;

        /// <summary>Only things on these layers are touched.</summary>
        [Header("Which things it touches"), Tooltip("Only things on these layers are touched.")]
        public LayerMask affects = ~0;
        /// <summary>Only things with this tag are touched. Empty: any.</summary>
        [Tooltip("Only things with this tag are touched. Empty: any.")]
        public string onlyTag = "";
        /// <summary>Loose bodies heavier than this are left alone, kg. 0: none are.</summary>
        [Min(0f), Tooltip("Loose bodies heavier than this are left alone, kg. 0: none are.")]
        public float heaviest;
        /// <summary>Things on these layers give cover to what is behind them. Nothing: the field goes through walls.</summary>
        [Tooltip("Things on these layers give cover to what is behind them. Nothing: the field goes through walls.")]
        public LayerMask shieldedBy;
        /// <summary>Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris).</summary>
        [Tooltip("Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris).")]
        public bool movesDust = true;
        /// <summary>Whether it also moves rubble of buildings that has come to rest, where it pushes harder than the rubble's weight holds it. That costs the most of all it can do: such rubble stays loose parts, and is not merged as long as it lies in this zone.</summary>
        [Tooltip("Whether it also moves rubble of buildings that has come to rest, where it pushes harder than the rubble's weight holds it. That costs the most of all it can do: such rubble stays loose parts, and is not merged as long as it lies in this zone.")]
        public bool wakesRubble;
    }
}
