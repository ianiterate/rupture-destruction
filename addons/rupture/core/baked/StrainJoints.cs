// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>How the parts of a baked building are joined, for its strain: what each joint faces, and how stiff it is.</summary>
    sealed class StrainJoints
    {
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly PartStrains strains;
        readonly StrainParts strainParts;
        readonly BendSpans spans;

        // Per link inside an element, how stiffly it passes weight on.
        float[] linkInside;
        // And per link between two, the way its face looks.
        byte[] linkAxis;

        /// <summary>Initializes a new instance of the <see cref="StrainJoints"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal StrainJoints(BakedBuilding building)
        {
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            strains = building.strains;
            strainParts = building.strainParts;
            spans = building.spans;
        }

        /// <summary>In the order the links were built in: those inside each element first, then those between them.</summary>
        internal void FindFaces()
        {
            var s = structure;
            var standing = WhereItStands();
            int inside = 0, n = 0;
            foreach (var e in s.elements) inside += s.shapes[e.shape].links.Length;
            linkInside = new float[inside];
            for (int m = 0; m < s.elements.Length; m++)
            {
                var e = s.elements[m];
                var shape = s.shapes[e.shape];
                var turned = e.toStructure.inverse.transpose;   // (what a normal is turned by, also where the element is scaled)
                Vector3 scale = new(e.toStructure.GetColumn(0).magnitude, e.toStructure.GetColumn(1).magnitude, e.toStructure.GetColumn(2).magnitude);
                foreach (var l in shape.links)
                {
                    var normal = l.normal;
                    if (normal == Vector3.zero) normal[LeastCommon(shape.pieces[l.a].bounds, shape.pieces[l.b].bounds, scale)] = 1f;
                    normal = turned.MultiplyVector(normal).normalized;
                    var below = pieces.flat[m]
                        ? OverEachOther(Geometry.Across(shape.pieces[l.a].bounds, e.toStructure), Geometry.Across(shape.pieces[l.b].bounds, e.toStructure), standing[m])
                        : float.MaxValue;
                    linkInside[n] = Passes(n, normal, below);
                    n++;
                }
            }
            linkAxis = new byte[links.a.Length];
            for (int i = n; i < links.a.Length; i++) linkAxis[i] = (byte)LeastCommon(s.elements[pieces.elementOf[links.a[i]]].bounds, s.elements[pieces.elementOf[links.b[i]]].bounds, Vector3.one);
        }

        // How stiffly a face passes weight on, by the way it looks. (standing: so many square metres of it have something above or below them.)
        float Passes(int link, Vector3 normal, float standing)
        {
            int m = pieces.elementOf[links.a[link]];
            Vector3 a = strainParts.pieceGive[links.a[link]], b = strainParts.pieceGive[links.b[link]];
            float area = links.area[link], level = area * Mathf.Abs(normal.y);
            if (pieces.flat[m])
            {
                float down = Mathf.Min(level, standing);
                return down / (a.y + b.y) + Along(m, normal * (area - down), pieces.centre[links.b[link]] - pieces.centre[links.a[link]]);
            }
            float passes = level / (a.y + b.y), sideways = normal.x * normal.x + normal.z * normal.z;
            if (sideways > 1e-8f) passes += (area - level) * (normal.x * normal.x / (a.x + b.x) + normal.z * normal.z / (a.z + b.z)) / sideways;
            return passes;
        }

        // Through a floor from the middle of one piece to that of the next, as through one plate: however it is cut, as a whole it bends the same.
        float Along(int m, Vector3 face, Vector3 way)
        {
            var size = structure.elements[m].bounds.size;
            float far = way.x * way.x * StrainParts.Sideways(size.y, size.x) + way.y * way.y + way.z * way.z * StrainParts.Sideways(size.y, size.z);
            // (Lumps that wrap round each other can lie the wrong way round for their face: they still hold together.)
            float across = Mathf.Max(Mathf.Abs(Vector3.Dot(face, way)), 0.05f * face.magnitude * way.magnitude);
            return strainParts.Stiffness(m) * across / Mathf.Max(1e-6f, far);
        }

        // Per floor, where something stands on it or under it, seen from above: all the two have in common or, of what stands
        // askew, squares about where they meet.
        List<Rect>[] WhereItStands()
        {
            var standing = new List<Rect>[pieces.flat.Length];
            for (int m = 0; m < pieces.flat.Length; m++) if (pieces.flat[m]) standing[m] = new List<Rect>();
            foreach (var (pair, (area, joined)) in FloorJoints())
            {
                var squares = new List<Rect>();
                foreach (var l in joined) squares.Add(Square(new Vector2(l.point.x, l.point.z), Vector2.one * Mathf.Sqrt(l.area)));
                if (pair.b >= 0)
                {
                    Bounds p = structure.elements[pair.a].bounds, q = structure.elements[pair.b].bounds;
                    Vector3 from = Vector3.Max(p.min, q.min), to = Vector3.Min(p.max, q.max);
                    var both = Rect.MinMaxRect(from.x, from.z, to.x, to.z);
                    if (both.width > 0f && both.height > 0f && area > 0.5f * both.width * both.height) { squares.Clear(); squares.Add(both); }
                }
                if (pieces.flat[pair.a]) standing[pair.a].AddRange(squares);
                if (pair.b >= 0 && pieces.flat[pair.b]) standing[pair.b].AddRange(squares);
            }
            return standing;

            static Rect Square(Vector2 middle, Vector2 size) => new(middle - size * 0.5f, size);
        }

        // By which links every floor is joined to what lies on it or under it (-1 the ground), and over how much area.
        Dictionary<(int a, int b), (float area, List<BakedLink> joined)> FloorJoints()
        {
            var joints = new Dictionary<(int a, int b), (float area, List<BakedLink> joined)>();
            foreach (var l in structure.links)
            {
                int a = pieces.elementOf[l.a], b = l.b < 0 ? -1 : pieces.elementOf[l.b];
                if (!pieces.flat[a] && (b < 0 || !pieces.flat[b])) continue;
                if (b >= 0 && LeastCommon(structure.elements[a].bounds, structure.elements[b].bounds, Vector3.one) != 1) continue;
                if (!joints.TryGetValue((a, b), out var joint)) joint = (0f, new List<BakedLink>());
                joint.joined.Add(l);
                joints[(a, b)] = (joint.area + l.area, joint.joined);
            }
            return joints;
        }

        /// <summary>The chunk of floor between two columns is as strong as they are: it was made for its part, by area, of what each of them was made for.</summary>
        internal void StrengthenWhereItStands()
        {
            foreach (var (pair, (area, joined)) in FloorJoints())
            {
                if (pair.b < 0 || pieces.flat[pair.a] == pieces.flat[pair.b] || area <= 0f) continue;
                foreach (var l in joined)
                {
                    int g = pieces.flat[pair.a] ? l.a : l.b;
                    strains.pieceHolds[g] = Mathf.Max(strains.pieceHolds[g], strains.elementHolds[pieces.flat[pair.a] ? pair.b : pair.a] * l.area / area);
                }
            }
        }

        // How much of that lies where two pieces are over each other, m2.
        static float OverEachOther(Bounds p, Bounds q, List<Rect> standing)
        {
            Vector3 from = Vector3.Max(p.min, q.min), to = Vector3.Min(p.max, q.max);
            float common = 0f;
            foreach (var square in standing)
            {
                float x = Mathf.Min(to.x, square.xMax) - Mathf.Max(from.x, square.xMin), z = Mathf.Min(to.z, square.yMax) - Mathf.Max(from.z, square.yMin);
                if (x > 0f && z > 0f) common += x * z;
            }
            return common;
        }

        // Two solids that touch overlap least across the face they touch by. 0 x, 1 y, 2 z.
        static int LeastCommon(Bounds p, Bounds q, Vector3 scale)
        {
            Vector3 common = Vector3.Scale(Vector3.Min(p.max, q.max) - Vector3.Max(p.min, q.min), scale);
            if (common.y <= common.x && common.y <= common.z) return 1;
            return common.x <= common.z ? 0 : 2;
        }

        /// <summary>The parts' own weights and the joints between them, as they are numbered now; those that hang on nothing are left out.</summary>
        internal void Fill(StrainSolver to, int parts, bool asBaked)
        {
            parts = strainParts.KeepHeld(parts, asBaked);
            to.Room(structure.pieceCount, links.a.Length + structure.pieceCount);
            to.parts = parts;
            for (int i = 0; i < parts; i++) to.weight[i] = pieces.MassOf(strainParts.partSource[i]);
            if (to.bend != null) spans.Fill(to.bend, to, asBaked);
            to.joints = 0;
            for (int i = 0; i < links.a.Length; i++)
            {
                int a = strainParts.partOf[links.a[i]], b = strainParts.partOf[links.b[i]];
                if (a < 0 || b < 0 || a == b || (!asBaked && links.broken[i])) continue;
                AddJoint(to, a, b, i < linkInside.Length ? linkInside[i] : links.area[i] / (strainParts.Give(a, linkAxis[i]) + strainParts.Give(b, linkAxis[i])), links.point[i]);
            }
            for (int g = 0; g < strainParts.partOf.Length; g++)
                if (strainParts.groundArea[g] > 0f && strainParts.partOf[g] >= 0) AddJoint(to, strainParts.partOf[g], -1, strainParts.groundArea[g] / strainParts.Give(strainParts.partOf[g], 1), pieces.centre[g]);
        }

        static void AddJoint(StrainSolver to, int a, int b, float stiffness, Vector3 at)
        {
            if (to.bend != null) to.bend.linkAt[to.joints] = at;
            to.links[to.joints++] = new StrainLink { a = a, b = b, stiffness = stiffness };
        }
    }
}
