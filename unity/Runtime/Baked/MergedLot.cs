using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Jobs;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// Pieces of breakable objects that are drawn together, one mesh for each material: as many as fit, all on one layer. While none of them moves
    /// nothing is worked out. The shapes of those that left stay until the last has gone, which is why a lot is no larger.
    /// </summary>
    sealed class MergedLot : IDisposable
    {
        /// <summary>The most corners and corner numbers in a lot, but for a piece that has more by itself.</summary>
        internal const int Corners = 1 << 16, Numbers = Corners * 2;

        const int AtOnce = 64;      // pieces a thread looks at in one go

        /// <summary>What all in a lot have alike.</summary>
        internal readonly struct Kind : IEquatable<Kind>
        {
            readonly int layer;
            readonly ShadowCastingMode shadows;
            readonly bool coloured;

            internal Kind(MeshRenderer own, Mesh mesh)
            {
                layer = own.gameObject.layer;
                shadows = own.shadowCastingMode;
                coloured = mesh.HasVertexAttribute(VertexAttribute.Color);
            }

            internal int Layer => layer;
            internal ShadowCastingMode Shadows => shadows;
            internal bool Coloured => coloured;

            public bool Equals(Kind other) => layer == other.layer && shadows == other.shadows && coloured == other.coloured;
            public override bool Equals(object obj) => obj is Kind other && Equals(other);
            public override int GetHashCode() => HashCode.Combine(layer, (int)shadows, coloured);
        }

        readonly MergedPool pool;
        readonly MergedDraw draw;
        readonly List<MergedPiece> pieces = new();
        readonly List<Material> materials = new();
        Material[] worn = Array.Empty<Material>();
        TransformAccessArray where = new(256);
        NativeArray<Matrix4x4> places = new(256, Allocator.Persistent);
        NativeArray<byte> moved = new(1, Allocator.Persistent);
        JobHandle reading;
        int corners, numbers, gathered;
        long nextKey;
        bool anew;      // one left: the others have other numbers now

        /// <summary>Initializes a new instance of the <see cref="MergedLot"/> class.</summary>
        /// <param name="coloured">Whether its pieces have vertex colours.</param>
        internal MergedLot(bool coloured)
        {
            pool = new MergedPool(Corners, Numbers, coloured);
            draw = new MergedDraw(pool, true, false, Corners / 2);
        }

        /// <summary>What its pieces have alike: set when the first comes.</summary>
        internal Kind Of { get; set; }

        /// <summary>
        /// Draws a speck too small to see in each of these materials, before there are any pieces. The graphics card then has the meshes and has prepared what it
        /// needs, which takes some milliseconds the first time: not in the frame after a blow.
        /// </summary>
        /// <param name="speck">The mesh, large enough to see.</param>
        /// <param name="wears">The materials.</param>
        /// <param name="at">Where.</param>
        internal void Warm(Mesh speck, Material[] wears, Vector3 at)
        {
            var part = pool.Find(-1, speck, 0);
            corners = part.vertexCount;
            numbers = part.indexCount;
            draw.Begin();
            for (int i = 0; i < wears.Length; i++) draw.Add(part, i, true, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * 0.0005f));
            draw.End();
            draw.Draw(wears, ShadowCastingMode.On, 0);
            anew = true;
        }

        /// <summary>How many pieces are in it.</summary>
        internal int Count => pieces.Count;

        /// <summary>How many draws it took in the last frame. A shadow draws each again.</summary>
        internal int Draws { get; private set; }

        /// <summary>How often its pieces were put in their places (for the tests).</summary>
        internal int Gatherings { get; private set; }

        /// <summary>One of its pieces.</summary>
        internal MergedPiece At(int slot) => pieces[slot];

        /// <summary>Whether there is room for one more mesh.</summary>
        internal bool HasRoomFor(Mesh mesh)
        {
            if (pieces.Count == 0 && corners == 0) return true;
            long more = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++) more += mesh.GetIndexCount(sub);
            return corners + mesh.vertexCount <= Corners && numbers + more <= Numbers;
        }

        /// <summary>Takes a piece in, if all of it can be drawn with others.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="own">What draws it now.</param>
        /// <param name="mesh">What it is drawn as.</param>
        /// <param name="wears">Its materials, one for each part of the mesh.</param>
        /// <returns>False: it cannot, and goes on drawing itself.</returns>
        internal bool Add(MergedPiece piece, MeshRenderer own, Mesh mesh, List<Material> wears)
        {
            var shares = new MergedPiece.Share[mesh.subMeshCount];
            for (int sub = 0; sub < shares.Length; sub++)
            {
                var part = pool.Find(nextKey++, mesh, sub, true);
                if (part.indexCount == 0) return false;
                corners += part.vertexCount;
                numbers += part.indexCount;
                shares[sub] = new MergedPiece.Share { part = part, material = NumberOf(wears[sub]) };
            }

            piece.Slot = pieces.Count;
            pieces.Add(piece);
            where.Add(piece.transform);
            MergedShapes.Grow(ref places, pieces.Count);
            piece.Join(this, own, mesh, shares);
            return true;
        }

        /// <summary>Whether a share of a piece is drawn in a material.</summary>
        internal bool Wears(MergedPiece.Share share, Material material) => worn[share.material] == material;

        int NumberOf(Material material)
        {
            int number = materials.IndexOf(material);
            if (number >= 0) return number;
            materials.Add(material);
            worn = materials.ToArray();
            return materials.Count - 1;
        }

        /// <summary>A piece leaves. (Asked by the piece: see <see cref="MergedPiece.Leave"/>.)</summary>
        internal void Remove(MergedPiece piece)
        {
            int slot = piece.Slot, last = pieces.Count - 1;
            pieces[slot] = pieces[last];
            pieces[slot].Slot = slot;
            pieces.RemoveAt(last);
            where.RemoveAtSwapBack(slot);
            anew = true;
        }

        /// <summary>Begins to read where its pieces are.</summary>
        internal void Look()
        {
            if (pieces.Count == 0) return;
            moved[0] = 0;
            reading = new PlacesJob { places = places, moved = moved }.ScheduleReadOnly(where, AtOnce);
        }

        /// <summary>Draws its pieces for this frame.</summary>
        internal void Draw()
        {
            Draws = 0;
            if (pieces.Count == 0) return;
            reading.Complete();
            if (anew || gathered < pieces.Count || moved[0] != 0) Gather();
            Draws = draw.Draw(worn, Of.Shadows, Of.Layer);
        }

        // Those that were there before only have other places now; what is new comes after them.
        void Gather()
        {
            if (anew) { draw.Begin(); gathered = 0; }
            else draw.Again(places);
            for (; gathered < pieces.Count; gathered++)
                foreach (var share in pieces[gathered].Shares) draw.Add(share.part, share.material, true, places[gathered], gathered);
            draw.End();
            anew = false;
            Gatherings++;
        }

        /// <summary>One of its materials is gone: what wears it draws itself again. (Its renderer knows what to do without one.)</summary>
        internal void LookAtMaterials()
        {
            for (int number = 0; number < worn.Length; number++)
            {
                if (worn[number]) continue;
                for (int slot = pieces.Count - 1; slot >= 0; slot--)
                    if (Array.Exists(pieces[slot].Shares, share => share.material == number)) pieces[slot].Leave();
            }
        }

        /// <summary>All its pieces draw themselves again, and its memory goes.</summary>
        public void Dispose()
        {
            reading.Complete();
            for (int slot = pieces.Count - 1; slot >= 0; slot--) pieces[slot].Leave();
            draw.Dispose();
            pool.Dispose();
            where.Dispose();
            places.Dispose();
            moved.Dispose();
        }

        [BurstCompile]
        struct PlacesJob : IJobParallelForTransform
        {
            public NativeArray<Matrix4x4> places;

            // (Every thread writes the same to it.)
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<byte> moved;

            public void Execute(int index, TransformAccess transform)
            {
                if (!transform.isValid) return;
                var now = transform.localToWorldMatrix;
                if (places[index].Equals(now)) return;
                places[index] = now;
                moved[0] = 1;
            }
        }
    }
}
