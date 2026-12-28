using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Showcase
{
    /// <summary>A body of one or more looks: boxes and turned parts, gathered into one mesh with a part for each look.</summary>
    sealed class Shape
    {
        readonly List<(Material look, int body, MeshMaker made)> parts = new();
        Mesh whole;

        /// <summary>What its parts look like, in their order.</summary>
        internal Material[] Looks() => parts.Select(one => one.look).ToArray();

        /// <summary>The part of a look, for corners of one's own.</summary>
        /// <param name="look">The look.</param>
        /// <param name="body">Which body of that look. Bodies that touch are kept apart, or a crack through both finds no inside and no outside.</param>
        internal MeshMaker Of(Material look, int body = 0)
        {
            foreach (var one in parts) if (one.look == look && one.body == body) return one.made;
            var made = new MeshMaker();
            parts.Add((look, body, made));
            return made;
        }

        /// <summary>Adds a box.</summary>
        /// <param name="look">What it looks like.</param>
        /// <param name="at">Its middle.</param>
        /// <param name="size">m.</param>
        internal Shape Box(Material look, Vector3 at, Vector3 size) => Box(look, new Pose(at, Quaternion.identity), size);

        /// <summary>Adds a box that is turned.</summary>
        internal Shape Box(Material look, Pose at, Vector3 size)
        {
            Of(look).Box(at, size);
            return this;
        }

        /// <summary>Adds a solid turned round an axis.</summary>
        /// <param name="look">What it looks like.</param>
        /// <param name="profile">Its outline (see <see cref="Turned"/>).</param>
        /// <param name="around">How many sides it has.</param>
        /// <param name="at">Where its foot is, and which way its axis goes; none: here, upright.</param>
        internal Shape Turn(Material look, Vector3[] profile, int around = 48, Pose? at = null)
        {
            new Turned(profile, around).Into(Of(look), at ?? Pose.identity);
            return this;
        }

        /// <summary>Its mesh, made once it is asked for: all that look like this share it.</summary>
        /// <param name="name">What it is called.</param>
        internal Mesh Make(string name)
        {
            if (!whole) whole = MeshMaker.Join(name, parts.Select(one => one.made).ToArray());
            return whole;
        }

        /// <summary>Gives an object this look.</summary>
        /// <param name="one">The object.</param>
        /// <param name="shadows">Whether it casts shadows.</param>
        internal MeshRenderer On(GameObject one, bool shadows = true)
        {
            one.AddComponent<MeshFilter>().sharedMesh = Make(one.name);
            var drawn = one.AddComponent<MeshRenderer>();
            drawn.sharedMaterials = Looks();
            drawn.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return drawn;
        }

        /// <summary>Puts it under something, to be seen only.</summary>
        /// <param name="under">That.</param>
        /// <param name="name">What it is called.</param>
        /// <param name="at">Where, as seen from it.</param>
        /// <param name="shadows">Whether it casts shadows.</param>
        internal MeshRenderer Under(Transform under, string name, Vector3 at = default, bool shadows = true) => On(Made.Place(under, name, at).gameObject, shadows);
    }
}
