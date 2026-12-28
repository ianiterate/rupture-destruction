// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Text;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>What an object's pieces are cut from, as a short text by which a saved cut that is out of date is known.</summary>
    static class CutFingerprint
    {
        /// <summary>Its mesh, scale and every setting that shapes the cut. Steady while none of them changes.</summary>
        /// <param name="target">The object.</param>
        /// <param name="nameOf">What tells a mesh from any other.</param>
        internal static string Of(BreakableObject target, System.Func<Mesh, string> nameOf)
        {
            if (!target.Solid.CutSource(out var mesh, out var scale)) return "";
            var bounds = mesh.bounds;
            var settings = target.Pattern.SettingsFor(bounds, Vector3.Scale(target.focus, scale), target.focusStrength);
            // (A layout is an asset: it is told by that, not by the number it has this session.)
            var layout = target.bricks && settings.bricks == target.bricks ? target.bricks : null;
            settings.bricks = null;
            var text = new StringBuilder();
            text.Append(nameOf(mesh));
            text.Append('|').Append(mesh.vertexCount).Append('|').Append(Indices(mesh)).Append('|').Append(Text(bounds.center)).Append(Text(bounds.size));
            text.Append('|').Append(Text(scale));
            text.Append('|').Append(JsonUtility.ToJson(settings));
            foreach (var plane in settings.slices) text.Append('|').Append(Text(plane.normal)).Append(plane.distance.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            if (settings.pattern == FracturePattern.Hexagon)
                text.Append("|cells").Append(Text(new Vector3(settings.cellSize, settings.jitter, settings.joinBelow))).Append(Text(settings.offset));
            text.Append('|').Append(target.crackWidth.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            text.Append('|').Append(target.insideScale.ToString("R", System.Globalization.CultureInfo.InvariantCulture))
                .Append(target.useInsideRegion).Append(target.insideRegion).Append(target.smoothInside);
            // (Only when on, so cuts saved before the option existed stay up to date.)
            if (target.useBreakRegion) text.Append("|region").Append(Text(target.breakRegion.center)).Append(Text(target.breakRegion.size));
            if (layout) text.Append("|bricks").Append(JsonUtility.ToJson(layout));
            target.Sources.AppendSurface(text);
            text.Append('|').Append(target.closeHoles).Append(target.sheetThickness.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(target.shell);
            return Hash128.Compute(text.ToString()).ToString();
        }

        static string Text(Vector3 v) => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

        static long Indices(Mesh mesh)
        {
            long n = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) n += mesh.GetIndexCount(i);
            return n;
        }
    }
}
