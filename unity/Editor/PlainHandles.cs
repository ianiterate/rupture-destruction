using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    /// <summary>While in use, handles are drawn in their own plain colours (red looks red on every side) and behind what is in front of them. All is as it was after it.</summary>
    readonly struct PlainHandles : IDisposable
    {
        readonly Matrix4x4 matrix;
        readonly Color colour;
        readonly CompareFunction test;
        readonly bool lit;

        PlainHandles(Matrix4x4 matrix, Color colour, CompareFunction test, bool lit)
        {
            this.matrix = matrix;
            this.colour = colour;
            this.test = test;
            this.lit = lit;
        }

        /// <summary>Begins it.</summary>
        /// <returns>What ends it: for a using.</returns>
        internal static PlainHandles Begin()
        {
            var was = new PlainHandles(Handles.matrix, Handles.color, Handles.zTest, Handles.lighting);
            Handles.lighting = false;
            Handles.zTest = CompareFunction.LessEqual;
            return was;
        }

        /// <summary>Puts everything back.</summary>
        public void Dispose()
        {
            Handles.matrix = matrix;
            Handles.color = colour;
            Handles.zTest = test;
            Handles.lighting = lit;
        }
    }
}
