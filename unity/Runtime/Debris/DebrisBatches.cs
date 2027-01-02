using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>Draws debris in batches of up to 1,023 pieces of one material and shape. This works in every render pipeline.</summary>
    sealed class DebrisBatches : IDebrisDrawing
    {
        // The pieces of one kind that are on one side of the shadow distance.
        sealed class Batch
        {
            readonly Matrix4x4[] places = new Matrix4x4[InstancedSizes.Most];
            readonly RenderParams how;
            readonly Mesh mesh;
            int count;

            internal Batch(Material material, Mesh mesh, ShadowCastingMode shadows)
            {
                this.mesh = mesh;
                how = new RenderParams(material) { shadowCastingMode = shadows, receiveShadows = true };
            }

            // Returns how many calls it took: none until there is a whole batch.
            internal int Add(Matrix4x4 place)
            {
                places[count++] = place;
                return count == places.Length ? Draw() : 0;
            }

            // A speck, in every size that such calls come in.
            internal int Warm(Matrix4x4 place) => Add(place) + InstancedSizes.Warm(how, mesh, 0, place);

            internal int Draw()
            {
                if (count == 0) return 0;
                // (What was thrown in a material that is destroyed since is not seen any more.)
                int calls = 0;
                for (int at = 0, next; at < count && how.material; at += next, calls++)
                {
                    next = InstancedSizes.Next(count - at);
                    Graphics.RenderMeshInstanced(how, mesh, 0, places, next, at);
                }

                count = 0;
                return calls;
            }
        }

        readonly DebrisShapes shapes;
        readonly List<(Batch near, Batch far)> kinds = new();
        readonly Dictionary<Material, Material> instanced = new();
        int calls;

        /// <summary>Initializes a new instance of the <see cref="DebrisBatches"/> class.</summary>
        /// <param name="shapes">The meshes to draw.</param>
        internal DebrisBatches(DebrisShapes shapes) => this.shapes = shapes;

        /// <inheritdoc />
        public bool Learn(Material material, DebrisShape shape)
        {
            var with = Instanced(material);
            kinds.Add((new Batch(with, shapes.Of(shape), ShadowCastingMode.On), new Batch(with, shapes.Of(shape), ShadowCastingMode.Off)));
            return true;
        }

        /// <inheritdoc />
        public void Add(int kind, Matrix4x4 place, bool near) => calls += (near ? kinds[kind].near : kinds[kind].far).Add(place);

        /// <inheritdoc />
        public void AddOneOfEach(Matrix4x4 place)
        {
            foreach (var (near, far) in kinds) calls += near.Warm(place) + far.Warm(place);
        }

        /// <inheritdoc />
        public int Draw(Vector3 eye)
        {
            foreach (var (near, far) in kinds) calls += near.Draw() + far.Draw();
            int made = calls;
            calls = 0;
            return made;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var pair in instanced) if (pair.Value != pair.Key) Disposal.Destroy(pair.Value);
        }

        // The material itself, or a copy that can be drawn in batches: the material is not ours to change.
        Material Instanced(Material material)
        {
            if (instanced.TryGetValue(material, out var with)) return with;
            with = !material || material.enableInstancing ? material : new Material(material) { enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
            instanced[material] = with;
            return with;
        }
    }
}
