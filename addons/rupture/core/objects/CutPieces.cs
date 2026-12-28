// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture
{
    /// <summary>The pieces an object was cut into.</summary>
    sealed class CutPieces
    {
        /// <summary>The mesh arrays of each.</summary>
        public List<MeshSlicer.Part.Arrays> arrays;

        /// <summary>For each, the pieces it shares a face with.</summary>
        public List<int>[] neighbours;

        /// <summary>For pieces that can break again: what each is cut from then.</summary>
        public List<CutBody> bodies;

        /// <summary>Of a skinned mesh cut in its rest pose: the bone that carries each.</summary>
        public int[] bones;
    }
}
