using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// Draws the pieces of broken <see cref="BreakableObject"/>s together, where the graphics card can put them in their places: each is a mesh of its own,
    /// so by their own renderers each takes a draw or two, and again for its shadow. They join a few in a frame and draw themselves until then.
    /// <para>Added to the scene's <see cref="RuptureManager"/> when the first object breaks. It comes last in a frame, after whatever else moves a piece.</para>
    /// </summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(32000)]
    [DisallowMultipleComponent]
    sealed class MergedLoose : MonoBehaviour
    {
        /// <summary>With fewer pieces than this nothing is merged: they cost less than what merging takes by itself.</summary>
        internal const int Fewest = 150;

        const double MostMs = 0.3;      // a frame spends on taking pieces in
        const int WarmFrames = 3, MostWaits = 10;
        const int LookedAt = 32;        // pieces a frame looks at, for what the game changed about them

        static MergedLoose instance;
        static bool? possible;

        readonly Queue<BreakableObject> broken = new();     // of which all pieces are still to be looked at, or the rest of them
        readonly Queue<GameObject> asking = new();
        readonly List<MergedLot> lots = new();
        readonly Stack<MergedLot> ahead = new();            // one at most, empty and ready
        readonly List<Material> wears = new();
        readonly Stopwatch joining = new();
        RuptureManager manager;
        int lookingLot, lookingSlot, warming, nextOfBroken, askedIn, waited;
        Mesh speck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            possible = null;
            IsAdding = false;
        }

        /// <summary>Whether a piece is being taken in now.</summary>
        internal static bool IsAdding { get; private set; }

        /// <summary>How many pieces are drawn together.</summary>
        internal static int Pieces
        {
            get
            {
                int n = 0;
                if (instance) foreach (var lot in instance.lots) n += lot.Count;
                return n;
            }
        }

        /// <summary>How many draws they took in the last frame. A shadow draws each again.</summary>
        internal static int Draws
        {
            get
            {
                int n = 0;
                if (instance) foreach (var lot in instance.lots) n += lot.Draws;
                return n;
            }
        }

        /// <summary>How often pieces were put in their places (for the tests).</summary>
        internal static int Gatherings
        {
            get
            {
                int n = 0;
                if (instance) foreach (var lot in instance.lots) n += lot.Gatherings;
                return n;
            }
        }

        /// <summary>A piece came into the scene: it may be drawn with others.</summary>
        internal static void Ask(GameObject piece)
        {
            if (!IsReady) return;
            instance.asking.Enqueue(piece);
            instance.askedIn = Time.frameCount;
        }

        /// <summary>The same for all the pieces of an object that broke.</summary>
        internal static void Ask(BreakableObject broke)
        {
            if (!IsReady) return;
            instance.broken.Enqueue(broke);
            instance.askedIn = Time.frameCount;
        }

        static bool IsReady
        {
            get
            {
                if (!instance) Begin(RuptureManager.Instance);
                return instance;
            }
        }

        /// <summary>It gets ready, if the manager asks for it and the graphics card can: as soon as there is something that can break.</summary>
        internal static void Begin(RuptureManager on)
        {
            if (instance || !on || !on.mergeLoosePieces) return;
            possible ??= MergedCard.IsPossible;
            if (!possible.Value) return;
            instance = on.gameObject.AddComponent<MergedLoose>();
            instance.hideFlags = HideFlags.HideInInspector | HideFlags.DontSave;
            instance.manager = on;
        }

        /// <summary>It was switched on in play: the pieces that are there already may be drawn together too.</summary>
        internal static void AskAll()
        {
            foreach (var one in BreakableObject.Everything)
                if (one.Maker.made.Count > 0) Ask(one);
        }

        /// <summary>A piece draws itself from here on, at once.</summary>
        internal static void Alone(GameObject piece)
        {
            if (piece && piece.TryGetComponent<MergedPiece>(out var merged)) merged.Leave();
        }

        void LateUpdate()
        {
            using var perf = RupturePerf.Measure("Loose.Draw");
            if (!manager || !manager.mergeLoosePieces)
            {
                // (Switched off first: then every piece draws itself in this very frame.)
                enabled = false;
                Destroy(this);
                return;
            }

            foreach (var lot in lots) lot.LookAtMaterials();
            LookForChanges();
            LetSomeIn();
            DropEmpty();
            PrepareNext();
            foreach (var lot in lots) lot.Look();
            foreach (var lot in lots) lot.Draw();
        }

        void LetSomeIn()
        {
            if (asking.Count + broken.Count == 0) return;
            // (The frame of a break has enough to do. But where something breaks all the time, they cannot wait for ever.)
            if (askedIn == Time.frameCount && ++waited < MostWaits) return;
            waited = 0;
            if (Coming + Pieces < Fewest) return;
            joining.Restart();
            while (joining.Elapsed.TotalMilliseconds < MostMs && Next(out var piece))
                if (piece && piece.activeInHierarchy) LetIn(piece);
        }

        int Coming
        {
            get
            {
                int n = asking.Count - nextOfBroken;
                foreach (var one in broken) if (one) n += one.Maker.made.Count;
                return n;
            }
        }

        bool Next(out GameObject piece)
        {
            while (broken.Count > 0)
            {
                var one = broken.Peek();
                if (one && nextOfBroken < one.Maker.made.Count)
                {
                    piece = one.Maker.made[nextOfBroken++];
                    return true;
                }

                broken.Dequeue();
                nextOfBroken = 0;
            }

            return asking.TryDequeue(out piece);
        }

        void LetIn(GameObject piece)
        {
            bool had = piece.TryGetComponent<MergedPiece>(out var merged);
            if (had && merged.Lot != null)
            {
                // (Asked again when it comes loose, which can put it on another layer.)
                if (!Changed(merged)) return;
                merged.Leave();
            }

            if (!CanJoin(piece, out var own, out var mesh)) return;
            if (!had)
            {
                IsAdding = true;
                merged = piece.AddComponent<MergedPiece>();
                IsAdding = false;
            }

            LotFor(new MergedLot.Kind(own, mesh), mesh).Add(merged, own, mesh, wears);
        }

        // Drawn with others it has to look as it does alone. (One that can break or melt by itself changes its own mesh.)
        bool CanJoin(GameObject piece, out MeshRenderer own, out Mesh mesh)
        {
            mesh = null;
            if (!piece.TryGetComponent(out own) || !own.enabled || !own.receiveShadows || own.HasPropertyBlock()) return false;
            if (!piece.TryGetComponent<MeshFilter>(out var filter) || piece.TryGetComponent<BreakableObject>(out _) || piece.TryGetComponent<MeltableObject>(out _) || piece.TryGetComponent<DentableObject>(out _)) return false;
            mesh = filter.sharedMesh;
            if (!mesh || !mesh.isReadable || mesh.vertexCount > MergedLot.Corners) return false;
            own.GetSharedMaterials(wears);
            return wears.Count == mesh.subMeshCount && wears.TrueForAll(BuildingDraw.CanMerge) && (!MergedCoordinates.On(mesh) || wears.TrueForAll(MergedCoordinates.AreFor));
        }

        MergedLot LotFor(MergedLot.Kind kind, Mesh mesh)
        {
            // (The last first: those before it are full.)
            for (int i = lots.Count - 1; i >= 0; i--) if (lots[i].Of.Equals(kind) && lots[i].HasRoomFor(mesh)) return lots[i];
            var lot = !kind.Coloured && ahead.Count > 0 && ahead.Peek().HasRoomFor(mesh) ? ahead.Pop() : new MergedLot(kind.Coloured);
            lot.Of = kind;
            lots.Add(lot);
            return lot;
        }

        // One lot is ready before it is needed: making it takes longer than a frame has to spare.
        void PrepareNext()
        {
            if (asking.Count + broken.Count > 0 && Pieces + lots.Count > 0) return;
            if (ahead.Count == 0)
            {
                ahead.Push(new MergedLot(false));
                warming = WarmFrames;
                return;
            }

            if (warming == 0) return;
            warming--;
            if (!speck) speck = Speck();
            ahead.Peek().Warm(speck, LooksToCome(out var at), at);
        }

        // What the first object that stands will show in pieces: its own material, and the one of its inside.
        static Material[] LooksToCome(out Vector3 at)
        {
            at = Vector3.zero;
            foreach (var one in BreakableObject.Everything)
            {
                if (!one.Sources.shown || !BuildingDraw.CanMerge(one.Sources.shown.sharedMaterial)) continue;
                at = one.transform.position;
                var outside = one.Sources.shown.sharedMaterial;
                return new[] { outside, BuildingDraw.CanMerge(one.inside) ? one.inside : outside };
            }

            return System.Array.Empty<Material>();
        }

        static Mesh Speck()
        {
            var mesh = new Mesh
            {
                name = "Rupture speck", hideFlags = HideFlags.HideAndDontSave, vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back }, uv = new Vector2[3],
            };
            mesh.tangents = new[] { new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f) };
            return mesh;
        }

        void DropEmpty()
        {
            for (int i = lots.Count - 1; i >= 0; i--)
            {
                if (lots[i].Count > 0) continue;
                lots[i].Dispose();
                lots.RemoveAt(i);
            }
        }

        // The game gave a piece another material, or hid it, without a word to Rupture: seen within a second or two.
        void LookForChanges()
        {
            for (int n = Mathf.Min(LookedAt, Pieces); n > 0; n--)
            {
                if (lookingLot >= lots.Count) lookingLot = 0;
                if (lookingSlot >= lots[lookingLot].Count)
                {
                    lookingSlot = 0;
                    lookingLot = (lookingLot + 1) % lots.Count;
                    continue;
                }

                var piece = lots[lookingLot].At(lookingSlot++);
                if (!Changed(piece)) continue;
                piece.Leave();
                asking.Enqueue(piece.gameObject);
            }
        }

        bool Changed(MergedPiece piece)
        {
            var lot = piece.Lot;
            if (!CanJoin(piece.gameObject, out var own, out var mesh) || mesh != piece.Shape || !lot.Of.Equals(new MergedLot.Kind(own, mesh))) return true;
            for (int i = 0; i < wears.Count; i++) if (!lot.Wears(piece.Shares[i], wears[i])) return true;
            return false;
        }

        // (Also when it is switched off in play, or the scene goes: every piece draws itself again.)
        void OnDisable()
        {
            foreach (var lot in lots) lot.Dispose();
            lots.Clear();
            while (ahead.Count > 0) ahead.Pop().Dispose();
            Disposal.Drop(ref speck);
            asking.Clear();
            broken.Clear();
            if (instance == this) instance = null;
            if (BakedBuilding.All.Count == 0) MergedMesh.ClearSpare();
        }
    }
}
