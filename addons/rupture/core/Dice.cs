// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Random numbers of Rupture's own. The game's (<see cref="Random"/>) are never drawn from: a game that sets their seed
    /// counts on being the only one who does.
    /// </summary>
    sealed class Dice
    {
        /// <summary>Initializes a new instance of the <see cref="Dice"/> class.</summary>
        /// <param name="seed">The same seed gives the same numbers in the same order.</param>
        internal Dice(uint seed) => Restart(seed);

        /// <summary>Starts again, as if new.</summary>
        internal void Restart(uint seed) => State = seed == 0u ? 1u : seed;

        /// <summary>Where it is in its row of numbers. Set back, it throws the same again.</summary>
        internal uint State { get; set; }

        /// <summary>The next 32 bits, never all of them 0.</summary>
        internal uint Bits()
        {
            uint x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            return State = x;
        }

        /// <summary>A number from 0 up to 1, 1 itself left out.</summary>
        internal float Next() => (Bits() & 0xFFFFFFu) / 16777216f;

        /// <summary>A number between two.</summary>
        internal float Between(float low, float high) => low + ((high - low) * Next());

        /// <summary>A whole number from 0 up to this many, that itself left out.</summary>
        internal int Below(int count) => (int)(Bits() % (uint)count);

        /// <summary>A direction: all are as likely.</summary>
        internal Vector3 Direction()
        {
            float up = Between(-1f, 1f), turn = Next() * 2f * Mathf.PI, wide = Mathf.Sqrt(1f - (up * up));
            return new Vector3(wide * Mathf.Cos(turn), up, wide * Mathf.Sin(turn));
        }

        /// <summary>A place in a ball of 1 m round the origin.</summary>
        internal Vector3 InBall() => Direction() * Mathf.Pow(Next(), 1f / 3f);

        /// <summary>Turned any way.</summary>
        internal Quaternion Turn()
        {
            var turn = new Quaternion(Next() - 0.5f, Next() - 0.5f, Next() - 0.5f, Next() - 0.5f);
            float length = Mathf.Sqrt((turn.x * turn.x) + (turn.y * turn.y) + (turn.z * turn.z) + (turn.w * turn.w));
            return length < 1e-4f ? Quaternion.identity : new Quaternion(turn.x / length, turn.y / length, turn.z / length, turn.w / length);
        }

        /// <summary>
        /// For what takes part in the physics and has no dice of its own. With a <see cref="RuptureWorld"/> they are thrown
        /// the same way every round; without one no two plays are alike.
        /// </summary>
        internal static Dice Shared
        {
            get
            {
                if (round == RuptureWorld.Round) return shared;
                round = RuptureWorld.Round;
                shared.Restart(RuptureWorld.Repeats ? 1u : (uint)System.Environment.TickCount);
                return shared;
            }
        }

        static readonly Dice shared = new(1u);
        static int round = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => round = -1;
    }
}
