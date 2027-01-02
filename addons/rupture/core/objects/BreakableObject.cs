// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// One object that breaks into pieces while the game runs, with nothing baked: a crate, a pane, a statue,
    /// a column, a rock. Put it on any object with a closed mesh. It breaks when something strikes it with
    /// more energy than its <see cref="RuptureMaterial"/> can take (a collision, a <see cref="RuptureProjectile"/>),
    /// or when <see cref="Break"/> is called; the pieces are rigid bodies that fly on with real physics.
    /// <para>With <see cref="holdTogether"/> on, a blow breaks off only the pieces around the point struck, as
    /// many as its energy can free; the rest holds together, stands while it still rests on its base, and falls
    /// as one when it no longer does. Every later blow breaks off more.</para>
    /// <para>By default the object is cut ahead, in the background, as soon as it is enabled, so it breaks with
    /// no pause. Turn <see cref="cutAhead"/> off to cut at the moment of the blow instead, finer around the
    /// point struck (a short pause for a big object). For whole buildings that stand on their supports, use
    /// <see cref="BreakableBuilding"/>.</para>
    /// <para>On a <see cref="SkinnedMeshRenderer"/> (a character, a creature) it is cut ahead in its rest pose and
    /// each piece is put where its bone is at the moment of the blow (see <see cref="skinnedCut"/>). The mesh
    /// must be closed, as with any other.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Rupture/Breakable Object")]
    [HelpURL(Manual.Components + "BreakableObject.md")]
    public partial class BreakableObject : MonoBehaviour, IRuptureTarget, IRuptureBlastTarget
    {
        static readonly List<BreakableObject> all = new();
        static RuptureMaterial defaultMaterial;

        internal Rigidbody body;
        internal MeltableObject meltable;   // beside it: then that is what gets hot, and bends
        internal Pose start;                // where it stands when the scene starts, in its parent's space: it is put back there
        // s: no collision breaks it before then. (A piece is made in the middle of a blow: what broke its parent is still passing through.)
        internal float quietUntil;

        /// <summary>Raised once, when it breaks: the point struck.</summary>
        public event System.Action<BreakableObject, Vector3> Broken;

        internal void TellBroken(Vector3 point) => Broken?.Invoke(this, point);

        /// <summary>Whether it has broken.</summary>
        public bool IsBroken { get; internal set; }

        /// <summary>
        /// Whether its pieces are cut and their colliders made, so a blow breaks it with no pause. False in its
        /// first moments while it is cut ahead in the background, and until it is struck when
        /// <see cref="cutAhead"/> is off. A level can wait for it before play starts.
        /// </summary>
        public bool IsReady => Cutting.Ready;

        /// <summary>
        /// Whether its pieces are made as well, and wait for the first blow (see <see cref="RuptureManager.piecesAhead"/>). That comes a moment after
        /// <see cref="IsReady"/>, and never for an object whose pieces do not fit under that limit.
        /// </summary>
        public bool PiecesWait => Ahead.All;

        /// <summary>
        /// Has it cut before all others that still wait for it, for what the player comes to next. Objects are cut a few at a time, in the
        /// order they were switched on; one that is struck goes first by itself. Nothing happens if it is cut already.
        /// </summary>
        public void CutNext() => Cutting.Hurry();

        /// <summary>Whether it breaks into pieces saved ahead (see <see cref="baked"/>) rather than ones cut in play.</summary>
        public bool UsesBaked => Cutting.isBaked;

        /// <summary>Whether it is a skinned mesh cut ahead in its rest pose (see <see cref="skinnedCut"/>): it then breaks with no pause.</summary>
        public bool CutInRestPose => Solid.restCut;

        /// <summary>The pieces it broke into (empty until it breaks).</summary>
        public IReadOnlyList<Rigidbody> Pieces => Maker.spawned;

        /// <summary>Its weight, kg, from its mesh's volume, its scale and its material's density.</summary>
        public float Mass => Volume * Material.density;

        /// <summary>Its volume, m3.</summary>
        public float Volume => Solid.volume;

        /// <summary>The energy a blow must bring to break it, J.</summary>
        public float BreakEnergy => Material.shatterEnergy * Volume * Mathf.Max(0f, Heat.Toughness);

        // Every enabled Breakable Object, for what works on all of them (a cutter).
        internal static IReadOnlyList<BreakableObject> Everything => all;

        internal RuptureMaterial Material
        {
            get
            {
                if (material) return material;
                // Checked as a Unity object: unloading unused assets destroys it, and ??= would keep the dead one.
                if (!defaultMaterial) defaultMaterial = RuptureMaterial.CreateConcrete();
                return defaultMaterial;
            }
        }

        internal bool HasBrokenVersion
        {
            get
            {
                foreach (var v in brokenVersions) if (v) return true;
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            all.Clear();
            ObjectSolid.Solids.Clear();
            Disposal.Drop(ref defaultMaterial);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            meltable = GetComponent<MeltableObject>();
            Solid.FindMesh();
            Sources.FindRenderer();
            Bones.SetUp();
            var mesh = Solid.Source;
            if (!mesh) { Debug.LogWarning($"{name}: a Breakable Object needs a Mesh Filter or a Skinned Mesh Renderer with a mesh.", this); return; }
            if (!mesh.isReadable) Debug.LogWarning($"{name}: its mesh {mesh.name} is not readable, so it cannot be cut. Tick Read/Write in the mesh's import settings.", this);
            Solid.volume = Solid.presetVolume > 0f ? Solid.presetVolume : Sources.VolumeOf(mesh);
            transform.GetLocalPositionAndRotation(out start.position, out start.rotation);
        }

        void OnDisable() { Slicing.CallOff(); Ahead.Drop(); RuptureBlast.Unregister(this); RuptureHeat.Unregister(this); RuptureField.Unregister(this); all.Remove(this); }

#if UNITY_EDITOR
        // Added in the editor: broken faces get the package's rough inside (glass keeps its own surface, see PieceLooks).
        void Reset()
        {
            // (The one made for the render pipeline in use.)
            string folder = RupturePipeline.MaterialFolder;
            inside = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"{RupturePipeline.PackageMaterials}/{(folder.Length > 0 ? folder + "/" : "")}{PieceLooks.BrokenInside}.mat");
            // (Not the default of the field: objects already in a scene go on looking as they did.)
            keepSurface = true;
            looseBricksFall = true;
        }
#endif

        void OnEnable()
        {
            RuptureBlast.Register(this);
            RuptureHeat.Register(this);
            RuptureField.Register(this);
            all.Add(this);
            if (IsBroken || Cutting.work != null || Cutting.arrays != null || HasBrokenVersion) return;
            Cutting.Prepare();
        }

        void Update()
        {
            Cutting.Take();
            Waiting.BreakIfReady();
            Breaking.FollowBacking();
            Held.FreeTheStuck();
            Ahead.MakeSome();
        }

        // (After the animation has moved the bones.)
        void LateUpdate()
        {
            if (Solid.restCut && (!IsBroken || Held.onBones)) Bones.Read();
            Cracks.Draw();
            Dents.Follow();
        }

        void OnDestroy()
        {
            Cracks.Dispose();
            Dents.Dispose();
            Cutting.Forget();
        }

        /// <summary>
        /// Break it now. <paramref name="point"/> is where it was struck (world space), <paramref name="velocity"/>
        /// the velocity of what struck it, which the pieces near the point are thrown with (zero when a real body
        /// strikes them by contact), and <paramref name="energy"/> the blow's energy, J, for events. Called on an
        /// object that is not cut yet (Cut Ahead off, a skinned mesh cut In Pose, or in its first moments) it cuts at once and
        /// returns when that is done; collisions and Rupture Projectiles never wait, they break it when the cut ends.
        /// </summary>
        public void Break(Vector3 point, Vector3 velocity, float energy = 0f)
        {
            if (IsBroken || !Solid.Source) return;
            RuptureManager.BeginBreak();
            try
            {
                BlowDamage.Forget();
                Breaking.Break(point, velocity, energy);
            }
            finally { RuptureManager.EndBreak(); }
        }
    }
}
