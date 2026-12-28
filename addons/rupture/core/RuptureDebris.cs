// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using static Rupture.NativeRoom;

namespace Rupture
{
    /// <summary>
    /// Thousands of small pieces of rubble that cost almost nothing: they have no object and no physics body
    /// and never touch each other. They fly, fall, bounce and slide on the ground they were thrown over, and
    /// are drawn in one or two calls. For everything too small to matter to play but that makes a blow look heavy:
    /// <code>RuptureDebris.Burst(point, velocity, 30, material);</code>
    /// One is made by itself the first time debris is thrown. When the scene is full the oldest pieces out of
    /// sight go first, and a piece in view sinks into the ground rather than vanishing.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Debris")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "A component: its buffers are released in OnDisable, as Unity ends its life.")]
    [HelpURL(Manual.Components + "RuptureDebris.md")]
    [DisallowMultipleComponent]
    public partial class RuptureDebris : MonoBehaviour
    {
        /// <summary>Most pieces alive at once.</summary>
        [Tooltip("Most pieces alive at once.")]
        public int capacity = 8000;
        /// <summary>Pieces kept free for the next blow: past capacity less this, the oldest pieces start to go.</summary>
        [Tooltip("Pieces kept free for the next blow: past capacity less this, the oldest pieces start to go.")]
        public int reserve = 400;
        /// <summary>Seconds a piece in view takes to sink into the ground when it has to go.</summary>
        [Tooltip("Seconds a piece in view takes to sink into the ground when it has to go.")]
        public float sinkTime = 1.5f;
        /// <summary>How much of its falling speed a piece keeps when it bounces.</summary>
        [Tooltip("How much of its falling speed a piece keeps when it bounces.")]
        [Range(0f, 0.8f)] public float bounce = 0.25f;
        /// <summary>How quickly a piece sliding on the ground slows, per second.</summary>
        [Tooltip("How quickly a piece sliding on the ground slows, per second.")]
        public float friction = 6f;
        /// <summary>Pieces nearer the camera than this (m) cast shadows; the rest do not.</summary>
        [Tooltip("Pieces nearer the camera than this (m) cast shadows; the rest do not.")]
        public float shadowDistance = 38f;
        /// <summary>Draw all debris in one or two calls (near pieces with shadows, far ones without), from an atlas of the materials it is thrown in. Needs the Universal Render Pipeline; without it, or switched off, debris is drawn in runs per material and shape.</summary>
        [Tooltip("Draw all debris in one or two calls (near pieces with shadows, far ones without), from an atlas of the materials it is thrown in. Needs the Universal Render Pipeline; without it, or switched off, debris is drawn in runs per material and shape.")]
        public bool oneCall = true;
        /// <summary>Layers that count as ground for where pieces land.</summary>
        [Tooltip("Layers that count as ground for where pieces land.")]
        public LayerMask ground = ~0;

        /// <summary>The scene's debris (made on first use).</summary>
        public static RuptureDebris Instance
        {
            get
            {
                if (!instance && Application.isPlaying)
                {
                    instance = FindAnyObjectByType<RuptureDebris>();
                    if (!instance) instance = new GameObject("Rupture Debris").AddComponent<RuptureDebris>();
                }
                return instance;
            }
        }
        static RuptureDebris instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        /// <summary>Pieces alive right now.</summary>
        public static int Active => instance ? instance.alive - instance.holes : 0;
        /// <summary>Batched draw calls the debris made last frame.</summary>
        public static int DrawCalls => instance ? instance.drawCalls : 0;

        /// <summary>
        /// Throw a handful of pieces from a point: sizes and directions scattered round the velocity given.
        /// </summary>
        /// <param name="point">Where they come from, world space.</param>
        /// <param name="velocity">The velocity they scatter round, m/s.</param>
        /// <param name="count">How many pieces.</param>
        /// <param name="material">The material they are drawn with (its texture and colour).</param>
        /// <param name="shape">Their shape.</param>
        /// <param name="spread">How much the pieces' velocities differ, m/s.</param>
        /// <param name="size">Smallest and largest piece, m.</param>
        /// <param name="scatter">How far round the point they start, m.</param>
        /// <param name="ground">The height of the ground under the point, if the caller knows it (see <see cref="GroundAt"/>): many handfuls thrown from one place can share one look for it. Each piece still looks for itself just before it lands.</param>
        public static void Burst(
            Vector3 point, Vector3 velocity, int count, Material material, DebrisShape shape = DebrisShape.Chunk, float spread = 3f,
            Vector2? size = null, float scatter = 0.4f, float ground = float.NaN)
            => Burst(point, velocity, count, material, shape, spread, size ?? new Vector2(0.12f, 0.4f), scatter, ground, default);

