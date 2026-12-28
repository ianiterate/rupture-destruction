// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The cut that runs on a thread: the name its warning gives, once however many of its cells fail, and the mesh the cells
    /// come from. A pattern that runs another is part of the same cut.
    /// </summary>
    sealed class CutRun : IDisposable
    {
        [ThreadStatic] static CutRun now;

        readonly string name;
        MeshSlicer.Part from;
        bool? open;
        bool warned;
        int depth;

        CutRun(string name) => this.name = name;

        /// <summary>The one on this thread. Null: none runs.</summary>
        internal static CutRun Now => now;

        /// <summary>Whether the cells come from an open mesh: no cut of one is clean. (Asked only when a cut goes badly. A cell cannot be asked: its faces are divided differently along their edges.)</summary>
        internal bool IsOpen => from != null && (open ??= MeshSlicer.HasHoles(from));

        /// <summary>Begins one, or goes on with the one that runs. Dispose of it when done.</summary>
        /// <param name="name">What is cut. Null: just a mesh.</param>
        /// <param name="from">The mesh the cells come from.</param>
        /// <returns>The cut that runs now.</returns>
        internal static CutRun Begin(string name, MeshSlicer.Part from)
        {
            if (now == null)
            {
                now = new CutRun(name);
                now.CutFrom(from);
            }

            now.depth++;
            return now;
        }

        /// <summary>From here on the cells come from another mesh.</summary>
        /// <param name="part">That mesh.</param>
        internal void CutFrom(MeshSlicer.Part part)
        {
            from = part;
            open = null;
        }

        /// <summary>A crack could not be cut: says so, the first time.</summary>
        internal void Failed()
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning($"Rupture: a crack through {(string.IsNullOrEmpty(name) ? "a mesh" : $"'{name}'")} could not be cut cleanly, so two of its pieces may overlap or one may have a hole. The mesh is probably not closed or crosses itself: check it, or try another seed or number of pieces.");
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (--depth == 0) now = null;
        }
    }
}
