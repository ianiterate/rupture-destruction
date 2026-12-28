// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How an object is cut: in its own pattern or its material's, into how many pieces, and where they crowd.</summary>
    sealed class CutPattern
    {
        readonly BreakableObject target;
        readonly ObjectSolid solid;

        const int MostBricks = 1000;

        /// <summary>Initializes a new instance of the <see cref="CutPattern"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal CutPattern(BreakableObject target)
        {
            this.target = target;
            solid = target.Solid;
        }

        /// <summary>Its own pattern, or its material's.</summary>
        internal FractureStyle StyleInUse => target.ownStyle && target.style != null ? target.style : target.Material.style ?? new FractureStyle();

        /// <summary>About how many pieces it will be cut into, while it is not cut yet.</summary>
        internal int PiecesToCome
        {
            get
            {
                if (!StyleInUse.SizedByCell || !solid.Source) return Mathf.Max(1, target.pieces);
                var bounds = Geometry.Scaled(solid.Source.bounds, solid.Scale);
                return Fracture.HexagonCount(bounds, StyleInUse.ToSettings(bounds));
            }
        }

        /// <summary>The fracture settings for this object: its own pattern or its material's, crowding round centre.</summary>
        internal FractureSettings SettingsFor(Bounds bounds, Vector3 centre, float bias)
        {
            var settings = StyleInUse.ToSettings(bounds);
            if (settings.pattern == FracturePattern.Bricks) LayBricks(settings, bounds);
            settings.pieces = Mathf.Clamp(target.pieces, 2, 1000);
            settings.seed = target.seed;
            settings.of = target.name;
            settings.points = target.points.ConvertAll(p => Vector3.Scale(p, solid.Scale));
            // The pieces are cut at real size and only turned into place, so a plane's facing needs no scaling.
            settings.slices = target.slices.ConvertAll(p => new Plane(p.rotation * Vector3.up, Vector3.Scale(p.position, solid.Scale)));
            settings.separateIslands = target.separateIslands;
            settings.clusters = target.clusters;
            settings.dropInside = target.dropInside;
            settings.dropSmallerThan = target.dropSmallerThan;
            settings.islandSize = target.islandSize;
            settings.combineIslands = target.combineIslands;
            settings.focus = centre;
            settings.focusStrength = bias;
            settings.focusSize = target.focusSize;
            settings.unevenness = target.unevenness;
            if (target.useBreakRegion) settings.onlyInside = Geometry.Scaled(target.breakRegion, solid.Scale);
            settings.minVolume = Mathf.Max(1e-7f, Geometry.Volume(bounds) * 1e-5f);
            return settings;
        }

        // The brick pattern for this object: its courses level, along its longer side.
        void LayBricks(FractureSettings settings, Bounds bounds)
        {
            var layout = target.bricks && target.bricks.courses.Count > 0 && target.bricks.tileSize > 0f ? target.bricks : Fracture.PlainBond;
            settings.bricks = layout;
            // (Along z the joints run as the texture does, see SurfaceUV.)
            bool along = bounds.size.z > bounds.size.x;
            var frame = along
                ? new Matrix4x4(new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, 1f, 0f, 0f), new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 1f))
                : Matrix4x4.identity;
            // With no layout to line up with, the first course and the first brick start at the corner.
            if (layout != target.bricks) frame = Matrix4x4.Translate(new Vector3(along ? -bounds.min.z : -bounds.min.x, -bounds.min.y, 0f)) * frame;
            settings.patternFrame = frame;
            // More bricks than an object may have pieces: they come away several together.
            int joints = 0;
            foreach (var course in layout.courses) joints += Mathf.Max(1, course.joints.Count);
            float length = Mathf.Max(bounds.size.x, bounds.size.z) / layout.tileSize, height = bounds.size.y / layout.tileSize;
            float laid = length * height * joints;
            int step = Mathf.CeilToInt(Mathf.Sqrt(laid / MostBricks));
            if (step < 2) return;
            settings.brickFineRadius = 0f;
            settings.brickCoarseStep = new Vector2Int(step, step);
        }
    }
}