        /// <summary>The same for pieces that stay only for a while.</summary>
        internal static void Burst(
            Vector3 point, Vector3 velocity, int count, Material material, DebrisShape shape, float spread, Vector2 size, float scatter, float ground, ChunkLife life)
        {
            var d = Instance;
            if (!d || !material) return;
            var roll = d.dice;
            // One look for the ground serves the whole handful (each looks again for itself just before it lands).
            float under = float.IsNaN(ground) ? d.GroundUnder(point) : ground;
            bool shared = !float.IsNaN(ground);
            for (int i = 0; i < count; i++)
            {
                float s = Mathf.Lerp(size.x, size.y, roll.Next() * roll.Next());
                Vector3 dims = shape switch
                {
                    DebrisShape.Brick => new Vector3(s, s * 0.31f, s * 0.48f),
                    DebrisShape.Shard => new Vector3(s, s * 0.08f, s * (0.3f + 0.5f * roll.Next())),
                    _ => new Vector3(s, s * (0.5f + 0.5f * roll.Next()), s * (0.6f + 0.4f * roll.Next())),
                };
                Vector3 offset = new Vector3(roll.Next() - 0.5f, roll.Next() - 0.5f, roll.Next() - 0.5f) * (2f * scatter);
                Vector3 v = velocity + new Vector3(roll.Next() - 0.5f, roll.Next() * 0.35f, roll.Next() - 0.5f) * (2f * spread);
                Vector3 spin = new Vector3(roll.Next() - 0.5f, roll.Next() - 0.5f, roll.Next() - 0.5f) * 14f;
                d.Add(new Thrown { position = point + offset, rotation = roll.Turn(), size = dims, velocity = v, spin = spin, material = material, shape = shape, ground = under, life = life, lookAgain = shared });
            }
        }

        /// <summary>Throw one piece of a given size (m, along its own axes).</summary>
        public static void Emit(
            Vector3 position, Quaternion rotation, Vector3 size, Vector3 velocity, Vector3 spin, Material material,
            DebrisShape shape = DebrisShape.Chunk, float ground = float.NaN)
        {
            var d = Instance;
            if (d && material) d.Add(new Thrown { position = position, rotation = rotation, size = size, velocity = velocity, spin = spin, material = material, shape = shape, ground = ground, lookAgain = !float.IsNaN(ground) });
        }

        /// <summary>The height debris thrown over a point will land at: the highest thing under it that stays put (not a rigid body, nothing that can break).</summary>
        public static float GroundAt(Vector3 point)
        {
            var d = Instance;
            return d ? d.GroundUnder(point) : point.y;
        }

        readonly Dice dice = new(0x9E3779B9);

        // ---- State: a ring of pieces, oldest first ----

        const byte Dead = 0, Flying = 1, Resting = 2, Sinking = 3, Shrinking = 4;

        NativeArray<Vector3> position, velocity, spin, size;
        NativeArray<Quaternion> rotation;
        NativeArray<float> groundY;
        NativeArray<float> left;        // s until its life is over; without an end: it stays
        NativeArray<float> gone, takes; // how far it is with leaving, 0 to 1, and how long that takes, s
        NativeArray<byte> end, fromRest;    // the state its life ends in; 1: its life begins once it lies still
        float[] born;               // when it was thrown, for a recording
        Vector2[] groundAt;         // where each piece's ground was last looked up
        NativeArray<byte> state;
        NativeArray<Matrix4x4> matrix;
        int[] kind;
        int head, tail, alive;      // pieces live in [tail, head) round the ring: so many places,
        int holes;                  // and so many of those are empty: what left before an older one
        int drawCalls;

        readonly List<(Material material, DebrisShape shape)> kinds = new();
        readonly Dictionary<(Material, DebrisShape), int> kindOf = new();
        readonly Plane[] planes = new Plane[6];
        DebrisShapes shapes;
        IDebrisDrawing drawing;

        /// <summary>Whether all debris is being drawn in one or two calls (see <see cref="oneCall"/>).</summary>
        public static bool InOneCall => instance && instance.drawing is DebrisOneCall;

