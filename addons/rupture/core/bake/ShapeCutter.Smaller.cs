// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    // Each piece cut once more: what it breaks into when it lies loose and is struck again.
    internal sealed partial class ShapeCutter
    {
        const float LeastMass = 12f;        // kg, of a smaller piece: lighter ones are crumbs
        const float Coarser = 2f;           // than the pieces: there are many more of them, and each is small

        // (In a mesh of their own: what the building is drawn from as long as nobody strikes its rubble stays as it is.)
        void CutSmaller(BakedShape shape)
        {
            // Glass goes to shards at the first blow, and steel bends.
            if (element.whole || element.material.behaviour is BreakBehaviour.Glass or BreakBehaviour.Ductile) return;
            var smaller = new List<BakedPiece>();
            var first = new int[groups.Count + 1];
            var into = new Drawing();
            for (int g = 0; g < groups.Count; g++)
            {
                first[g] = smaller.Count;
                foreach (var (from, cells) in PartsOf(g, shape.pieces[g])) smaller.Add(PieceOf(from, cells, Coarser, into));
            }

            if (smaller.Count == 0) return;
            first[^1] = smaller.Count;
            (shape.smaller, shape.firstSmaller, shape.smallerMesh) = (smaller.ToArray(), first, into.Made(element.name + " smaller pieces"));
        }

        // The parts of a piece, each some cells of a solid. None: it is too light, or cannot be cut.
        List<(CellSolid from, List<int> cells)> PartsOf(int g, BakedPiece piece)
        {
            var parts = new List<(CellSolid, List<int>)>();
            float mass = piece.volume * scale * element.material.density;
            // (A piece as heavy as most comes apart into as many as were asked for, a lighter one into fewer.)
            int n = Mathf.Min(options.smallerPieces, Mathf.RoundToInt(mass / Mathf.Max(LeastMass, options.pieceMass / options.smallerPieces)), Mathf.FloorToInt(mass / LeastMass));
            if (n < 2 && mass >= 2f * LeastMass) n = 2;
            if (n < 2) return parts;
            if (groups[g].Count > 1)
            {
                foreach (var cells in Shared(groups[g], Mathf.Min(n, groups[g].Count))) parts.Add((solid, cells));
                return parts;
            }

            var cell = solid.cells[groups[g][0]];
            var pattern = element.material.behaviour == BreakBehaviour.Fibrous ? element.material.style.ToSettings(piece.bounds) : new FractureSettings();
            (pattern.of, pattern.seed, pattern.pieces, pattern.focus) = (element.name, 307 + g, n, piece.bounds.center);
            var cut = CellSolid.Build(cell, piece.bounds, pattern);
            if (cut.Count < 2) return parts;
            for (int c = 0; c < cut.Count; c++) parts.Add((cut, new List<int> { c }));
            return parts;
        }

        // The cells of a lump (bricks) shared out over so many smaller lumps: each goes with the nearest of as many of them that lie far apart.
        List<List<int>> Shared(List<int> cells, int count)
        {
            var middles = new List<Vector3>();
            for (int next = cells[0]; middles.Count < count; next = Farthest(cells, middles)) middles.Add(solid.centroids[next]);
            var lumps = middles.ConvertAll(_ => new List<int>());
            foreach (int c in cells) lumps[Nearest(middles, solid.centroids[c])].Add(c);
            lumps.RemoveAll(l => l.Count == 0);
            return lumps;
        }

        int Farthest(List<int> cells, List<Vector3> from)
        {
            int farthest = cells[0];
            float most = -1f;
            foreach (int c in cells)
            {
                float far = (solid.centroids[c] - from[Nearest(from, solid.centroids[c])]).sqrMagnitude;
                if (far <= most) continue;
                (most, farthest) = (far, c);
            }

            return farthest;
        }

        static int Nearest(List<Vector3> middles, Vector3 to)
        {
            int nearest = 0;
            for (int i = 1; i < middles.Count; i++) if ((middles[i] - to).sqrMagnitude < (middles[nearest] - to).sqrMagnitude) nearest = i;
            return nearest;
        }
    }
}
