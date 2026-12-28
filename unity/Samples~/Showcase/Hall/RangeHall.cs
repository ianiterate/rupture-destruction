using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What the hall has for the shooting range behind its door: the line and the distances on the floor, its name on the far wall, blocks that stop what is shot, and stores along the sides.</summary>
    sealed class RangeHall
    {
        /// <summary>Where one stands to shoot, m before the middle of the range.</summary>
        internal const float Line = -18f;

        const float Wide = 30f, End = (Hall.Far - Hall.East) / 2f;       // m

        readonly Hall hall;
        readonly HallProps props;
        readonly HallMesh blocks, orange, cream;

        /// <summary>Initializes a new instance of the <see cref="RangeHall"/> class.</summary>
        internal RangeHall(Hall hall, HallProps props, HallMesh blocks, HallMesh orange, HallMesh cream) => (this.hall, this.props, this.blocks, this.orange, this.cream) = (hall, props, blocks, orange, cream);

        /// <summary>Puts all of it in its place.</summary>
        internal void Place()
        {
            Floor();
            Name();
            Stop();
            for (int side = -1; side <= 1; side += 2)
            {
                props.Rack(new Vector3(Hall.East + 9f, 0f, side * 35.6f));
                props.Pallets(new Vector3(Hall.East + 19f, 0f, side * 35.4f), 20 + side);
                props.Rack(new Vector3(Hall.East + 29f, 0f, side * 35.6f));
                props.Pallets(new Vector3(Hall.East + 39f, 0f, side * 35.4f), 30 + side);
            }
        }

        static Pose At(float x, float y, float z) => new(Hall.Range.At(new Vector3(x, y, z)), Hall.Range.rotation);

        static Pose Flat(float x, float z)
        {
            var at = At(x, 0.012f, z);
            return new Pose(at.position, at.rotation * Quaternion.Euler(90f, 0f, 0f));
        }

        // The line to shoot from, the sides of the range, and how far off things are.
        void Floor()
        {
            static void Tape(HallMesh of, float x, float z, float wide, float deep) => of.Box(At(x, 0.004f, z), new Vector3(wide, 0.008f, deep));
            const float last = 20f;
            Tape(orange, 0f, Line + 1f, Wide, 0.3f);
            for (int side = -1; side <= 1; side += 2) Tape(orange, side * Wide / 2f, (Line + 1f + last) / 2f, 0.18f, last - Line - 1f);
            Words.Say(hall.transform, "FIRING LINE", Flat(0f, Line - 0.1f), 0.8f, Style.Cream);
            for (int far = 5; far <= 35; far += 5)
                for (int side = -1; side <= 1; side += 2)
                {
                    Tape(cream, side * (Wide / 2f - 0.8f), Line + 1f + far, 1.2f, 0.08f);
                    Words.Say(hall.transform, $"{far} m", Flat(side * (Wide / 2f - 0.8f), Line + 1.6f + far), 0.6f, Style.Cream);
                }
        }

        void Name()
        {
            string number = $"{Chapters.All.Count:00}", name = Chapters.All[^1].Name.ToUpperInvariant();
            Words.Say(hall.transform, number, At(-13.4f, 16.6f, End - 0.32f), 6.5f, Style.Ink);
            Words.Say(hall.transform, name, At(-9f, 15f, End - 0.32f), 3.2f, Style.Orange, true);
            Words.Say(hall.transform, name, Flat(0f, Line - 3.6f), 1.6f, Style.Cream);
        }

        // Concrete blocks across the far end, four high, each row half a block along.
        void Stop()
        {
            const float block = 2.4f, high = 0.8f, deep = 1.2f, wide = Wide + 4f;
            for (int row = 0; row < 4; row++)
                for (float x = -wide / 2f + (row % 2) * block / 2f; x < wide / 2f; x += block)
                    blocks.Box(At(x + block / 2f, (row + 0.5f) * high, End - 1.3f), new Vector3(block - 0.03f, high - 0.02f, deep));
            hall.Solid(At(block / 4f, 2f * high, End - 1.3f), new Vector3(wide + block, 4f * high, deep));
        }
    }
}
