using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>One thing the scene check found (see <see cref="RuptureChecker"/>).</summary>
    public sealed class RuptureFinding
    {
        /// <summary>True: it will not work as it is. False: it works, but probably not as meant.</summary>
        public bool Error { get; }
        /// <summary>What is wrong, and what to do about it.</summary>
        public string Message { get; }
        /// <summary>The object it is about, or null for the scene as a whole.</summary>
        public Object About { get; }
        /// <summary>Puts it right with one click, or null when it needs a decision.</summary>
        public System.Action Fix { get; }

        /// <summary>Initializes a new instance of the <see cref="RuptureFinding"/> class.</summary>
        /// <param name="error">True if it will not work as it is.</param>
        /// <param name="message">What is wrong, and what to do about it.</param>
        /// <param name="about">The object it is about.</param>
        /// <param name="fix">Puts it right, or null.</param>
        public RuptureFinding(bool error, string message, Object about, System.Action fix = null)
        {
            Error = error; Message = message; About = about; Fix = fix;
        }
    }
}
