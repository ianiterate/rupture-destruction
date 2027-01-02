using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// Draws loose pieces from meshes that are written once and stay on the graphics card: in a frame only a small table of where they are is sent, and the shapes of those that came loose
    /// in it. For materials whose shader looks a piece's place up (Shaders/RupturePlaced.hlsl), where no compute shader can merge them, as in a browser. The rest is left to
    /// <see cref="MergedDraw"/>.
    /// </summary>
    sealed class PlacedDraw : IDisposable
    {
        /// <summary>The most corners a part may have: a larger one is as well off with a draw of its own.</summary>
        internal const int MostCorners = 3000;

        // A page takes so many corners, and one that holds fewer than an open one may is written anew with what comes loose next, so that a handful of pieces do not each get a draw.
        const int PageCorners = 12288, OpenCorners = 6144;

        // A page of which less than a third is still there is given up, if it was worth keeping.
        const int LeftOver = 3, SmallPage = 512;

        readonly MergedShapes shapes;
        readonly PlacedTable table = new();
        readonly Dictionary<(long thing, long key), PlacedPiece> pieces = new(256);
        readonly Dictionary<int, PlacedGroup> groups = new();
        readonly List<PlacedPiece> gone = new();
        readonly List<PlacedPage> written = new();
        PlacedPiece last;
        int gathering, here;

        /// <summary>Initializes a new instance of the <see cref="PlacedDraw"/> class.</summary>
        /// <param name="shapes">What the parts were looked up in.</param>
        internal PlacedDraw(MergedShapes shapes) => this.shapes = shapes;

        /// <summary>How many corners were written, since the start: for the tests.</summary>
        internal int CornersWritten { get; private set; }

        /// <summary>The meshes that are drawn: for the tests.</summary>
        internal IEnumerable<Mesh> Meshes
        {
            get
            {
                foreach (var group in groups.Values)
                    foreach (var page in group.pages) yield return page.Mesh;
            }
        }

        /// <summary>Where a piece is, as the shader finds it: for the tests.</summary>
        /// <param name="number">Its number.</param>
        /// <returns>Its matrix.</returns>
        internal Matrix4x4 PlaceOf(int number) => table.Of(number);

        /// <summary>Starts a new gathering. What is not added again is not there any more.</summary>
        internal void Begin()
        {
            gathering++;
            here = 0;
            last = null;
        }

        /// <summary>One part of something loose.</summary>
        /// <param name="part">Its shape.</param>
        /// <param name="thing">What it is of: the same number in every frame.</param>
        /// <param name="key">Which part of that it is, in which material, with a shadow or not.</param>
        /// <param name="material">The number of its material.</param>
        /// <param name="shadow">Whether it casts one.</param>
        /// <param name="at">Where it is.</param>
        internal void Add(MergedPart part, long thing, long key, int material, bool shadow, Matrix4x4 at)
        {
            var piece = last?.next;
            if (piece == null || piece.thing != thing || piece.key != key || piece.page == null) pieces.TryGetValue((thing, key), out piece);
            if (piece == null)
            {
                piece = new PlacedPiece { thing = thing, key = key, number = table.Take(), part = part, mirrored = at.determinant < 0f, group = GroupOf(material, shadow) };
                pieces.Add((thing, key), piece);
                piece.group.fresh.Add(piece);
                Put(piece, at);
            }
            else if (!piece.at.Equals(at)) Put(piece, at);

            if (piece.seen != gathering) here++;
            piece.seen = gathering;
            if (last != null) last.next = piece;
            last = piece;
        }

        PlacedGroup GroupOf(int material, bool shadow)
        {
            int key = (material << 1) | (shadow ? 1 : 0);
            if (!groups.TryGetValue(key, out var group)) groups[key] = group = new PlacedGroup { material = material, shadow = shadow };
            return group;
        }

        void Put(PlacedPiece piece, Matrix4x4 at)
        {
            piece.at = at;
            var box = shapes.Boxes[piece.part.box];
            piece.middle = at.MultiplyPoint3x4(box.center);
            // (As far as it can reach whichever way it is turned.)
            float scale = Mathf.Max(at.GetColumn(0).sqrMagnitude, at.GetColumn(1).sqrMagnitude, at.GetColumn(2).sqrMagnitude);
            piece.reach = Mathf.Sqrt(scale * box.extents.sqrMagnitude);
            piece.page?.Moved();
            table.Put(piece.number, at);
        }

        /// <summary>Hands what is new to the graphics card: where pieces are, and the shapes of those it has not.</summary>
        internal void End()
        {
            using var perf = RupturePerf.Measure("Baked.Place");
            if (here < pieces.Count) Leave();
            foreach (var group in groups.Values) Gather(group);
            PlacedPage.Write(written, shapes);
            written.Clear();
            foreach (var group in groups.Values)
                foreach (var page in group.pages) page.Box();
            table.Send();
        }

        // What was not added this time.
        void Leave()
        {
            gone.Clear();
            foreach (var piece in pieces.Values) if (piece.seen != gathering) gone.Add(piece);
            foreach (var piece in gone)
            {
                pieces.Remove((piece.thing, piece.key));
                table.Hide(piece.number);
                piece.next = null;
                if (piece.page != null)
                {
                    piece.page.Leave(piece);
                    piece.page = null;
                }
                else
                {
                    piece.group.fresh.Remove(piece);
                    table.Give(piece.number);
                }
            }

            gone.Clear();
        }

        // What is new goes in the last page, written anew with it as long as that is small, and then in others.
        void Gather(PlacedGroup group)
        {
            GiveUpPages(group);
            var fresh = group.fresh;
            if (fresh.Count == 0) return;
            if (group.pages.Count > 0 && group.pages[^1].Corners < OpenCorners) Reopen(group, group.pages.Count - 1);
            PlacedPage page = null;
            foreach (var piece in fresh)
            {
                if (page == null || page.Corners + piece.part.vertexCount > PageCorners)
                {
                    page = new PlacedPage();
                    group.pages.Add(page);
                    written.Add(page);
                }

                page.Add(piece);
                CornersWritten += piece.part.vertexCount;
            }

            fresh.Clear();
        }

        // Pages with nothing left in them, and one in a frame of those with little left.
        void GiveUpPages(PlacedGroup group)
        {
            bool reopened = false;
            for (int i = group.pages.Count - 1; i >= 0; i--)
            {
                var page = group.pages[i];
                bool little = page.Live * LeftOver < page.Corners && page.Corners > SmallPage && !reopened;
                if (page.Live > 0 && !little) continue;
                reopened |= page.Live > 0;
                Reopen(group, i);
            }
        }

        // The page goes, and what is still in it is written with the next.
        void Reopen(PlacedGroup group, int number)
        {
            var page = group.pages[number];
            foreach (var piece in page.Pieces)
            {
                piece.page = null;
                group.fresh.Add(piece);
            }

            page.Drop(table);
            group.pages.RemoveAt(number);
        }

        /// <summary>Draws what was gathered.</summary>
        /// <param name="materials">The materials.</param>
        /// <param name="shadows">How what casts a shadow does that.</param>
        /// <param name="layer">The layer it is on.</param>
        /// <returns>How many calls that took.</returns>
        internal int Draw(Material[] materials, ShadowCastingMode shadows, int layer)
        {
            int calls = 0;
            foreach (var group in groups.Values)
            {
                if (group.pages.Count == 0) continue;
                var how = new RenderParams(materials[group.material]) { shadowCastingMode = group.shadow ? shadows : ShadowCastingMode.Off, receiveShadows = true, layer = layer, matProps = table.Block };
                foreach (var page in group.pages) Graphics.RenderMesh(how, page.Mesh, 0, Matrix4x4.identity);
                calls += group.pages.Count;
            }

            return calls;
        }

        /// <summary>How many corner numbers the last gathering has in a material: for the tests.</summary>
        /// <param name="material">Its number.</param>
        /// <returns>The sum.</returns>
        internal int IndicesOf(int material)
        {
            int n = 0;
            foreach (var piece in pieces.Values) if (piece.group.material == material) n += piece.part.indexCount;
            return n;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var group in groups.Values)
                foreach (var page in group.pages) page.Drop(table);
            groups.Clear();
            pieces.Clear();
            table.Dispose();
        }
    }
}
