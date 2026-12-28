using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Showcase
{
    /// <summary>Gathers corners and triangles into a mesh. Pictures are laid on in metres, from the side a triangle faces most, unless a corner says where.</summary>
    sealed class MeshMaker
    {
        static readonly (float a, float b)[] square = { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) };

        readonly List<Vector3> points = new(), ways = new();
        readonly List<Vector2?> places = new();
        readonly List<int> corners = new();

        /// <summary>How many corners there are.</summary>
        internal int Count => points.Count;

        /// <summary>Whether there is nothing in it.</summary>
        internal bool IsEmpty => corners.Count == 0;

        /// <summary>Adds a corner.</summary>
        /// <param name="at">Where it is.</param>
        /// <param name="way">Which way the surface faces there.</param>
        /// <param name="picture">Its place in the picture, in metres; none: that follows from where it is.</param>
        /// <returns>Its number.</returns>
        internal int Put(Vector3 at, Vector3 way, Vector2? picture = null)
        {
            points.Add(at);
            ways.Add(way.normalized);
            places.Add(picture);
            return points.Count - 1;
        }

        /// <summary>Adds a triangle: clockwise, seen from outside.</summary>
        internal void Tri(int a, int b, int c)
        {
            corners.Add(a);
            corners.Add(b);
            corners.Add(c);
        }

        /// <summary>Adds two triangles between four corners, clockwise.</summary>
        internal void Quad(int a, int b, int c, int d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        /// <summary>Adds a box.</summary>
        /// <param name="at">Its middle, and how it is turned.</param>
        /// <param name="size">m.</param>
        internal void Box(Pose at, Vector3 size)
        {
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 way = Vector3.zero, across = Vector3.zero, up = Vector3.zero;
                    way[axis] = side;
                    across[(axis + 1) % 3] = 1f;
                    up[(axis + 2) % 3] = side;
                    int first = Count;
                    foreach (var (a, b) in square) Put(at.At(Vector3.Scale(way + across * a + up * b, size / 2f)), at.rotation * way);
                    Quad(first, first + 3, first + 2, first + 1);
                }
        }

        /// <summary>Makes the mesh.</summary>
        /// <param name="name">What it is called.</param>
        internal Mesh Make(string name) => Join(name, this);

        /// <summary>Makes one mesh of several, each a part of it with a material of its own.</summary>
        /// <param name="name">What it is called.</param>
        /// <param name="parts">They.</param>
        internal static Mesh Join(string name, params MeshMaker[] parts)
        {
            var laid = new Corners();
            var orders = new List<List<int>>();
            foreach (var part in parts) orders.Add(part.Lay(laid));
            var mesh = new Mesh { name = name, indexFormat = laid.At.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = parts.Length };
            mesh.SetVertices(laid.At);
            mesh.SetNormals(laid.Ways);
            mesh.SetUVs(0, laid.Picture);
            for (int i = 0; i < orders.Count; i++) mesh.SetTriangles(orders[i], i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A corner that is seen from two sides is there twice: the picture is laid on from each.
        List<int> Lay(Corners to)
        {
            var made = new Dictionary<(int corner, int side), int>();
            var order = new List<int>(corners.Count);
            for (int i = 0; i < corners.Count; i += 3)
            {
                int side = Side(ways[corners[i]] + ways[corners[i + 1]] + ways[corners[i + 2]]);
                for (int k = 0; k < 3; k++)
                {
                    int corner = corners[i + k];
                    var key = (corner, places[corner].HasValue ? 3 : side);
                    if (!made.TryGetValue(key, out int number)) made[key] = number = to.Add(points[corner], ways[corner], places[corner] ?? Laid(points[corner], side));
                    order.Add(number);
                }
            }

            return order;
        }

        static int Side(Vector3 way)
        {
            var (x, y, z) = (Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z));
            return x > y && x > z ? 0 : y > z ? 1 : 2;
        }

        static Vector2 Laid(Vector3 at, int side) => side switch { 0 => new Vector2(at.z, at.y), 1 => new Vector2(at.x, at.z), _ => new Vector2(at.x, at.y) };

        /// <summary>Makes the mesh and puts it under something.</summary>
        /// <param name="name">What it is called.</param>
        /// <param name="look">What it looks like.</param>
        /// <param name="under">What it goes under.</param>
        /// <param name="shadows">Whether it casts shadows.</param>
        internal MeshRenderer Finish(string name, Material look, Transform under, bool shadows = true)
        {
            var one = new GameObject(name);
            one.transform.SetParent(under, false);
            one.AddComponent<MeshFilter>().sharedMesh = Make(name);
            var drawn = one.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = look;
            drawn.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return drawn;
        }

        // What a mesh is given for each of its corners.
        sealed class Corners
        {
            internal List<Vector3> At { get; } = new();

            internal List<Vector3> Ways { get; } = new();

            internal List<Vector2> Picture { get; } = new();

            internal int Add(Vector3 at, Vector3 way, Vector2 picture)
            {
                At.Add(at);
                Ways.Add(way);
                Picture.Add(picture);
                return At.Count - 1;
            }
        }
    }
}
