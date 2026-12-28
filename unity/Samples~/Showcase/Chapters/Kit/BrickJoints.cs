using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Where the joints of a wall of bricks are: read from the picture it wears, or in rows by number.</summary>
    sealed class BrickJoints
    {
        const float Dark = 0.45f;

        /// <summary>Whether the joints are read from the picture.</summary>
        [Tooltip("The joints are read from the height picture of the bricks: the wall comes apart along the mortar one sees. Off: rows by the numbers below.")]
        public bool fromPicture = true;

        /// <summary>How large one repeat of the picture is, m.</summary>
        [Min(0.1f), Tooltip("How wide and high one repeat of the pattern is on the wall, m.")]
        public float tileSize = 1.15f;

        /// <summary>How many rows of bricks one repeat has.</summary>
        [Range(1, 30), Tooltip("Without the picture: how many rows of bricks one repeat has.")]
        public int rows = 14;

        /// <summary>How many bricks a row has.</summary>
        [Range(1, 12), Tooltip("Without the picture: how many bricks there are in a row of one repeat.")]
        public int bricksInARow = 5;

        /// <summary>How far each row is moved against the one below it.</summary>
        [Range(0f, 1f), Tooltip("Without the picture: how far each row is moved against the one below it, as a share of a brick.")]
        public float rowOffset = 0.5f;

        /// <summary>How much their lengths differ.</summary>
        [Range(0f, 1f), Tooltip("Without the picture: how much the lengths of the bricks differ.")]
        public float variation;

        /// <summary>Whether a setting does something as the others are.</summary>
        /// <param name="name">Its name.</param>
        internal bool Does(string name) => name is nameof(fromPicture) or nameof(tileSize) || !fromPicture;

        /// <summary>Makes them, as a breakable object takes them.</summary>
        internal BrickLayout Make()
        {
            var made = fromPicture ? BrickLayout.FromHeight(Heights(Stores.Get<Texture2D>("brick_height")), tileSize) : BrickLayout.RunningBond(tileSize, rows, bricksInARow, rowOffset, variation);
            made.hideFlags = HideFlags.DontSave;
            return made;
        }

        static float[,] Heights(Texture2D picture)
        {
            var points = picture.GetPixels32();
            var made = new float[picture.width, picture.height];
            for (int y = 0; y < picture.height; y++) for (int x = 0; x < picture.width; x++) made[x, y] = points[y * picture.width + x].r / 255f;
            return made;
        }
    }
}
