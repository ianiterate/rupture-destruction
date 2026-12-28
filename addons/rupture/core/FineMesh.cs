// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// A copy of a mesh with no edge longer than a given length, so that it can bend: a beam of eight corners has nothing
    /// to bend with. Edges are split by their length alone, so both sides of a seam are split alike and no gap opens.
    /// </summary>
    sealed class FineMesh
    {
        const int MostVertices = 60000;
        const int MostRounds = 10;

        readonly List<Vector3> at = new(), normal = new();
        readonly List<Vector4> tangent = new();
        readonly List<Color> colour = new();
        readonly List<Vector2> uv = new(), uv2 = new();
        readonly List<List<int>> parts = new();
        readonly Dictionary<(int, int), int> middles = new();   // the vertex halfway each edge that was split this round
        readonly Vector3 scale;
        System.Func<Vector3, Vector3, bool> isLong;

        /// <summary>Initializes a new instance of the <see cref="FineMesh"/> class, as fine as the mesh it is a copy of.</summary>
        /// <param name="mesh">The mesh. It must be readable.</param>
        /// <param name="scale">How large it is drawn: lengths are measured at that size.</param>
        internal FineMesh(Mesh mesh, Vector3 scale)
        {
            this.scale = scale;
            mesh.GetVertices(at);
            mesh.GetNormals(normal);
            mesh.GetTangents(tangent);
            mesh.GetColors(colour);
            mesh.GetUVs(0, uv);
            mesh.GetUVs(1, uv2);
            for (int sub = 0; sub < mesh.subMeshCount; sub++) parts.Add(new List<int>(MeshTriangles.Of(mesh, sub)));
        }

        /// <summary>Makes the copy.</summary>
        /// <param name="mesh">The mesh. It must be readable.</param>
        /// <param name="scale">How large it is drawn: lengths are measured at that size.</param>
        /// <param name="longest">The longest edge it may keep, m.</param>
        /// <returns>The new mesh, in the space of the old one.</returns>
        internal static Mesh Of(Mesh mesh, Vector3 scale, float longest)
        {
            var copy = new FineMesh(mesh, scale);
            float most = longest * longest;
            copy.Split((a, b) => (a - b).sqrMagnitude > most, MostVertices);
            var made = new Mesh { name = mesh.name + " (soft)" };
            copy.Into(made);
            return made;
        }

        /// <summary>Splits every edge that is too long, until none is.</summary>
        /// <param name="tooLong">Whether an edge between two points is, at the size it is drawn. It must say the same from either end.</param>
        /// <param name="mostVertices">It is not split further once it has this many.</param>
        /// <returns>Whether any was.</returns>
        internal bool Split(System.Func<Vector3, Vector3, bool> tooLong, int mostVertices)
        {
            isLong = tooLong;
            // (A triangle with no edge that is too long stays as it is: after the first round only what came of the others is looked at.)
            var open = parts.ToArray();
            for (int sub = 0; sub < parts.Count; sub++) parts[sub] = new List<int>(open[sub].Count);
            int rounds = 0;
            while (rounds < MostRounds && at.Count < mostVertices && SplitOnce(open)) rounds++;
            for (int sub = 0; sub < parts.Count; sub++) parts[sub].AddRange(open[sub]);
            return rounds > 0;
        }

        // Every edge that is too long, once. What is left open is what came of it. Returns whether there were any.
        bool SplitOnce(List<int>[] open)
        {
            middles.Clear();
            bool any = false;
            for (int sub = 0; sub < parts.Count; sub++)
            {
                var from = open[sub];
                var to = open[sub] = new List<int>();
                for (int t = 0; t < from.Count; t += 3)
                {
                    if (Split(from[t], from[t + 1], from[t + 2], to)) any = true;
                    else Put(parts[sub], from[t], from[t + 1], from[t + 2]);
                }
            }

            return any;
        }

        // Puts what comes of a triangle in a list. Returns false, and puts nothing, when it is fine enough.
        bool Split(int a, int b, int c, List<int> to)
        {
            bool ab = IsLong(a, b), bc = IsLong(b, c), ca = IsLong(c, a);
            int cuts = (ab ? 1 : 0) + (bc ? 1 : 0) + (ca ? 1 : 0);
            if (cuts == 0) return false;
            if (cuts == 3)
            {
                int x = Middle(a, b), y = Middle(b, c), z = Middle(c, a);
                Put(to, a, x, z); Put(to, x, b, y); Put(to, z, y, c); Put(to, x, y, z);
                return true;
            }

            // Turned until the edge that is cut first is a-b, and with two of them the whole one is c-a.
            while (cuts == 1 ? !ab : ca)
                (a, b, c, ab, bc, ca) = (b, c, a, bc, ca, ab);
            int m = Middle(a, b);
            if (cuts == 1) { Put(to, a, m, c); Put(to, m, b, c); return true; }
            int n = Middle(b, c);
            Put(to, m, b, n); Put(to, a, m, n); Put(to, a, n, c);
            return true;
        }

        bool IsLong(int a, int b) => isLong(Vector3.Scale(at[a], scale), Vector3.Scale(at[b], scale));

        static void Put(List<int> to, int a, int b, int c) { to.Add(a); to.Add(b); to.Add(c); }

        int Middle(int a, int b)
        {
            var key = a < b ? (a, b) : (b, a);
            if (middles.TryGetValue(key, out int made)) return made;
            made = at.Count;
            at.Add((at[a] + at[b]) * 0.5f);
            if (normal.Count > 0) normal.Add((normal[a] + normal[b]).normalized);
            if (tangent.Count > 0) { Vector3 way = ((Vector3)tangent[a] + (Vector3)tangent[b]).normalized; tangent.Add(new Vector4(way.x, way.y, way.z, tangent[a].w)); }
            if (colour.Count > 0) colour.Add(Color.Lerp(colour[a], colour[b], 0.5f));
            if (uv.Count > 0) uv.Add((uv[a] + uv[b]) * 0.5f);
            if (uv2.Count > 0) uv2.Add((uv2[a] + uv2[b]) * 0.5f);
            middles[key] = made;
            return made;
        }

        /// <summary>Writes it into a mesh, in place of what was in that.</summary>
        /// <param name="mesh">The mesh.</param>
        internal void Into(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = at.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(at);
            if (normal.Count > 0) mesh.SetNormals(normal);
            if (tangent.Count > 0) mesh.SetTangents(tangent);
            if (colour.Count > 0) mesh.SetColors(colour);
            if (uv.Count > 0) mesh.SetUVs(0, uv);
            if (uv2.Count > 0) mesh.SetUVs(1, uv2);
            mesh.subMeshCount = parts.Count;
            for (int sub = 0; sub < parts.Count; sub++) mesh.SetTriangles(parts[sub], sub);
            if (normal.Count == 0) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
