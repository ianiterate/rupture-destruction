// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>A mark that is asked for: where, how large and with which look.</summary>
    readonly struct MarkOrder
    {
        const float Askew = 5f;     // degrees, that a mark lies askew to the grain at most

        internal readonly Vector3 point, normal;
        internal readonly float calibre;
        internal readonly MarkLook look;

        /// <summary>Initializes a new instance of the <see cref="MarkOrder"/> struct.</summary>
        /// <param name="point">Where, in the world.</param>
        /// <param name="normal">The way the surface faces there.</param>
        /// <param name="calibre">How thick what made it is, m.</param>
        /// <param name="look">The look that is asked for.</param>
        internal MarkOrder(Vector3 point, Vector3 normal, float calibre, MarkLook look)
        {
            this.point = point;
            this.normal = normal;
            this.calibre = calibre;
            this.look = look;
        }

        /// <summary>What it looks like on a material: as asked, or as the material has it.</summary>
        /// <param name="material">The material, or null where it is not known.</param>
        /// <returns>Never <see cref="MarkLook.Usual"/>.</returns>
        internal MarkLook On(RuptureMaterial material)
        {
            if (look != MarkLook.Usual) return look;
            if (!material) return MarkLook.Chipped;
            return material.mark != MarkLook.Usual ? material.mark : MarkSheet.UsualFor(material.behaviour);
        }

        /// <summary>The mark, and where it is pressed on.</summary>
        /// <param name="worn">Its look on what bears it.</param>
        /// <param name="grain">The way the grain of that runs, in the world.</param>
        /// <param name="dice">For which of the pictures it gets, and how it is turned.</param>
        /// <param name="stamp">Where, in the world.</param>
        internal Mark Make(MarkLook worn, Vector3 grain, Dice dice, out MarkStamp stamp)
        {
            var picture = MarkSheet.PictureOf(worn, dice);
            // (Torn fibres run along the grain; anything else lies any way round.)
            float turn = worn == MarkLook.Splintered ? dice.Between(-Askew, Askew) : dice.Between(0f, 360f);
            Vector3 across = Quaternion.AngleAxis(turn, normal) * MarkStamp.Along(normal, grain);
            stamp = MarkStamp.At(point, normal, across, calibre * MarkSheet.WidthOf(worn) * dice.Between(0.85f, 1.2f));
            return new Mark { look = worn, picture = picture, born = Time.time };
        }
    }
}