        void OnEnable()
        {
            if (!instance) instance = this;
            int n = Mathf.Max(64, capacity);
            position = Room<Vector3>(n); velocity = Room<Vector3>(n);
            spin = Room<Vector3>(n); size = Room<Vector3>(n);
            rotation = Room<Quaternion>(n);
            groundY = Room<float>(n);
            left = Room<float>(n); gone = Room<float>(n); takes = Room<float>(n);
            state = Room<byte>(n); end = Room<byte>(n); fromRest = Room<byte>(n);
            matrix = Room<Matrix4x4>(n);
            kind = new int[n];
            groundAt = new Vector2[n];
            born = new float[n];
            head = tail = alive = holes = 0;
            // Run the step once on nothing now, so that whatever the first run costs (in the Editor the job is
            // compiled on first use) is paid as the level loads and not in the frame of the first blow.
            Moving(0f).Schedule(1, 1).Complete();
            shapes = new DebrisShapes();
            drawing = oneCall ? DebrisOneCall.TryMake(shapes, n) : null;
            drawing ??= new DebrisBatches(shapes);
        }

        void OnDisable()
        {
            if (instance == this) instance = null;
            // What draws it is made anew when it is enabled again: the kinds are learnt anew too.
            kinds.Clear(); kindOf.Clear();
            drawing?.Dispose(); shapes?.Dispose();
            drawing = null; shapes = null;
            if (!position.IsCreated) return;
            position.Dispose(); velocity.Dispose(); spin.Dispose(); size.Dispose(); rotation.Dispose();
            groundY.Dispose(); left.Dispose(); gone.Dispose(); takes.Dispose();
            state.Dispose(); end.Dispose(); fromRest.Dispose(); matrix.Dispose();
        }

        /// <summary>Remove every piece of visual debris at once.</summary>
        public static void Clear()
        {
            if (!instance) return;
            while (instance.alive > 0) instance.Drop();
        }

        // What it has been thrown in so far, for a test.
        internal IReadOnlyList<(Material material, DebrisShape shape)> Kinds => kinds;

        // Where every piece is and how fast it goes, for a test. (Not those that only warm up the draws, far below.)
        internal void Look(List<(Vector3 at, Vector3 speed)> into)
        {
            for (int k = 0, i = tail; k < state.Length; k++, i = (i + 1) % state.Length) if (state[i] != Dead && position[i].y > -1000f) into.Add((position[i], velocity[i]));
        }

        int warming;
        static readonly ChunkLife Speck = new(1f, false, PieceEnd.Remove, 0f);

        /// <summary>
        /// Have the graphics card prepare the draws of one kind of debris ahead of time (a material and a shape),
        /// so the first blow that throws it does not hitch. Call it as a level loads, once per kind.
        /// </summary>
        public static void Warm(Material material, DebrisShape shape = DebrisShape.Chunk)
        {
            var d = Instance;
            if (!d || !material) return;
            d.Add(new Thrown { position = Vector3.down * 10000f, rotation = Quaternion.identity, size = Vector3.one * 0.001f, material = material, shape = shape, ground = -10001f, life = Speck });
            d.warming = 4;
        }

        // One piece as it is thrown.
        struct Thrown
        {
            public Vector3 position, size, velocity, spin;
            public Quaternion rotation;
            public Material material;
            public DebrisShape shape;
            public float ground;                    // the height it lands at; not a number: it is looked up
            public ChunkLife life;
            public bool lookAgain;                  // that ground was looked up somewhere else: it looks for its own when it nears it
        }

        void Add(Thrown piece)
        {
            if (RuptureRecorder.AnyHolding) Note(piece);
            int n = state.Length;
            if (alive >= n) Drop();   // full: the oldest goes at once
            int i = head;
            head = (head + 1) % n;
            alive++;
            position[i] = piece.position; rotation[i] = piece.rotation; size[i] = piece.size; velocity[i] = piece.velocity; spin[i] = piece.spin; born[i] = Time.time;
            state[i] = Flying; gone[i] = 0f;
            Live(i, piece.life);
            // The ground under it, found once: it lands at that height wherever it flies to.
            groundY[i] = float.IsNaN(piece.ground) ? GroundUnder(piece.position) : piece.ground;
            groundAt[i] = piece.lookAgain ? new Vector2(float.NaN, float.NaN) : new Vector2(piece.position.x, piece.position.z);
            kind[i] = KindOf(piece.material, piece.shape);
        }

        // How long it stays. (Those of one blow do not all go in the same moment: each begins within the time that one takes to go.)
        void Live(int i, ChunkLife life)
        {
            bool stays = life.life <= 0f || life.end == PieceEnd.Freeze;
            takes[i] = Mathf.Max(0.1f, life.takes);
            left[i] = stays ? float.PositiveInfinity : life.life + takes[i] * Mathf.Repeat(i * 0.618f, 1f);
            fromRest[i] = (byte)(life.fromRest ? 1 : 0);
            end[i] = life.end switch { PieceEnd.Sink => Sinking, PieceEnd.Shrink => Shrinking, _ => Dead };
        }

