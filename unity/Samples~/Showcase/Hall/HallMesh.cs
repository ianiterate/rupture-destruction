using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Boxes and beams of a look, gathered into one mesh for each stretch of the hall, so a wall of a hundred ribs is drawn at once.</summary>
    sealed class HallMesh
    {
        /// <summary>
        /// The light layer of what light bounces off: the hall. Not what breaks: every piece would have to be made ready for the rays, some hundreds
        /// at once at a hit, and the picture would stand still for that.
        /// </summary>
        internal const uint Bounces = 2u;

        /// <summary>The layer of what polished things mirror: the hall too, or they would go on showing what has long been broken. (One that every project has.)</summary>
        internal const int Mirrored = 1;

        const float Stretch = 24f;      // m along the hall

        readonly string look;
        readonly Dictionary<int, MeshMaker> parts = new();

        /// <summary>Initializes a new instance of the <see cref="HallMesh"/> class.</summary>
        /// <param name="look">The name of what all of it looks like.</param>
        internal HallMesh(string look) => this.look = look;

        /// <summary>Adds a box.</summary>
        /// <param name="at">Its middle.</param>
        /// <param name="size">Its size.</param>
        internal HallMesh Box(Vector3 at, Vector3 size) => Box(new Pose(at, Quaternion.identity), size);

        /// <summary>Adds a box that is turned. One longer than a stretch is divided.</summary>
        internal HallMesh Box(Pose at, Vector3 size)
        {
            int count = at.rotation == Quaternion.identity ? Mathf.Max(1, Mathf.CeilToInt(size.x / Stretch)) : 1;
            float wide = size.x / count;
            for (int i = 0; i < count; i++) Add(new Pose(at.position + at.rotation * Vector3.right * ((i + 0.5f) * wide - size.x / 2f), at.rotation), new Vector3(wide, size.y, size.z));
            return this;
        }

        void Add(Pose at, Vector3 size)
        {
            int stretch = Mathf.FloorToInt(at.position.x / Stretch);
            if (!parts.TryGetValue(stretch, out var part)) parts[stretch] = part = new MeshMaker();
            part.Box(at, size);
        }

        /// <summary>Adds a rolled beam: two flanges and a web.</summary>
        /// <param name="from">One end.</param>
        /// <param name="to">The other.</param>
        /// <param name="wide">How wide its flanges are.</param>
        /// <param name="high">How far apart they are.</param>
        internal HallMesh Beam(Vector3 from, Vector3 to, float wide, float high)
        {
            var along = to - from;
            float length = along.magnitude, thick = Math.Min(0.04f, high * 0.12f);
            var turn = Quaternion.LookRotation(along, Mathf.Abs(along.y) < 0.9f * length ? Vector3.up : Vector3.right);
            for (int side = -1; side <= 1; side += 2) Add(new Pose((from + to) / 2f + turn * new Vector3(0f, side * (high - thick) / 2f, 0f), turn), new Vector3(wide, thick, length));
            Add(new Pose((from + to) / 2f, turn), new Vector3(thick * 0.8f, high - 2f * thick, length));
            return this;
        }

        /// <summary>Puts it under something.</summary>
        /// <param name="under">That.</param>
        /// <param name="shadows">Whether it casts shadows.</param>
        internal void Finish(Transform under, bool shadows = true)
        {
            foreach (var part in parts.Values)
            {
                var drawn = part.Finish(look, Stores.Look(look), under, shadows);
                (drawn.renderingLayerMask, drawn.gameObject.layer) = (drawn.renderingLayerMask | Bounces, Mirrored);
            }
        }
    }
}
