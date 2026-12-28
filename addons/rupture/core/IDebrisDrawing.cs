// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A way to draw debris. Each kind of it (a material and a shape) is learnt once, then in every frame all pieces are
    /// given and drawn together.
    /// </summary>
    interface IDebrisDrawing : IDisposable
    {
        /// <summary>Learns a kind of debris. The first is number 0, the next number 1, and so on.</summary>
        /// <param name="material">What it is drawn with.</param>
        /// <param name="shape">Its shape.</param>
        /// <returns>False if this way of drawing has no room for another.</returns>
        bool Learn(Material material, DebrisShape shape);

        /// <summary>One piece for this frame.</summary>
        /// <param name="kind">The number of its kind.</param>
        /// <param name="place">Where it is, how it is turned and how large it is.</param>
        /// <param name="near">Whether it is near enough to cast a shadow.</param>
        void Add(int kind, Matrix4x4 place, bool near);

        /// <summary>A speck of every kind there is for this frame, so that the graphics card prepares those draws now.</summary>
        /// <param name="place">Where the speck is.</param>
        void AddOneOfEach(Matrix4x4 place);

        /// <summary>Draws the pieces given for this frame and forgets them.</summary>
        /// <param name="eye">Where the camera is.</param>
        /// <returns>How many draw calls that took.</returns>
        int Draw(Vector3 eye);
    }
}
