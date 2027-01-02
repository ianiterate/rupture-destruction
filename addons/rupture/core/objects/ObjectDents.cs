// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The dents in an object of metal: what strikes it pushes its surface in, and a long thin one bends. The pieces it breaks into
    /// are bent as the whole was, and round what struck it. They are a look and no more: it is cut, weighs and collides as it was made.
    /// </summary>
    sealed class ObjectDents : System.IDisposable
    {
        const int Most = 24;                // dents
        const int MostAFrame = 3;           // pieces that are given their bent mesh in a frame
        const float MostEnergy = 4f;        // times what breaks it: a harder blow goes on, and does not bend it more

        readonly BreakableObject target;
        readonly ObjectSolid solid;
        readonly ObjectCutting cutting;
        readonly HeldPieces held;

        // A piece that is drawn bent.
        sealed class Piece
        {
            public MeshFilter filter;
            public Mesh straight;
            public BentMesh bent;
            public int shown;
        }

        readonly List<Piece> pieces = new();    // once it broke
        DentedMesh whole;
        bool failed, settled;
        int next;

        /// <summary>Initializes a new instance of the <see cref="ObjectDents"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectDents(BreakableObject target)
        {
            this.target = target;
            solid = target.Solid;
            cutting = target.Cutting;
            held = target.Held;
        }

        /// <summary>How many dents are in it (for the tests).</summary>
        internal int Count => whole?.Dents ?? 0;

        /// <summary>How it is bent. Null: it is not.</summary>
        internal BentShape Shape => whole?.Shape;

        // (A skinned mesh bends with its bones, and what melts has a shape of its own.)
        bool Dents => target.showDents && !failed && !settled && target.Material.behaviour == BreakBehaviour.Ductile && solid.filter && !target.HasBrokenVersion;

        /// <summary>A blow lands on it, whether it breaks it or not.</summary>
        /// <param name="point">Where, in the world.</param>
        /// <param name="way">The way it goes, of any length. None: towards its middle.</param>
        /// <param name="energy">What it brings, J.</param>
        /// <param name="radius">How large what brings it is, m.</param>
        internal void Struck(Vector3 point, Vector3 way, float energy, float radius)
        {
            if (!Dents || energy <= 0f || (target.IsBroken && held.objects == null)) return;
            if (whole == null)
            {
                whole = DentedMesh.Of(solid.filter);
                failed = whole == null;
                if (failed) return;
            }

            var frame = solid.Frame();
            if (held.objects != null)
            {
                int piece = held.NearestTo(point);
                if (piece < 0) return;
                frame = held.PlaceOf(piece);
            }

            var back = frame.inverse;
            Vector3 at = back.MultiplyPoint3x4(point), own = way == Vector3.zero ? whole.Shape.Middle - at : back.MultiplyVector(way);
            if (own == Vector3.zero) own = back.MultiplyVector(Vector3.down);
            var blow = new SteelGives.Blow { at = at, way = own.normalized, energy = Mathf.Min(energy, MostEnergy * target.BreakEnergy), radius = radius };
            whole.TakeOwn(blow, new SteelGives.Metal { section = target.Volume / Mathf.Max(1e-3f, whole.Length), yield = target.Material.tensile, softer = 1f, dents = Most });
        }

        /// <summary>It was cut from something that may be bent: it is bent as that was.</summary>
        /// <param name="from">The dents of that.</param>
        internal void Inherit(ObjectDents from)
        {
            if (from.whole == null || !from.whole.Shape.IsBent || !Dents) return;
            whole = DentedMesh.Of(solid.filter, from.whole.Shape);
            failed = whole == null;
            Follow();
        }

        /// <summary>It broke: from here on it is its pieces that are bent.</summary>
        /// <param name="piece">The number of a piece. They are told in order.</param>
        /// <param name="go">The piece.</param>
        internal void Made(int piece, GameObject go)
        {
            if (!Dents) return;
            while (pieces.Count <= piece) pieces.Add(null);
            pieces[piece] = new Piece { filter = go.GetComponent<MeshFilter>(), straight = cutting.meshes[piece], shown = -1 };
        }

        /// <summary>Every frame: shows what was bent since. (Of the pieces a few at a time, so that a break takes no longer.)</summary>
        internal void Follow()
        {
            if (whole == null) return;
            if (!target.IsBroken)
            {
                whole.Follow();
                solid.undented = whole.Shape.IsBent ? whole.Straight : null;
                return;
            }

            using var perf = RupturePerf.Measure("Dents.Follow");
            for (int looked = 0, made = 0; looked < pieces.Count && made < MostAFrame; looked++)
            {
                next = (next + 1) % pieces.Count;
                if (pieces[next] != null && Bend(pieces[next])) made++;
            }
        }

        bool Bend(Piece piece)
        {
            var shape = whole.Shape;
            if (piece.shown == shape.Changes || !piece.filter) return false;
            piece.shown = shape.Changes;
            if (!piece.straight || !shape.Moves(piece.straight.bounds) || !piece.straight.isReadable) return false;
            if (piece.bent == null)
            {
                piece.bent = new BentMesh(piece.straight, Vector3.one, shape);
                MadeMeshes.Take(piece.bent.Mesh);
                MadeMeshes.On(piece.filter.gameObject, piece.bent.Mesh);
            }

            piece.bent.Follow();
            piece.filter.sharedMesh = piece.bent.Mesh;
            RuptureManager.Reshaped(piece.filter.gameObject);
            RuptureMarks.Reshaped(piece.filter);
            return true;
        }

        /// <summary>Heat bends it from here on: the shape it has now is the one it was made in.</summary>
        internal void Settle()
        {
            settled = true;
            solid.undented = null;
        }

        /// <summary>It has no dents any more: it is whole again, or gone.</summary>
        internal void Forget()
        {
            foreach (var piece in pieces) if (piece?.bent != null) MadeMeshes.Give(piece.bent.Mesh);
            pieces.Clear();
            next = 0;
            settled = false;
            solid.undented = null;
            whole?.SetBack();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Forget();
            whole?.Dispose();
            whole = null;
        }
    }
}
