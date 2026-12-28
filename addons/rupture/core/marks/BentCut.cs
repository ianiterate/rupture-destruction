// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Threading.Tasks;
using UnityEngine;

namespace Rupture
{
    /// <summary>A mesh cut fine enough for something to bend with, and where its corners were before.</summary>
    sealed class BentCut
    {
        const int MostVertices = 16000;     // it is not made finer once it has this many

        readonly Mesh source;
        readonly Vector3 scale;
        FineMesh fine;                      // null: the mesh as it was made will do
        bool bows;                          // it is fine enough to bow

        /// <summary>Initializes a new instance of the <see cref="BentCut"/> class, as fine as the mesh it was made with.</summary>
        /// <param name="source">That mesh. It must be readable.</param>
        /// <param name="scale">How large it is drawn.</param>
        /// <param name="inPieces">Whether it is a thing in pieces: each is short enough to go along with a bow as it is.</param>
        internal BentCut(Mesh source, Vector3 scale, bool inPieces = false)
        {
            this.source = source;
            this.scale = scale;
            bows = inPieces;
        }

        /// <summary>Its corners at real size. (There once it was written into a mesh.)</summary>
        internal Vector3[] Straight { get; private set; }

        /// <summary>The way each of them faces.</summary>
        internal Vector3[] Faced { get; private set; }

        /// <summary>Cuts a mesh fine enough to bow, beside the game.</summary>
        /// <param name="source">The mesh. It must be readable.</param>
        /// <param name="scale">How large it is drawn.</param>
        /// <param name="axis">The way it runs.</param>
        /// <param name="length">How long it is, m.</param>
        internal static Task<BentCut> ToBow(Mesh source, Vector3 scale, int axis, float length)
        {
            var cut = new BentCut(source, scale, true) { fine = new FineMesh(source, scale) };
            return Work.Run(() =>
            {
                cut.fine.Split((a, b) => BentShape.IsCoarse(b - a, axis, length), MostVertices);
                return cut;
            });
        }

        /// <summary>Makes it fine enough for a shape.</summary>
        /// <param name="shape">How it is bent.</param>
        /// <param name="folds">What its <see cref="BentShape.Folds"/> was when this was last called. -1: it never was.</param>
        /// <returns>Whether it was not.</returns>
        internal bool Refine(BentShape shape, int folds)
        {
            if (bows && shape.Dents == 0) return false;
            fine ??= new FineMesh(source, scale);
            bows |= shape.Bows;
            return fine.Split(shape.CoarseSince(folds), MostVertices);
        }

        /// <summary>A mesh as it was before it was bent.</summary>
        internal Mesh Make()
        {
            var mesh = fine == null ? Object.Instantiate(source) : new Mesh();
            mesh.name = source.name + " (bent)";
            mesh.MarkDynamic();
            return mesh;
        }

        /// <summary>Writes it into one, as it was before it was bent.</summary>
        /// <param name="mesh">What <see cref="Make"/> made.</param>
        internal void Into(Mesh mesh)
        {
            fine?.Into(mesh);
            if (mesh.normals.Length != mesh.vertexCount) mesh.RecalculateNormals();      // (made without any)
            Straight = mesh.vertices;
            Faced = mesh.normals;
            for (int i = 0; i < Straight.Length; i++)
            {
                Straight[i] = Vector3.Scale(Straight[i], scale);
                Faced[i] = new Vector3(Faced[i].x / scale.x, Faced[i].y / scale.y, Faced[i].z / scale.z).normalized;
            }
        }
    }
}
