using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Rupture.Showcase
{
    /// <summary>Keeps what is heard, for a check: a .wav file of it.</summary>
    sealed class Tape
    {
        const int Head = 44, Deep = 2;      // bytes before the sound, bytes a sample

        readonly List<float> kept = new();
        int channels = 2;

        /// <summary>A little more of it. (On the thread that plays.)</summary>
        /// <param name="data">Its samples.</param>
        /// <param name="wide">How many channels they are for.</param>
        internal void Add(float[] data, int wide)
        {
            channels = wide;
            lock (kept) kept.AddRange(data);
        }

        /// <summary>Writes the file.</summary>
        /// <param name="file">Its name.</param>
        /// <param name="rate">Samples a second.</param>
        internal void Keep(string file, int rate)
        {
            using var to = new BinaryWriter(File.Create(file));
            lock (kept)
            {
                int size = kept.Count * Deep;
                to.Write(Encoding.ASCII.GetBytes("RIFF"));
                to.Write(Head - 8 + size);
                to.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                to.Write(16);
                to.Write((short)1);
                to.Write((short)channels);
                to.Write(rate);
                to.Write(rate * channels * Deep);
                to.Write((short)(channels * Deep));
                to.Write((short)(Deep * 8));
                to.Write(Encoding.ASCII.GetBytes("data"));
                to.Write(size);
                foreach (float one in kept) to.Write((short)(Math.Clamp(one, -1f, 1f) * short.MaxValue));
            }
        }
    }
}
