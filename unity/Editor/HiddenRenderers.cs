using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Objects that are not drawn while a preview stands in their place. (By a flag that is never saved, so nothing in the scene changes.)</summary>
    sealed class HiddenRenderers
    {
        readonly List<Renderer> hidden = new();

        /// <summary>Whether something is hidden now.</summary>
        internal bool Any => hidden.Count > 0;

        /// <summary>Hides these.</summary>
        /// <param name="which">What to hide. (A null among them is passed over, and so is what something else hides.)</param>
        internal void Hide(IEnumerable<Renderer> which)
        {
            foreach (var one in which)
            {
                if (!one || one.forceRenderingOff) continue;
                one.forceRenderingOff = true;
                hidden.Add(one);
            }
        }

        /// <summary>Draws them again.</summary>
        internal void Show()
        {
            foreach (var one in hidden) if (one) one.forceRenderingOff = false;
            hidden.Clear();
        }
    }
}
