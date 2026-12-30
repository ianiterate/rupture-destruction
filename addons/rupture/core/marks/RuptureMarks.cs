// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Bullet marks. A <see cref="RuptureProjectile"/> as small as a bullet leaves one by itself on what it strikes and does not
    /// break; a gun of a game's own that works with rays leaves one with a single call:
    /// <c>if (Physics.Raycast(ray, out var hit)) RuptureMarks.Leave(hit);</c>.
    /// What a mark looks like follows from the material that was struck. It lies on the surface itself, round corners and never
    /// over an edge, and it stays on its piece when that breaks off and falls. One Rupture Marks is made by itself when the
    /// first mark is left; add it to a scene yourself to change its settings.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Marks")]
    [HelpURL(Manual.Components + "RuptureMarks.md")]
    [DisallowMultipleComponent]
    public partial class RuptureMarks : RuptureComponent
    {
        /// <summary>Most marks in the scene. When there is one more, the oldest goes.</summary>
        [Min(0), Tooltip("Most marks in the scene. When there is one more, the oldest goes.")]
        public int most = 500;
        /// <summary>How large marks are: 1 as in life, 2 twice as wide.</summary>
        [Range(0.25f, 5f), Tooltip("How large marks are: 1 as in life, 2 twice as wide.")]
        public float size = 1f;
        /// <summary>A projectile wider than this leaves no mark, m (its radius): a ball or a vehicle is no bullet.</summary>
        [Min(0f), Tooltip("A projectile wider than this leaves no mark, m (its radius): a ball or a vehicle is no bullet.")]
        public float widest = BulletFlight.Widest;
        /// <summary>A projectile that strikes slower than this leaves no mark, m/s.</summary>
        [Min(0f), Tooltip("A projectile that strikes slower than this leaves no mark, m/s.")]
        public float slowest = 20f;
        /// <summary>Marks of your own: a material with the shader Rupture/Marks and a sheet laid out as Rupture's. Empty: Rupture's own.</summary>
        [Tooltip("Marks of your own: a material with the shader Rupture/Marks and a sheet laid out as Rupture's. Empty: Rupture's own.")]
        public Material sheet;

        /// <inheritdoc />
        public override string Hint => "Bullet marks: how many, how large, and which projectiles leave them. Without one in the scene Rupture makes it when the first mark is left.";

        /// <inheritdoc />
        public override string Status => $"{Count} marks on {objects.Count} objects and the buildings";

        static RuptureMarks instance;

        readonly LinkedList<Mark> all = new();      // the oldest first
        readonly Dice dice = new(0x51ED270B);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        /// <summary>The scene's marks (made on first use).</summary>
        public static RuptureMarks Instance
        {
            get
            {
                if (!instance && Application.isPlaying)
                {
                    instance = FindAnyObjectByType<RuptureMarks>();
                    if (!instance) instance = new GameObject("Rupture Marks").AddComponent<RuptureMarks>();
                }
                return instance;
            }
        }

        /// <summary>How many marks there are in the scene.</summary>
        public static int Count => instance ? instance.all.Count : 0;

        // Whether something is small enough to leave marks, m (its radius).
        internal static bool IsBullet(float radius) => radius <= (instance ? instance.widest : BulletFlight.Widest);

        // A projectile struck something.
        internal static void Struck(Collider on, Vector3 point, Vector3 normal, float radius, float speed)
        {
            if (Instance && speed >= instance.slowest && radius <= instance.widest && Takes(on)) Leave(on, point, normal, radius * 2f);
        }

        // Whether it is known what something is made of.
        static bool Takes(Collider on) => BakedBuilding.Of(on) || MatterOf(on, out _) || IsMetal(on);

        // What something is made of where it was hit, as far as it is known.
        internal static RuptureMaterial MatterAt(Collider on, Vector3 point)
        {
            var building = on ? BakedBuilding.Of(on) : null;
            return building ? building.IsReady ? building.marks.MatterAt(on, point) : null : on ? MatterOf(on, out _) : null;
        }

        // The sheet the scene brings, if it does.
        internal static Material Sheet => instance ? instance.sheet : null;

        /// <summary>Leaves a bullet mark where a ray hit.</summary>
        /// <param name="hit">What the ray hit.</param>
        /// <param name="calibre">How thick the bullet is, m. The mark is several times as wide, as its material has it.</param>
        /// <param name="look">What it looks like. Usual: as the material that was hit has it.</param>
        /// <returns>False if nothing was left: there is nothing there to bear a mark, or its material takes none.</returns>
        public static bool Leave(RaycastHit hit, float calibre = BulletFlight.Usual, MarkLook look = MarkLook.Usual) => Leave(hit.collider, hit.point, hit.normal, calibre, look);

        /// <summary>Leaves a bullet mark at a point of something solid.</summary>
        /// <param name="on">What was struck.</param>
        /// <param name="point">Where, in the world.</param>
        /// <param name="normal">The way its surface faces there.</param>
        /// <param name="calibre">How thick the bullet is, m.</param>
        /// <param name="look">What it looks like. Usual: as the material that was struck has it.</param>
        /// <returns>False if nothing was left.</returns>
        public static bool Leave(Collider on, Vector3 point, Vector3 normal, float calibre = BulletFlight.Usual, MarkLook look = MarkLook.Usual)
        {
            var marks = on && calibre > 0f ? Instance : null;
            return marks && marks.most > 0 && marks.isActiveAndEnabled && marks.Put(on, new MarkOrder(point, normal.normalized, calibre * marks.size, look));
        }

        /// <summary>Takes all marks away. (Putting a building or an object back whole takes away its own.)</summary>
        public static void Clear()
        {
            if (!instance) return;
            foreach (var mark in instance.all) mark.on.Drop(mark);
            instance.all.Clear();
        }

        bool Put(Collider on, in MarkOrder order)
        {
            using var perf = RupturePerf.Measure("Marks.Leave");
            var building = BakedBuilding.Of(on);
            if (!building) return PutOnObject(on, order);
            var mark = building.IsReady ? building.marks.Take(on, order, dice) : null;
            if (mark == null) return false;
            all.AddLast(mark);
            KeepToMost();
            return true;
        }

        void KeepToMost()
        {
            while (all.Count > Mathf.Max(0, most))
            {
                var oldest = all.First.Value;
                all.RemoveFirst();
                oldest.on.Drop(oldest);
            }
        }

        // What bore this mark is gone.
        internal static void Lost(Mark mark)
        {
            if (instance) instance.all.Remove(mark);
        }

        void Awake()
        {
            if (instance) return;
            instance = this;
            // (Another scene before it may have had other marks.)
            MarkDrawing.Renew();
        }

        void LateUpdate()
        {
            // (Those in merged rubble too: they are drawn with it.)
            MarkDrawing.FollowLight();
            DrawObjects();
        }

        void OnDestroy()
        {
            foreach (var one in objects.Values) one.Dispose();
            objects.Clear();
            foreach (var mark in all) mark.on.Drop(mark);
            all.Clear();
            MarkedMesh.Forget();
            if (instance == this) instance = null;
        }

        void OnValidate()
        {
            if (instance == this) MarkDrawing.Renew();
        }
    }
}
