// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Diagnostics;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// How big a building is once cut: read from its bake, or, for one that is not baked as planned, found by
    /// cutting a sample of its parts for real and counting on to the rest.
    /// </summary>
    sealed class ImpactSize
    {
        const int MostSamples = 60;

        public int elements, shapes;
        public float pieces, mass;
        /// <summary>Corners of every piece as it stands in the building, and of the shapes that are stored (copies share one).</summary>
        public float corners, storedCorners;
        public float bakeSeconds;
        public bool estimated;

        /// <summary>The size of the building of a plan. Null if there is none.</summary>
        public static ImpactSize Of(ImpactPlan plan)
        {
            using var building = ImpactBuilding.Of(plan.building);
            if (building == null) return plan.baked ? OfBake(plan.baked) : null;
            if (building.Elements.Count == 0) return null;
            bool asSet = plan.pieceMass <= 0f && plan.maxPieces <= 0 && plan.pattern == null;
            return asSet && building.Baked is { } baked ? OfBake(baked) : Sampled(plan, building);
        }

        /// <summary>The size of a building that is baked, exactly.</summary>
        public static ImpactSize OfBake(BakedStructure baked)
        {
            var size = new ImpactSize { elements = baked.elements.Length, shapes = baked.shapes.Length, pieces = baked.pieceCount, mass = baked.totalMass };
            foreach (var shape in baked.shapes) size.storedCorners += Corners(shape) + (shape.smallerMesh ? shape.smallerMesh.vertexCount : 0f);
            foreach (var decoration in baked.decorations) size.storedCorners += Corners(decoration);
            foreach (var element in baked.elements)
                size.corners += Corners(baked.shapes[element.shape]) + (element.decoration > 0 ? Corners(baked.decorations[element.decoration - 1]) : 0f);
            size.bakeSeconds = SecondsToSave(size.storedCorners) * 4f;
            return size;
        }

        static float Corners(BakedShape shape) => shape.pieceMesh ? shape.pieceMesh.vertexCount : 0f;

        static float Corners(BakedDecoration decoration) => decoration.mesh ? decoration.mesh.vertexCount : 0f;

        // Cutting takes about three times as long as writing the asset does.
        static float SecondsToSave(float storedCorners) => storedCorners * 0.7e-6f;

        // Parts that are cut once: copies of one mesh at one size.
        sealed class Shape
        {
            public BakeElement element;
            public int uses;
            public float mass, planned;
        }

        static ImpactSize Sampled(ImpactPlan plan, ImpactBuilding building)
        {
            var elements = building.Elements;
            var options = new BakeOptions
            {
                pieceMass = Mathf.Max(1f, plan.pieceMass > 0f ? plan.pieceMass : building.PieceMass),
                maxPieces = Mathf.Max(1, plan.maxPieces > 0 ? plan.maxPieces : building.MaxPieces),
                glassPieces = Mathf.Max(0, building.GlassPieces),
            };
            var shapes = Distinct(plan.pattern, building, options);
            var size = new ImpactSize { estimated = true, elements = elements.Count, shapes = shapes.Count };
            foreach (var shape in shapes) size.mass += shape.mass * shape.uses;
            int samples = Mathf.Min(MostSamples, shapes.Count);
            for (int i = 0; i < samples; i++)
            {
                // Each sample stands for its neighbours in the order of material and weight.
                int start = i * shapes.Count / samples, end = (i + 1) * shapes.Count / samples;
                var clock = Stopwatch.StartNew();
                var sample = shapes[(start + end) / 2];
                var (cutPieces, cutCorners) = StructureBaker.Measure(sample.element, options);
                float seconds = (float)clock.Elapsed.TotalSeconds;
                for (int k = start; k < end; k++)
                {
                    float share = shapes[k].planned / sample.planned;
                    size.pieces += cutPieces * share * shapes[k].uses;
                    size.corners += cutCorners * share * shapes[k].uses;
                    size.storedCorners += cutCorners * share;
                    size.bakeSeconds += seconds * share;
                }
            }
            foreach (var element in elements)
                if (element.decorations != null)
                    foreach (var decoration in element.decorations) { size.corners += decoration.mesh.vertexCount; size.storedCorners += decoration.mesh.vertexCount; }
            // (Cutting them one by one, each for the first time, is slower than a bake is.)
            size.bakeSeconds = size.bakeSeconds * 0.65f + SecondsToSave(size.storedCorners);
            return size;
        }

        static List<Shape> Distinct(FracturePattern? wanted, ImpactBuilding building, BakeOptions options)
        {
            var own = building.Material;
            var byKey = new Dictionary<string, Shape>();
            var shapes = new List<Shape>();
            foreach (var element in building.Elements)
            {
                if (byKey.TryGetValue(element.shareKey, out var known)) { known.uses++; continue; }
                if (wanted is { } pattern && element.material == own) element.pattern = InPattern(own.style, pattern, element.mesh.bounds);
                float mass = MeshSlicer.Volume(element.mesh) * Mathf.Abs(element.toStructure.determinant) * element.material.density;
                var shape = new Shape { element = element, uses = 1, mass = mass, planned = element.whole ? 1f : ShapeCutter.PiecesFor(element, mass, options) };
                byKey[element.shareKey] = shape;
                shapes.Add(shape);
            }
            shapes.Sort((a, b) =>
            {
                int byMaterial = string.CompareOrdinal(a.element.material.name, b.element.material.name);
                return byMaterial != 0 ? byMaterial : a.mass.CompareTo(b.mass);
            });
            return shapes;
        }

        static FractureSettings InPattern(FractureStyle style, FracturePattern pattern, Bounds bounds)
        {
            var settings = style.ToSettings(bounds);
            settings.pattern = pattern;
            return settings;
        }
    }
}
