// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>One mark that something bears.</summary>
    sealed class Mark
    {
        const int MostUnder = 8;

        /// <summary>Where it is pressed onto its bearer, in the bearer's own space.</summary>
        internal MarkStamp stamp;

        /// <summary>What it looks like, never <see cref="MarkLook.Usual"/>.</summary>
        internal MarkLook look;

        /// <summary>Its place in the sheet of marks.</summary>
        internal UnityEngine.Rect picture;

        /// <summary>On how many others it lies.</summary>
        internal int under;

        /// <summary>What bears it.</summary>
        internal IMarked on;

        /// <summary>How many parts of what bears it have a share of it.</summary>
        internal int shares;

        /// <summary>When it was made, for a recording.</summary>
        internal float born;

        /// <summary>Whether it is in glass: then it is drawn over what is seen through, from both sides.</summary>
        internal bool InGlass => look == MarkLook.Starred;

        /// <summary>
        /// Its picture as the shader is told it: a whole number added to its x is on how many others it lies. For each it brightens
        /// what is under it less, or a dozen on one spot would glow.
        /// </summary>
        internal UnityEngine.Rect Laid => InGlass ? picture : new(picture.x + UnityEngine.Mathf.Min(under, MostUnder), picture.y, picture.width, picture.height);
    }

    /// <summary>What can bear marks: a building, or an object with a mesh.</summary>
    interface IMarked
    {
        /// <summary>One of its marks goes: there are too many in the scene, and this is the oldest.</summary>
        /// <param name="mark">The mark.</param>
        void Drop(Mark mark);
    }
}
