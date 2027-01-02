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
    /// <para>Those of an object that stands and holds together can go further (see <see cref="RuptureManager.ReadyForFirstBlow"/>): they wait switched on,
    /// so that their colliders are made too, but out of reach of everything and not drawn. The first blow then moves all of them in at once. Until that
    /// moment nothing about the object is different. Those of an object that bursts can wait in the same way, each a body that sleeps (see
    /// <see cref="RuptureManager.ReadyToBurst"/>).</para>
    /// </summary>
    sealed class ReadyPieces
    {
        static readonly Stopwatch making = new();
        static int frame = -1, waiting;
        static int askedIn = -1;
        static BreakableObject next;

        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSources sources;
        readonly ObjectCutting cutting;
        readonly PieceLooks looks;
        readonly ObjectFooting footing;

        // What they hang under until they are needed, out of the way of what the game looks for.
        GameObject shelf;
        PieceMould mould;
        List<Mesh> cut;     // the cut they are of
        GameObject[] pieces;
        Renderer[] drawn;
        int[] layers;
        bool bursts, cameIn;     // they wait as bodies that sleep; and are where the object was
        bool lookedAhead, isOn;      // what the first blow asks is worked out; their shelf is on, and they are in the physics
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
            readonly bool held, standsBy;
            readonly UnityEngine.Rendering.ShadowCastingMode shadows;

            internal Look(BreakableObject target, Renderer drawn)
            {
                var above = target.transform.parent;
                name = target.name; layer = target.gameObject.layer; held = target.holdTogether; standsBy = CanStandBy(target); density = target.Material.density;
                scale = above ? above.lossyScale : Vector3.one;
                shadows = drawn ? drawn.shadowCastingMode : default;
            }

            public bool Equals(Look other) => name == other.name && layer == other.layer && held == other.held && standsBy == other.standsBy && scale == other.scale && Mathf.Approximately(density, other.density) && shadows == other.shadows;
            public override bool Equals(object obj) => obj is Look other && Equals(other);
            public override int GetHashCode() => System.HashCode.Combine(name, layer, scale, density);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { asleep.Clear(); waiting = shelves = 0; switchedOnAt = -1.0; frame = askedIn = -1; next = null; }

        /// <summary>Initializes a new instance of the <see cref="ReadyPieces"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ReadyPieces(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            sources = target.Sources;
            cutting = target.Cutting;
            looks = target.Looks;
            footing = target.Footing;
        }

        // Far above everything, where nothing falls to, and not so far that a place there is no longer exact.
        static readonly Vector3 OutOfReach = new(0f, 10000f, 0f);

        // (What moves gives its body to its pieces, which makes their colliders anew; what has bones gives each piece a place of its own.)
        // (Where every round has to be the same, the bodies in the scene are all part of it.)
        static bool CanStandBy(BreakableObject one) => !one.Solid.skinned && (one.holdTogether ? RuptureManager.ReadyForFirstBlow && !(one.body && !one.body.isKinematic) : RuptureManager.ReadyToBurst && !RuptureWorld.Repeats);

        // The bodies that wait.
        static readonly HashSet<Transform> asleep = new();

        /// <summary>Whether something is a body that waits for the blow.</summary>
        internal static bool Waits(Transform piece) => asleep.Contains(piece);

        // How far the shelves of those that stand by reach, and how many there are.
        static float along;
        static int shelves, lap;
        static double switchedOnAt = -1.0;      // the physics step that took in the last of them

        // Each object apart from the others in all three directions. The physics keeps what it holds sorted along each, and of two things at the same place the one that came
        // first stays in front: for objects that wait in one spot that would hang on how the frames fell, and with it how their rubble falls.
        // (Bodies that sleep may not touch those of another object either: they would wake each other, and fall. So what comes after the farthest starts again beside the first.)
        static Vector3 PlaceAside(float size)
        {
            const float Farthest = 5000f, Between = 1f;
            if (shelves++ == 0) { along = 0f; lap = 0; }
            if (along > Farthest) { along = 0f; lap = (lap + 1) % 3; }
            along += size;
            var place = OutOfReach + (Vector3.one * along) + (Vector3.right * (lap * 2f * Farthest));
            along += size + Between;
            return place;
        }

        /// <summary>Whether those that are made stand by with their colliders, and come in all at once.</summary>
        internal bool StandsBy { get; private set; }

        /// <summary>Whether all of them are made.</summary>
        internal bool All => IsMade && (isOn || !StandsBy);

        bool IsMade => pieces != null && Count == pieces.Length;

        /// <summary>How many of its pieces are made, from the first on.</summary>
        internal int Count { get; private set; }

        /// <summary>How many places are taken, over all objects.</summary>
        internal static int Waiting => waiting;

        /// <summary>Makes some more, if there is time for it in this frame and room for them.</summary>
        internal void MakeSome()
        {
            if (pieces != null && !ReferenceEquals(cut, cutting.meshes)) Drop();
            if (All || target.IsBroken || target.HasBrokenVersion) return;
            if (cutting.arrays == null || cutting.arrays.Count == 0 || !cutting.Ready || !HasTime()) return;
            if (pieces == null && waiting + cutting.arrays.Count > RuptureManager.MostPiecesAhead) return;
            if (CanStandBy(target) && !IsNext()) return;
            if (pieces == null)
            {
                if (!Begin()) return;
#if !GODOT
                RuptureManager.StandIn();
#endif
            }

            // (What it hung on went, and they with it: a scene was unloaded.)
            if (!shelf) { Drop(); return; }
            making.Start();
            // (What comes after the last of them has a frame of its own.)
            bool wasMade = IsMade;
            while (Count < pieces.Length && making.Elapsed.TotalMilliseconds < RuptureManager.PiecesAheadTime) MakeNext();
            if (wasMade) GetReady();
            if (All) askedIn = -1;

            making.Stop();
        }

        // What the first blow asks is worked out, and in a later frame all the pieces come on: in one physics step, and no other object's in the same, see
        // PlaceAside. (While the game stands still there are no steps to wait for.)
        void GetReady()
        {
            if (!StandsBy) return;
            if (!bursts && !lookedAhead)
            {
                target.Held.LookAhead();
                lookedAhead = true;
                return;
            }

            if (Time.timeScale > 0f && Time.fixedTimeAsDouble <= switchedOnAt) return;
            switchedOnAt = Time.fixedTimeAsDouble;
            if (bursts) foreach (var piece in pieces) PutToSleep(piece);
            else shelf.SetActive(true);
            isOn = true;
        }

        // Those that stand by are in the physics already, and how rubble falls goes by the order in which things came into it. So one object after
        // another has its pieces made, in the order the objects came into the scene: by turns, or the first to be cut first, the order would be another
        // with every run.
        bool IsNext()
        {
            if (askedIn != Time.frameCount) { askedIn = Time.frameCount; next = FirstInLine(); }
            return next == target;
        }

        static BreakableObject FirstInLine()
        {
            foreach (var one in BreakableObject.Everything)
                if (one.Ahead.StillComes) return one;
            return null;
        }

        // Whether its pieces are still to be made: being cut, or cut and not all there. (Not those for which there is no room.)
        bool StillComes
        {
            get
            {
                if (All || target.IsBroken || target.HasBrokenVersion || !CanStandBy(target)) return false;
                return cutting.arrays == null ? cutting.work != null : cutting.arrays.Count > 0 && (pieces != null || waiting + cutting.arrays.Count <= RuptureManager.MostPiecesAhead);
            }
        }

        static bool HasTime()
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; making.Reset(); }
            return making.Elapsed.TotalMilliseconds < RuptureManager.PiecesAheadTime;
        }

        bool Begin()
        {
            int n = cutting.arrays.Count;
            if (waiting + n > RuptureManager.MostPiecesAhead) return false;
            room = n;
            waiting += n;
            cut = cutting.meshes;
            shelf = new GameObject(target.name + " (pieces ahead)") { hideFlags = HideFlags.HideInHierarchy };
            StandsBy = CanStandBy(target);
            bursts = StandsBy && !target.holdTogether;
            shelf.SetActive(false);
            // (Under it and off again: so it is in the same scene.)
            shelf.transform.SetParent(transform, false);
            shelf.transform.SetParent(null, false);
            if (StandsBy)
            {
                shelf.transform.localScale = transform.parent ? transform.parent.lossyScale : Vector3.one;
                // (A mesh need not lie around the middle of its object.)
                var box = Geometry.Scaled(target.Solid.Source.bounds, target.Solid.Scale);
                shelf.transform.SetPositionAndRotation(PlaceAside(box.center.magnitude + box.extents.magnitude), Quaternion.identity);
            }

            looks.Read();
            faces = looks.wornFaces; insides = looks.wornInsides;
            look = new Look(target, sources.shown);
            mould = new PieceMould(transform, sources.shown, transform.parent, n, !target.holdTogether, shelf.transform);
            pieces = new GameObject[n];
            drawn = new Renderer[n];
            layers = new int[n];
            return true;
        }

        void MakeNext()
        {
            int i = Count;
            pieces[i] = Cast(i, mould);
            layers[i] = pieces[i].layer;
            Count++;
            if (target.holdTogether) footing.LookAt(i);
            if (!StandsBy) return;
            if (target.holdTogether) pieces[i].AddComponent<RupturePiece>().owner = target;
            drawn[i] = pieces[i].GetComponent<MeshRenderer>();
            drawn[i].enabled = false;
            if (!bursts) pieces[i].SetActive(true);
        }

        // A body that sleeps costs next to nothing, and is let go quicker than one that is held still.
        static void PutToSleep(GameObject piece)
        {
            // (Off the shelf while it is still switched off: that is work for the physics as well, and wakes a body.)
            piece.transform.SetParent(null, true);
#if UNITY_EDITOR
            piece.hideFlags = HideFlags.HideInHierarchy;
#endif
            piece.SetActive(true);
            var body = piece.GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.None;
            body.Sleep();
            asleep.Add(piece.transform);
        }

        /// <summary>Those that stand by come in, all at once: what they hang under, now where the object stands. They still have to be drawn.</summary>
        internal Transform ComeIn()
        {
            var root = shelf.transform;
            mould.PutAway();
            shelf.hideFlags = HideFlags.None;
            shelf = null;
            shelves--;
            root.SetParent(transform.parent, false);
            root.localScale = Vector3.one;
            RuptureWorld.Adopt(root.gameObject);
            root.SetPositionAndRotation(transform.position, transform.rotation);
            // (Struck before all of them were made.)
            root.gameObject.SetActive(true);
            return root;
        }

        /// <summary>Those of an object that bursts come in, all at once, each to go its own way. They still have to be drawn, and given their speed.</summary>
        /// <param name="parent">What they hang under from here on, or null.</param>
        internal void BurstIn(Transform parent)
        {
            if (!bursts) return;
            cameIn = true;
            // (Struck before they were put to sleep: each is switched on where the object stands.)
            if (!isOn) return;
            transform.GetPositionAndRotation(out var at, out var turned);
            for (int i = 0; i < Count; i++)
            {
                var piece = Place(i, parent);
                asleep.Remove(piece.transform);
#if UNITY_EDITOR
                piece.hideFlags = HideFlags.None;
#endif
                // (The body is told as well, or it would be drawn on its way down from where it was. Quicker than having the physics look for all that moved.)
                var body = piece.GetComponent<Rigidbody>();
                body.position = at;
                body.rotation = turned;
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }
        }

        /// <summary>One of those that came in.</summary>
        internal GameObject At(int i) => pieces[i];

        /// <summary>One of those that came in is drawn from here on.</summary>
        internal void Draw(int i) => drawn[i].enabled = true;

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
            if (!fit || (bursts && SomeWent())) Drop();
        }

        // A game can find the bodies that wait, and destroy one.
        bool SomeWent()
        {
            for (int i = 0; i < Count; i++) if (!pieces[i]) return true;
            return false;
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
            if (bursts)
            {
                Draw(i);
                if (isOn) return pieces[i];
            }

            return Place(i, parent);
        }

        GameObject Place(int i, Transform parent)
        {
            var piece = pieces[i];
            var t = piece.transform;
            if (t.parent != parent) t.SetParent(parent, false);
            // (Its size was made for what the object hangs under, or for nothing above it.)
            if (bursts ? parent : parent != transform.parent) t.localScale = PieceMould.ScaleUnder(parent);
            t.SetPositionAndRotation(transform.position, transform.rotation);
            // (The layers for rubble may have been set since.)
            int layer = target.holdTogether ? 0 : RuptureManager.LayerFor(MassOf(i), false);
            if (layer > 0 && layer != layers[i]) piece.layer = layer;
            RuptureWorld.Adopt(piece);
            return piece;
        }

        void DropAsleep()
        {
            for (int i = 0; i < Count; i++)
            {
                if (!pieces[i]) continue;
                asleep.Remove(pieces[i].transform);
                Disposal.Destroy(pieces[i]);
            }

            asleep.RemoveWhere(piece => !piece);
        }

        /// <summary>Those that were not taken go, and their places are free for others.</summary>
        internal void Drop()
        {
            if (pieces == null) return;
            waiting -= room;
            if (bursts && !cameIn) DropAsleep();
            if (StandsBy && !ReferenceEquals(shelf, null)) shelves--;
            if (shelf) Disposal.Destroy(shelf);
            StandsBy = bursts = cameIn = isOn = lookedAhead = false;
            shelf = null; mould = null; cut = null; pieces = null; drawn = null; layers = null; faces = null; insides = null;
            Count = room = 0;
        }
    }
}
