// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// All of one hot mesh: the grid it hangs in, its skin, and what of it has melted. In play it belongs to a
    /// <see cref="MeltableObject"/>, before play to the preview of one: both show the same because it is the same.
    /// </summary>
    sealed class HotMesh : System.IDisposable
    {
        const float Grain = 1.7f;            // drops wide: a plate of the crust
        const float Before = 250f;           // degrees under melting: from there on it is shared out over drops

        /// <summary>The grid it hangs in.</summary>
        internal SoftLattice Lattice { get; }
        /// <summary>What is still solid, in the object's own space.</summary>
        internal Mesh Mesh => skin.Mesh;
        /// <summary>What it melts into, once it is nearly that hot.</summary>
        internal MeltDrops Drops { get; private set; }
        /// <summary>The skin of what has melted, in world space. Null as long as nothing has.</summary>
        internal Mesh Pool { get; private set; }

        readonly SoftSkin skin;
        readonly Vector3[] vertices;
        readonly int[] triangles;
        readonly float volume;
        readonly int count;
        readonly Vector3 scale;
        Mesh rest;
        bool poolShown;
        float melts;                         // degrees C

        HotMesh(MeltableObject of, Mesh mesh)
        {
            scale = of.transform.lossyScale;
            Vector3 size = Vector3.Scale(mesh.bounds.size, scale);
            volume = MeshSlicer.Volume(mesh) * Mathf.Abs(scale.x * scale.y * scale.z);
            count = of.drops;
            // (Fine enough to bend, and to be eaten.)
            float cell = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) / of.detail, drop = Mathf.Pow(Mathf.Max(1e-9f, volume) / count, 1f / 3f);
            var fine = FineMesh.Of(mesh, scale, of.Matter.Heat.Melts ? Mathf.Min(cell, drop * 1.8f) : cell);
            vertices = mesh.vertices; triangles = MeshTriangles.Of(mesh);
            for (int i = 0; i < vertices.Length; i++) vertices[i] = Vector3.Scale(vertices[i], scale);
            Lattice = SoftLattice.Round(vertices, triangles, of.detail, volume * of.Matter.density);
            skin = new SoftSkin(fine, scale, Lattice);
            MadeMeshes.Take(Mesh);
        }

        /// <summary>Makes it for the mesh of an object, or says why that cannot be.</summary>
        internal static bool TryMake(MeltableObject of, out HotMesh hot)
        {
            hot = null;
            var mesh = ShownMesh.Of(of.gameObject);
            if (!mesh || !mesh.isReadable || mesh.vertexCount == 0)
            {
                Debug.LogWarning(mesh ? $"{of.name}: its mesh {mesh.name} is not readable, so it cannot melt. Tick Read/Write in the mesh's import settings." : $"{of.name}: a Meltable Object needs a Mesh Filter with a mesh.", of);
                return false;
            }
            hot = new HotMesh(of, mesh);
            return true;
        }

        /// <summary>The hottest of it, degrees C.</summary>
        internal float Hottest => Mathf.Max(Lattice.Hottest, Drops?.Hottest ?? HeatLimits.Cold);

        /// <summary>The share of it that has melted.</summary>
        internal float Melted => Drops == null ? 0f : Mathf.Max(0f, 1f - Drops.SolidShare - Drops.LostShare);

        /// <summary>Whether any of it runs.</summary>
        internal bool Runs => Drops != null && Drops.Running > 0;

        /// <summary>Holds it in a heat for a moment.</summary>
        /// <param name="point">The middle of the heat, in its own space at real size.</param>
        /// <param name="radius">How far it reaches, m.</param>
        /// <param name="temperature">Degrees C.</param>
        /// <param name="seconds">For how long.</param>
        /// <param name="limits">What its material does in the heat.</param>
        internal void Warm(Vector3 point, float radius, float temperature, float seconds, HeatLimits limits)
        {
            Lattice.Warm(point, radius, temperature, seconds, limits);
            Drops?.Feel(point, radius, temperature, seconds, Lattice.Holds(point));
        }

        /// <summary>Takes what came of the step that was begun last.</summary>
        internal void Take()
        {
            Lattice.Finish();
            Drops?.Take();
            skin.Take(Lattice, Drops);
        }

        /// <summary>Begins the next step, beside the game.</summary>
        /// <param name="of">The object, with its settings.</param>
        /// <param name="physics">What it can fall and run on.</param>
        /// <param name="frame">Its own space at real size.</param>
        /// <param name="carried">What presses on it, kg.</param>
        /// <param name="time">The length of the step, s.</param>
        /// <param name="drawn">Whether a skin is to be made for what has melted, or this step will not be seen.</param>
        internal void Step(MeltableObject of, PhysicsScene physics, Matrix4x4 frame, float carried, float time, bool drawn = true)
        {
            var limits = of.Matter.Heat;
            melts = limits.melts;
            if (Drops == null && limits.Melts && Lattice.Hottest > limits.melts - Before) Drops = new MeltDrops(new DropGrid(vertices, triangles, volume, count), Lattice);
            Lattice.FindFloors(physics, frame, of.transform);
            Drops?.FindFloors(physics, of.transform, limits);
            Lattice.Step(limits, of.Weight(Lattice, carried), of.flow, of.coolTime, time);
            Drops?.Step(limits, frame, of.flow, of.coolTime, time, drawn);
        }

        /// <summary>Brings the meshes to where it was when it was last taken.</summary>
        internal void Follow()
        {
            skin.Follow();
            poolShown = Drops != null && Drops.HasSkin;
            if (!poolShown) return;
            if (!Pool)
            {
                Pool = new Mesh { name = Mesh.name + " (molten)", hideFlags = Mesh.hideFlags };
                Pool.MarkDynamic();
            }
            Drops.Draw(Pool);
        }

        /// <summary>Where what has melted lies, world space.</summary>
        /// <param name="bounds">Its bounds.</param>
        /// <returns>Whether any has.</returns>
        internal bool TryGetPoolBounds(out Bounds bounds)
        {
            bounds = poolShown ? Pool.bounds : default;
            return poolShown;
        }

        /// <summary>The light that all of it together gives, as one point.</summary>
        /// <param name="strength">1 as usual.</param>
        /// <param name="at">Where, world space: a little over the middle of what glows.</param>
        /// <param name="colour">Its colour.</param>
        /// <param name="bright">How bright.</param>
        /// <param name="reach">How far it reaches, m.</param>
        /// <returns>Whether it gives any.</returns>
        internal bool TryGetLight(float strength, out Vector3 at, out Color colour, out float bright, out float reach)
        {
            at = default; colour = default; bright = reach = 0f;
            if (Drops == null || strength <= 0f || Drops.GlowPower <= 0f) return false;
            // (It shines from its outside: a thing eight times as large gives four times as much.)
            float size = Mathf.Pow(Drops.GlowPower, 1f / 3f), hot = Mathf.Clamp01((Drops.GlowHeat - 600f) / 900f);
            bright = strength * 6f * size * size;
            if (bright < 0.01f) return false;
            // (Well over what it shines on: close by, a light burns a hole in the picture.)
            float wide = poolShown ? Mathf.Max(Drops.Box.size.x, Drops.Box.size.z) : 0f;
            at = Drops.GlowAt + Vector3.up * Mathf.Max(0.3f + size * 0.8f, Mathf.Min(wide * 0.5f, size * 4f));
            colour = Color.Lerp(new Color(1f, 0.25f, 0.06f), new Color(1f, 0.62f, 0.28f), hot);
            reach = Mathf.Clamp(10f * Mathf.Sqrt(bright), 2f, 40f);
            return true;
        }

        /// <summary>Draws for this frame what no renderer draws: what has melted, and the glow over all of it.</summary>
        /// <param name="matrix">Where the object stands.</param>
        /// <param name="like">The renderer of the object.</param>
        /// <param name="poolOnly">Only what has melted: the rest is in pieces.</param>
        /// <param name="glow">How brightly it glows.</param>
        /// <param name="camera">The only camera that sees it, or none for all.</param>
        internal void Draw(Matrix4x4 matrix, Renderer like, bool poolOnly, float glow, Camera camera = null)
        {
            var look = new HeatGlow.Look { strength = glow, layer = like.gameObject.layer, camera = camera };
            if (Melted > 0f) look.crust = CrustOf(0.6f);
            if (!poolOnly && (Hottest >= HeatGlow.From || Melted > 0f))
                for (int sub = 0; sub < Mesh.subMeshCount; sub++) HeatGlow.Draw(Mesh, sub, matrix, look);
            if (!poolShown) return;
            var material = like.sharedMaterial;
            if (material)
            {
                var how = new RenderParams(material)
                {
                    layer = look.layer, camera = camera, shadowCastingMode = like.shadowCastingMode, receiveShadows = like.receiveShadows,
                    renderingLayerMask = like.renderingLayerMask, lightProbeUsage = LightProbeUsage.Off
                };
                Graphics.RenderMesh(how, Pool, 0, Matrix4x4.identity);
            }
            look.crust = CrustOf(1f);
            HeatGlow.Draw(Pool, 0, Matrix4x4.identity, look);
        }

        HeatGlow.Crust CrustOf(float much) => new() { much = much, plates = Drops.Grid.Spacing * Grain, melts = melts };

        /// <summary>What is still solid as a mesh that can be broken. Null: the skin itself can, or nothing is left.</summary>
        internal Mesh Rest()
        {
            Lattice.Finish();
            Disposal.Destroy(rest);
            return rest = Melted > 0f ? SolidMesh.Of(Drops.Grid, Drops.Full, Lattice, scale) : null;
        }

        /// <summary>What is still solid is not its own any more.</summary>
        internal void LetGo() => Drops?.LetGo();

        /// <summary>Everything as it was at first.</summary>
        internal void SetBack()
        {
            Lattice.SetBack();
            Drops?.SetBack();
            skin.SetBack(Lattice);
            poolShown = false;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Drops?.Dispose();
            Lattice.Dispose();
            skin.Dispose();
            // (What it is the mesh of may still be there, and stays as it is bent.)
            MadeMeshes.Give(Mesh);
            Disposal.Destroy(Pool); Disposal.Destroy(rest);
        }
    }
}
