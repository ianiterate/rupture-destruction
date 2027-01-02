// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The pieces of an object that holds together, in groups that touch: one that rests on the object's base stands, any other falls as one body.</summary>
    sealed class HeldPieces
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSolid solid;
        readonly ObjectSources sources;
        readonly ObjectCutting cutting;
        readonly PieceBones bones;
        readonly PieceThrow throwing;
        readonly PieceMaker maker;
        readonly BreakingAgain again;
        readonly ObjectFooting footing;
        readonly ObjectBacking backing;

        sealed class Group
        {
            public Transform root;
            public Rigidbody body;   // null: standing on the base
            public readonly List<int> pieces = new();
            public LeftPart left;    // once something looks at what the camera left behind
        }

        /// <summary>Its pieces, once it broke. Null: it is whole, or does not hold together.</summary>
        internal GameObject[] objects;
        /// <summary>Per piece: the group it is in, or -1 when it is loose.</summary>
        internal int[] groupOf;
        // Per piece: whether it rests on the object's base.
        bool[] anchored;
        // Of brick, which pieces rest on something. Null: a piece stands while it touches one that does.
        MasonrySupport masonry;
        /// <summary>Whether the pieces ride the skeleton's bones (see followBones).</summary>
        internal bool onBones;
        readonly List<Group> groups = new();
        // Clumps of brick that came loose a moment ago: which, when, and from what height.
        readonly List<(int group, float when, float height)> clumps = new();

        /// <summary>Initializes a new instance of the <see cref="HeldPieces"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal HeldPieces(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            solid = target.Solid;
            sources = target.Sources;
            cutting = target.Cutting;
            bones = target.Bones;
            throwing = target.Throwing;
            maker = target.Maker;
            again = target.Again;
            footing = target.Footing;
            backing = target.Backing;
        }

        /// <summary>Round the pieces that still hold together, standing or fallen, in the world.</summary>
        internal Bounds Box()
        {
            var bounds = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            for (int i = 0; i < objects.Length; i++)
            {
                if (!Holds(i) || !objects[i].TryGetComponent<Renderer>(out var r)) continue;
                if (any) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                any = true;
            }

            return bounds;
        }

        /// <summary>Whether its pieces had stood by and were moved here, and did not come into the scene here.</summary>
        internal bool CameIn { get; private set; }

        /// <summary>Its pieces in the object's place, all in one group.</summary>
        internal void Stand()
        {
            int n = cutting.arrays.Count;
            objects = new GameObject[n];
            groupOf = new int[n];
            anchored = new bool[n];
            bool moving = target.body && !target.body.isKinematic;
            CameIn = maker.SomeStandBy;
            Group whole = CameIn ? GroupOf(maker.ComeIn(), " (pieces)") : NewGroup(" (pieces)", transform);
            onBones = target.followBones && solid.skinned && !moving && solid.skinned.bones.Length > 0;
            var mould = maker.MouldForRest(transform, sources.shown, whole.root, n, false);
            for (int i = 0; i < n; i++)
            {
                objects[i] = maker.Show(i);
                if (!objects[i])
                {
                    objects[i] = maker.Make(i, mould, whole.root);
                    objects[i].AddComponent<RupturePiece>().owner = target;
                }

                whole.pieces.Add(i);
            }

            bool coat = backing.Any && !moving && !onBones;
            if (coat) anchored = backing.Stuck();
            else if (!moving) anchored = onBones ? bones.RootPieces(n) : footing.Anchors(n, cutting.VerticesOf, i => cutting.arrays[i].Centre);
            if (onBones) OntoBones();
            else if (!moving && !coat && target.OfRestingBricks) masonry = Masonry();
            RuptureRecorder.Made(whole.root.gameObject, true);
            foreach (var piece in objects) RuptureRecorder.Made(piece);
            RuptureManager.MayMerge(target);
            if (moving) LetFall(whole, target.Mass, target.body.linearVelocity, target.body.angularVelocity);
        }

        // How its bricks rest on each other, worked out while it stands: for which cut, and which of them on the base.
        MasonrySupport foreseen;
        object foreseenOf;
        bool[] foreseenBase;
        (Quaternion turn, float reach) foreseenFor;

        /// <summary>All its pieces are made and wait: what the first blow asks about them is worked out as well.</summary>
        internal void LookAhead()
        {
            if (objects != null || backing.Any || !target.OfRestingBricks) return;
            anchored = foreseenBase = footing.Anchors(cutting.arrays.Count, cutting.VerticesOf, i => cutting.arrays[i].Centre);
            foreseenOf = cutting.meshes;
            foreseenFor = (transform.rotation, target.bricksStickOut);
            foreseen = AsMasonry();
        }

        MasonrySupport Masonry()
        {
            bool still = foreseen != null && ReferenceEquals(foreseenOf, cutting.meshes) && foreseenFor.Equals((transform.rotation, target.bricksStickOut)) && System.Linq.Enumerable.SequenceEqual(foreseenBase, anchored);
            var found = still ? foreseen : AsMasonry();
            foreseen = null; foreseenOf = null; foreseenBase = null;
            return found;
        }

        // The pieces as they were built, seen upright: with that side of the object up which is nearest to it.
        MasonrySupport AsMasonry()
        {
            Vector3 up = Quaternion.Inverse(transform.rotation) * Vector3.up;
            var upright = Quaternion.FromToRotation(Geometry.NearestAxis(up), Vector3.up);
            var turn = Matrix4x4.Rotate(upright);
            int n = cutting.meshes.Count;
            var boxes = new Bounds[n];
            var brick = new bool[n];
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i] = Geometry.Across(cutting.meshes[i].bounds, turn);
                brick[i] = true;
            }

            return new MasonrySupport(boxes, cutting.neighbours, anchored, brick, target.bricksStickOut);
        }

        // Of a group that stands, which of its pieces do from here on. Null: all that hang together with its base.
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "S1168", Justification = "Null is an answer of its own: all of them. An empty list would say that none does.")]
        bool[] Resting(Group group, int g)
        {
            if (group.body || onBones) return null;
            if (backing.Any) return anchored = backing.Stuck();
            return masonry?.Standing(System.Array.ConvertAll(groupOf, of => of == g));
        }

        /// <summary>A clump of brick that got stuck about where it was built comes apart into its bricks.</summary>
        internal void FreeTheStuck()
        {
            for (int k = clumps.Count - 1; k >= 0; k--)
            {
                var (g, when, height) = clumps[k];
                // (By the clock of the physics, and between two of its steps: at one the last digit would say which, and that is another with every run.)
                if (Time.fixedTime - when < StuckAfter - (Time.fixedDeltaTime * 0.5f)) continue;
                var body = groups[g].body;
                bool isGone = !body || groups[g].pieces.Count == 0 || height - body.worldCenterOfMass.y > Fallen;
                if (!isGone && body.linearVelocity.magnitude > Still) continue;
                clumps.RemoveAt(k);
                if (isGone) continue;
                foreach (int i in groups[g].pieces.ToArray()) Loosen(i, body.worldCenterOfMass, Vector3.zero, 0f);
                Split(g);
            }
        }

        const float StuckAfter = 0.5f, Fallen = 0.6f, Still = 0.2f;    // s, m, m/s

        /// <summary>What it is fixed to lost pieces: those of its own that hung on them fall.</summary>
        internal void LetGo()
        {
            for (int g = groups.Count - 1; g >= 0; g--) if (!groups[g].body && groups[g].pieces.Count > 0) Split(g);
        }

        Vector3 PieceCentre(int i) => objects[i].transform.TransformPoint(cutting.arrays[i].Centre);

        // An empty group, where something stands.
        Group NewGroup(string called, Transform place)
        {
            Group group = new Group { root = new GameObject(target.name + called) { layer = target.gameObject.layer }.transform };
            maker.made.Add(group.root.gameObject);
            group.root.SetParent(transform.parent, false);
            RuptureWorld.Adopt(group.root.gameObject);
            group.root.SetPositionAndRotation(place.position, place.rotation);
            groups.Add(group);
            return group;
        }

        // The same from what its pieces hang under already.
        Group GroupOf(Transform root, string called)
        {
            Group group = new Group { root = root };
            root.name = target.name + called;
            root.gameObject.layer = target.gameObject.layer;
            maker.made.Add(root.gameObject);
            groups.Add(group);
            return group;
        }

        // A group moves as one body from here on.
        void LetFall(Group group, float mass, Vector3 velocity, Vector3 spin)
        {
            group.body = PieceMaker.AddBody(group.root.gameObject, mass);
            group.body.linearVelocity = velocity;
            group.body.angularVelocity = spin;
            group.root.gameObject.AddComponent<RupturePiece>().owner = target;
        }

        // How fast a piece goes with the group it is in, or with its bone.
        Vector3 Carried(int i, Group group)
        {
            Vector3 centre = PieceCentre(i), velocity = Vector3.zero;
            if (group.body) velocity = group.body.GetPointVelocity(centre);
            else if (onBones) bones.Motion(i, centre, out velocity, out _);
            return velocity;
        }

        /// <summary>A piece comes away from its group as a body of its own.</summary>
        internal void Loosen(int i, Vector3 point, Vector3 velocity, float radius)
        {
            var go = objects[i];
            Group from = groups[groupOf[i]];
            Vector3 centre = PieceCentre(i), carried = Carried(i, from);
            from.pieces.Remove(i);
            groupOf[i] = -1;
            Object.Destroy(go.GetComponent<RupturePiece>());
            go.transform.SetParent(transform.parent, true);
            RuptureWorld.Adopt(go);
            var rb = PieceMaker.AddBody(go, maker.MassOf(i));
            rb.linearVelocity = carried + throwing.pushed + PieceThrow.Thrown(velocity, centre, point, Mathf.Max(0.1f, radius * 1.5f)) + throwing.Opening(i, go.transform.rotation);
            maker.spawned.Add(rb);
            RuptureManager.Track(rb, target.pieceLife, target.pieceEnd, target.endTime, target.lifeFromRest);
            RuptureManager.MayMerge(go);
            again.Let(go, i);
        }

        /// <summary>
        /// A group that lost pieces comes apart into the parts that still touch: the one on the base stands, each other falls as
        /// one body (a falling group keeps its biggest part and its motion).
        /// </summary>
        internal void Split(int g)
        {
            Group group = groups[g];
            if (group.pieces.Count > 0)
            {
                var parts = PartsOf(group, g, Resting(group, g));
                var stays = PartThatStays(group, parts);
                foreach (var part in parts) if (part != stays) ComeAway(part, group);
                if (group.body)
                {
                    float left = 0f;
                    foreach (int i in group.pieces) left += maker.MassOf(i);
                    group.body.mass = Mathf.Max(0.01f, left);
                }
            }

            if (group.pieces.Count == 0 && group.root && group.root.childCount == 0) Object.Destroy(group.root.gameObject);
        }

        // Mortar has no pull: bricks that nothing holds up any more fall in clumps of a few, not as one stiff slab that gets stuck in its own
        // hole. How many are in the clump that begins at a brick: always the same for the same one.
        static int ClumpAt(int i) => SmallestClump + (int)((uint)(i * 2654435761L) % ClumpsDiffer);

        const int SmallestClump = 3;
        const uint ClumpsDiffer = 8;

        // The pieces of a group that touch each other, or reach each other through others. (stands: those that do not are parts of their own.)
        List<List<int>> PartsOf(Group group, int g, bool[] stands)
        {
            var parts = new List<List<int>>();
            var seen = new HashSet<int>();
            foreach (int start in group.pieces)
            {
                if (!seen.Add(start)) continue;
                var part = new List<int> { start };
                int most = masonry != null && stands != null && !stands[start] ? ClumpAt(start) : int.MaxValue;
                for (int k = 0; k < part.Count; k++)
                    foreach (int j in cutting.neighbours[part[k]])
                        if (part.Count < most && groupOf[j] == g && (stands == null || stands[j] == stands[start]) && seen.Add(j)) part.Add(j);
                parts.Add(part);
            }

            return parts;
        }

        // Of a group that stands the first part on the base (null: none is any more), of one that falls the biggest.
        List<int> PartThatStays(Group group, List<List<int>> parts)
        {
            if (!group.body) return parts.Find(OnBase);
            var biggest = parts[0];
            foreach (var part in parts) if (part.Count > biggest.Count) biggest = part;
            return biggest;
        }

        bool OnBase(List<int> part) => part.Exists(i => anchored[i]);

        // A part becomes a group of its own.
        void ComeAway(List<int> part, Group from)
        {
            int id = groups.Count;
            Group own = NewGroup(" (part)", from.root);
            float mass = 0f;
            Vector3 carried = Vector3.zero;
            foreach (int i in part)
            {
                carried += Carried(i, from);
                mass += maker.MassOf(i);
                from.pieces.Remove(i);
                own.pieces.Add(i);
                groupOf[i] = id;
                objects[i].transform.SetParent(own.root, true);
            }

            RuptureRecorder.Made(own.root.gameObject, true);
            // (Another part that rests on the base stands too: an arch's second leg.)
            if (!from.body && OnBase(part)) return;
            LetFall(own, mass, carried / part.Count, from.body ? from.body.angularVelocity : Vector3.zero);
            if (masonry != null && !from.body) clumps.Add((id, Time.fixedTime, own.body.worldCenterOfMass.y));
        }

        // Each held piece goes onto the bone that moves the mesh nearest its middle.
        void OntoBones()
        {
            var skinBones = solid.skinned.bones;
            if (skinBones.Length == 0) return;
            var of = bones.OfPieces();
            for (int i = 0; i < objects.Length; i++)
            {
                int bone = of[i];
                if (bone >= 0 && bone < skinBones.Length && skinBones[bone]) objects[i].transform.SetParent(skinBones[bone], true);
            }
        }

        /// <summary>Whether a piece still holds. Before the first blow they all do.</summary>
        internal bool Holds(int i) => objects == null || (groupOf[i] >= 0 && objects[i]);

        /// <summary>How many of its pieces stand where they were built.</summary>
        internal int StandingCount
        {
            get
            {
                int n = 0;
                foreach (var group in groups) if (!group.body) n += group.pieces.Count;
                return n;
            }
        }

        /// <summary>Whether a piece stands where it was built.</summary>
        internal bool Stands(int i) => objects == null ? !target.IsBroken : Holds(i) && !groups[groupOf[i]].body;

        /// <summary>From the space the pieces are cut in to the world.</summary>
        internal Matrix4x4 PlaceOf(int i) => objects == null ? solid.Frame() : objects[i].transform.localToWorldMatrix;

        /// <summary>How far the nearest piece that still holds is from a point, by its middle, and where that is. Infinite: none does.</summary>
        internal float Nearest(Vector3 point, out Vector3 at)
        {
            at = point;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < objects.Length; i++)
            {
                if (!Holds(i)) continue;
                Vector3 centre = PieceCentre(i);
                float d = (centre - point).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d;
                at = centre;
            }

            return Mathf.Sqrt(nearest);
        }

        /// <summary>The piece that still holds and lies nearest to a point. -1: none does.</summary>
        internal int NearestTo(Vector3 point)
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int i = 0; i < cutting.meshes.Count; i++)
            {
                if (!Holds(i)) continue;
                Vector3 at = PlaceOf(i).inverse.MultiplyPoint3x4(point);
                float far = Geometry.AwayFrom(cutting.meshes[i].bounds, at);
                if (far >= best) continue;
                best = far;
                nearest = i;
            }

            return nearest;
        }

        /// <summary>Adds each group that has fallen, for what looks at what the camera left behind.</summary>
        internal void AddFallingParts(List<LeftPart> parts)
        {
            foreach (Group group in groups)
            {
                if (!group.body || group.pieces.Count == 0) continue;
                group.left ??= new LeftPiece(group.body, () => TakeAway(group));
                parts.Add(group.left);
            }
        }

        void TakeAway(Group group)
        {
            foreach (int i in group.pieces) groupOf[i] = -1;
            group.pieces.Clear();
            RuptureRecorder.Remove(group.root.gameObject);
        }

        /// <summary>No piece is held any more.</summary>
        internal void Forget()
        {
            groups.Clear();
            clumps.Clear();
            objects = null; groupOf = null; anchored = null; masonry = null; onBones = false;
        }
    }
}