        int KindOf(Material material, DebrisShape shape)
        {
            var key = (material, shape);
            if (kindOf.TryGetValue(key, out int k)) return k;
            k = kinds.Count;
            kinds.Add(key); kindOf[key] = k;
            if (drawing.Learn(material, shape)) return k;
            // More materials than one call has room for: from here on in batches, which take any number.
            drawing.Dispose();
            drawing = new DebrisBatches(shapes);
            foreach (var one in kinds) drawing.Learn(one.material, one.shape);
            return k;
        }

        void Drop()
        {
            if (alive <= 0) return;
            if (state[tail] == Dead) holes--;
            state[tail] = Dead;
            tail = (tail + 1) % state.Length;
            alive--;
        }

        void LateUpdate()
        {
            using var perf = RupturePerf.Measure("Baked.Debris");
            // (Once more when the last has gone, with nothing to draw: an engine that keeps what it was given shows it until then.)
            if (alive == 0 && drawCalls == 0) return;
            drawCalls = 0;
            var cam = Camera.main;
            if (cam) GeometryUtility.CalculateFrustumPlanes(cam, planes);
            MakeRoom(cam);
            LookForGround();
            Move(Mathf.Min(float.IsNaN(ReplayStep) ? Time.deltaTime : ReplayStep, 0.05f));
            DrawAll(cam);
        }

        // Room for the next blow: the oldest pieces go, out of sight at once, in sight by sinking.
        void MakeRoom(Camera cam)
        {
            int n = state.Length;
            while (alive > 0 && state[tail] == Dead) Drop();
            int over = alive - (n - reserve);
            for (int i = tail, k = 0; k < over; k++, i = (i + 1) % n)
            {
                if (state[i] is Sinking or Shrinking or Dead) continue;
                bool seen = cam && GeometryUtility.TestPlanesAABB(planes, new Bounds(position[i], Vector3.one));
                state[i] = seen ? Sinking : Dead;
                takes[i] = Mathf.Max(0.1f, sinkTime);
            }
        }

        // A piece that has flown on from where its ground was found gets the ground under it now (a few
        // hundred a frame at most): thrown off the edge of a roof or a terrace, it falls on, it does not land on air.
        void LookForGround()
        {
            int n = state.Length, looked = 0;
            for (int i = tail, c = 0; c < alive && looked < 500; c++, i = (i + 1) % n)
            {
                if (state[i] != Flying) continue;
                Vector3 p = position[i];
                // Only those about to land (the rest have time), and only if they have moved on from where they last looked.
                if (p.y - groundY[i] > 2.5f || (new Vector2(p.x, p.z) - groundAt[i]).sqrMagnitude < 0.16f) continue;
                groundY[i] = GroundUnder(p);
                groundAt[i] = new Vector2(p.x, p.z);
                looked++;
            }
        }

        void Move(float dt)
        {
            Blow(dt);
            Moving(dt).Schedule(state.Length, 256).Complete();
        }

        Step Moving(float dt) => new()
        {
            position = position, velocity = velocity, spin = spin, rotation = rotation, state = state, size = size, groundY = groundY, matrix = matrix,
            left = left, gone = gone, takes = takes, end = end, fromRest = fromRest,
            dt = dt, bounce = bounce, friction = friction, gravity = Physics.gravity.y,
        };

        void DrawAll(Camera cam)
        {
            Vector3 eye = cam ? cam.transform.position : Vector3.zero;
            float shadow2 = shadowDistance * shadowDistance;
            holes = 0;
            for (int i = tail, c = 0; c < alive; c++, i = (i + 1) % state.Length)
                if (state[i] == Dead) holes++;
                else drawing.Add(kind[i], matrix[i], cam && (position[i] - eye).sqrMagnitude < shadow2);
            // Kinds being warmed are drawn once with and once without shadow, as a speck in front of the camera:
            // the graphics card prepares those draws now, not in the frame of the first blow.
            if (warming > 0 && cam)
            {
                warming--;
                drawing.AddOneOfEach(Matrix4x4.TRS(eye + cam.transform.forward * 8f, Quaternion.identity, Vector3.one * 0.0005f));
            }

            drawCalls = drawing.Draw(eye);
        }
    }
}
