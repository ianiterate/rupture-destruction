// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The pieces of an object that stands, made before anything strikes it and kept switched off: making them is most of what the
    /// frame of a break costs. A few are made in each frame, and no more of them wait in all than <see cref="RuptureManager.piecesAhead"/> allows.
    /// </summary>
    sealed class ReadyPieces
    {
        const double MostInFrame = 0.5;     // ms, over all objects

        static readonly Stopwatch making = new();
        static int frame = -1, waiting;

        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSources sources;
        readonly ObjectCutting cutting;
        readonly PieceLooks looks;

        // What they hang under until they are needed, out of the way of what the game looks for.
        GameObject shelf;
        PieceMould mould;
        List<Mesh> cut;     // the cut they are of
        GameObject[] pieces;
        int[] layers;
        int room;       // how many places it holds of those there are
        // How the object was when they were made: they fit only one that is still so.
        List<Material> faces, insides;
        Look look;

        /// <summary>What a piece takes from its object.</summary>
        readonly struct Look : System.IEquatable<Look>
        {
            readonly string name;
            readonly int layer;
            readonly Vector3 scale;
            readonly float density;
            readonly bool held;
            readonly UnityEngine.Rendering.ShadowCastingMode shadows;

            internal Look(BreakableObject target, Renderer drawn)
            {
                var above = target.transform.parent;
                name = target.name; layer = target.gameObject.layer; held = target.holdTogether; density = target.Material.density;
                scale = above ? above.lossyScale : Vector3.one;
                shadows = drawn ? drawn.shadowCastingMode : default;
            }

            public bool Equals(Look other) => name == other.name && layer == other.layer && held == other.held && scale == other.scale && Mathf.Approximately(density, other.density) && shadows == other.shadows;
            public override bool Equals(object obj) => obj is Look other && Equals(other);
            public override int GetHashCode() => System.HashCode.Combine(name, layer, scale, density);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { waiting = 0; frame = -1; }

        /// <summary>Initializes a new instance of the <see cref="ReadyPieces"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ReadyPieces(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            sources = target.Sources;
            cutting = target.Cutting;
            looks = target.Looks;
        }

        /// <summary>How many of its pieces are made, from the first on.</summary>
        internal int Count { get; private set; }

        /// <summary>How many places are taken, over all objects.</summary>
        internal static int Waiting => waiting;

        /// <summary>Makes some more, if there is time for it in this frame and room for them.</summary>
        internal void MakeSome()
        {
            if (pieces != null && !ReferenceEquals(cut, cutting.meshes)) Drop();
            if ((pieces != null && Count == pieces.Length) || target.IsBroken || target.HasBrokenVersion) return;
            if (cutting.arrays == null || cutting.arrays.Count == 0 || !cutting.Ready || !HasTime()) return;
            if (pieces == null && !Begin()) return;
            // (What it hung on went, and they with it: a scene was unloaded.)
            if (!shelf) { Drop(); return; }
            making.Start();
            while (Count < pieces.Length && making.Elapsed.TotalMilliseconds < MostInFrame) MakeNext();
            making.Stop();
        }

        static bool HasTime()
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; making.Reset(); }
            return making.Elapsed.TotalMilliseconds < MostInFrame;
        }

        bool Begin()
        {
            int n = cutting.arrays.Count;
            if (waiting + n > RuptureManager.MostPiecesAhead) return false;
            room = n;
            waiting += n;
            cut = cutting.meshes;
            shelf = new GameObject(target.name + " (pieces ahead)") { hideFlags = HideFlags.HideInHierarchy };
            shelf.SetActive(false);
            // (Under it and off again: so it is in the same scene.)
            shelf.transform.SetParent(transform, false);
            shelf.transform.SetParent(null, false);
            looks.Read();
            faces = looks.wornFaces; insides = looks.wornInsides;
            look = new Look(target, sources.shown);
            mould = new PieceMould(transform, sources.shown, transform.parent, n, !target.holdTogether, shelf.transform);
            pieces = new GameObject[n];
            layers = new int[n];
            return true;
        }

        void MakeNext()
        {
            int i = Count;
            pieces[i] = Cast(i, mould);
            layers[i] = pieces[i].layer;
            Count++;
        }

        /// <summary>One of the pieces, complete but still switched off.</summary>
        internal GameObject Cast(int i, PieceMould from)
        {
            var go = from.Next(cutting.meshes[i], cutting.hulls[i], looks.Wear(cutting.arrays[i]), cutting.names[i]);
            if (from.Loose) PieceMaker.AddBody(go, MassOf(i));
            if (!cutting.isBaked) MadeMeshes.On(go, cutting.meshes[i], cutting.hulls[i]);
            return go;
        }

        /// <summary>What a piece weighs, kg.</summary>
        internal float MassOf(int i) => cutting.arrays[i].volume * target.Material.density;

        /// <summary>Before a break: whether they still fit the object as it is now. Those that do not are thrown away.</summary>
        internal void Check()
        {
            if (pieces == null) return;
            looks.Read();
            bool fit = shelf && shelf.scene == target.gameObject.scene && ReferenceEquals(cut, cutting.meshes)
                && look.Equals(new Look(target, sources.shown)) && Same(faces, looks.wornFaces) && Same(insides, looks.wornInsides);
            if (!fit) Drop();
        }

        static bool Same(List<Material> a, List<Material> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (!ReferenceEquals(a[i], b[i])) return false;
            return true;
        }

        /// <summary>A piece leaves the shelf for where the object stands, still switched off.</summary>
        /// <param name="i">Which.</param>
        /// <param name="parent">What it hangs under from here on, or null.</param>
        internal GameObject Take(int i, Transform parent)
        {
            var piece = pieces[i];
            var t = piece.transform;
            t.SetParent(parent, false);
            // (Its size was made for what the object hangs under.)
            if (parent != transform.parent) t.localScale = PieceMould.ScaleUnder(parent);
            t.SetPositionAndRotation(transform.position, transform.rotation);
            // (The layers for rubble may have been set since.)
            int layer = target.holdTogether ? 0 : RuptureManager.LayerFor(MassOf(i), false);
            if (layer > 0 && layer != layers[i]) piece.layer = layer;
            RuptureWorld.Adopt(piece);
            return piece;
        }

        /// <summary>Those that were not taken go, and their places are free for others.</summary>
        internal void Drop()
        {
            if (pieces == null) return;
            waiting -= room;
            Disposal.Destroy(shelf);
            shelf = null; mould = null; cut = null; pieces = null; layers = null; faces = null; insides = null;
            Count = room = 0;
        }
    }
}
