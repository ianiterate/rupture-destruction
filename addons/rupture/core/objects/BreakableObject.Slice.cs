// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Cut along a plane or with a shape while the game runs: the parts take its place, each a Breakable Object of its own.
    public partial class BreakableObject
    {
        /// <summary>Raised when it was sliced, or cut with a shape: the object and the parts it was cut into, each a Breakable Object of its own. A cut started with <see cref="SliceSoon"/> or <see cref="CutSoon"/> raises it once it is over whatever came of it: with no parts when it missed, or when the object broke meanwhile.</summary>
        public event System.Action<BreakableObject, IReadOnlyList<BreakableObject>> Sliced;

        internal void TellSliced(IReadOnlyList<BreakableObject> parts) => Sliced?.Invoke(this, parts);

        /// <summary>
        /// Cut it along a plane, now: the parts either side take its place, each a body and a Breakable Object
        /// of its own with this one's settings, so a part can be sliced or broken again. The cut faces are drawn
        /// with <see cref="inside"/>. A <see cref="RuptureBlade"/> does this for whatever it passes through.
        /// Does nothing to an object already broken, or when the plane misses it.
        /// </summary>
        /// <param name="plane">The cutting plane, world space.</param>
        /// <param name="apart">The speed the two sides are pushed apart with, m/s.</param>
        /// <returns>The parts, or an empty list if nothing was cut.</returns>
        public IReadOnlyList<BreakableObject> Slice(Plane plane, float apart = 0f) => Slicing.Slice(plane, apart);

        /// <summary>
        /// Cut it along a plane without holding up the frame: the cut is worked out on another thread and the
        /// parts take its place a frame or two later (<see cref="Sliced"/> is raised then). What a
        /// <see cref="RuptureBlade"/> does as it moves. When it cuts nothing (the plane misses it, or it broke
        /// meanwhile) <see cref="Sliced"/> is raised with an empty list, so whoever waits for the cut always hears of it.
        /// Switched off or restored before that, the cut is called off, unheard, and it can be sliced anew.
        /// Does nothing to an object already broken or being sliced.
        /// </summary>
        /// <param name="plane">The cutting plane, world space.</param>
        /// <param name="apart">The speed the two sides are pushed apart with, m/s.</param>
        /// <returns>True if the cut was started.</returns>
        public bool SliceSoon(Plane plane, float apart = 0f) => Slicing.SliceSoon(plane, apart);

        /// <summary>
        /// Cut it with a shape, now: a box, a cylinder, a wedge, any convex mesh, placed anywhere. What lay
        /// inside the shape and what lay outside become parts (or one of the two is removed, see
        /// <paramref name="mode"/>), each a body and a Breakable Object of its own with this one's settings, so
        /// a part can be cut or broken again. The faces the shape leaves are drawn with <see cref="inside"/>.
        /// A shape that is not convex cuts as the convex shape wrapped round it. The cost grows with the
        /// number of the shape's faces: a box or a cylinder of twenty sides is quick, a fine sphere is not.
        /// <see cref="Sliced"/> is raised with the parts. Does nothing to an object already broken, or when the
        /// shape misses it.
        /// </summary>
        /// <param name="shape">The shape's mesh. It must be readable.</param>
        /// <param name="shapeToWorld">Where the shape is: its transform's localToWorldMatrix.</param>
        /// <param name="mode">Keep both sides, remove what is inside the shape, or keep only that.</param>
        /// <returns>The parts that stay, or an empty list if nothing was cut.</returns>
        public IReadOnlyList<BreakableObject> Cut(Mesh shape, Matrix4x4 shapeToWorld, ShapeCut mode = ShapeCut.Split) => Slicing.Cut(shape, shapeToWorld, mode);

        /// <summary>
        /// Cut it with a shape without holding up the frame: the cut is worked out on another thread and the
        /// parts take its place a frame or two later (<see cref="Sliced"/> is raised then, with an empty list when
        /// nothing was cut, as after <see cref="SliceSoon"/>). See <see cref="Cut(Mesh, Matrix4x4, ShapeCut)"/>.
        /// </summary>
        /// <param name="shape">The shape's mesh. It must be readable.</param>
        /// <param name="shapeToWorld">Where the shape is: its transform's localToWorldMatrix.</param>
        /// <param name="mode">Keep both sides, remove what is inside the shape, or keep only that.</param>
        /// <returns>True if the cut was started.</returns>
        public bool CutSoon(Mesh shape, Matrix4x4 shapeToWorld, ShapeCut mode = ShapeCut.Split) => Slicing.CutSoon(shape, shapeToWorld, mode);
    }
}
