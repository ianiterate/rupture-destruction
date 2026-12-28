// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture.Editor
{
    /// <summary>What a plan would cost (see <see cref="RuptureImpact.Forecast(ImpactPlan)"/>). Times are on top of what the game takes without breaking.</summary>
    public sealed class ImpactReport
    {
        /// <summary>The verdict: does it fit the frame.</summary>
        public ImpactVerdict Verdict { get; internal set; }
        /// <summary>Added to an average frame while they come down, ms.</summary>
        public float FrameMs { get; internal set; }
        /// <summary>Added to the slowest one in a hundred of those frames, ms.</summary>
        public float SlowFrameMs { get; internal set; }
        /// <summary>Added to the slowest frame of all, ms: the stutter a player may see once.</summary>
        public float WorstFrameMs { get; internal set; }
        /// <summary>Added to every frame while they all just stand there, ms.</summary>
        public float StandingMs { get; internal set; }
        /// <summary>The most loose parts that can move at once: the limit, or every piece of what falls if that is fewer.</summary>
        public int MostMoving { get; internal set; }
        /// <summary>What that many cost in one physics step when the physics has one thread, as in a web build, ms. Less with more threads: about half at 1,200 bodies on eight cores or more.</summary>
        public float OneThreadStepMs { get; internal set; }
        /// <summary>What the target frame rate leaves for breaking in one frame, ms.</summary>
        public float RoomMs { get; internal set; }
        /// <summary>The most of them that can come down at the same time inside that room. 0: not even one.</summary>
        public int MostAtOnce { get; internal set; }
        /// <summary>Memory they take, MB.</summary>
        public float MemoryMb { get; internal set; }
        /// <summary>What the baked assets add to the project and, before compression, to the build, MB.</summary>
        public float DiskMb { get; internal set; }
        /// <summary>How long baking them takes, seconds.</summary>
        public float BakeSeconds { get; internal set; }
        /// <summary>Pieces in one building.</summary>
        public int Pieces { get; internal set; }
        /// <summary>The weight of one building, kg.</summary>
        public float Mass { get; internal set; }
        /// <summary>False when the building was baked as planned and its size read from the bake; true when a sample of its parts was cut to find it.</summary>
        public bool SizeEstimated { get; internal set; }
        /// <summary>Whether the plan is bigger than anything the forecast was made from, so that the numbers are less sure.</summary>
        public bool Beyond { get; internal set; }
        /// <summary>How many times slower a machine than the one measured on it was worked out for.</summary>
        public float Machine { get; internal set; }
        /// <summary>What to do about it, the most useful first. Empty when it fits.</summary>
        public IReadOnlyList<string> Advice => advice;

        internal readonly List<string> advice = new();
        internal int copies, falling, designs;

        /// <summary>The verdict and the numbers behind it in a few plain sentences, to show or to read out.</summary>
        public string Summary => ImpactText.Of(this);

        /// <inheritdoc />
        public override string ToString() => Summary;
    }
}
