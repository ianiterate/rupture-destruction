// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// What weighs on the parts of a baked building beside their own mass: what came down on it, and what it carries more on
    /// one side because it is pushed or leans.
    /// </summary>
    sealed class StrainLoads
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLevels levels;
        readonly BuildingPushes pushes;
        readonly BuildingSway sway;
        readonly StrainParts strainParts;
        readonly FieldLoads fieldLoads;

        /// <summary>Per part: what it carries more or less because the building is pushed over or leans, kg, for the loads asked for last.</summary>
        internal float[] tipped;
        /// <summary>Whether any of it is not zero.</summary>
        internal bool anyTipped;

        // Per level what stands in it: its section, and that times where it is, once and twice.
        struct Standing2D
        {
            public float area;
            public Vector2 sum;
            public float xx, zz, xz;
            public Vector2 middle, slope;     // what a square metre gets for every metre it stands from the middle, kg
            public float bends;               // and what it gets wherever it stands, kg: pushed sideways, a column is bent

            public void Add(Bounds box, float section)
            {
                Vector2 at = new(box.center.x, box.center.z), size = new(box.size.x, box.size.z);
                area += section;
                sum += at * section;
                xx += section * (at.x * at.x + size.x * size.x / 12f);
                zz += section * (at.y * at.y + size.y * size.y / 12f);
                xz += section * at.x * at.y;
            }

            // (turned: what the push turns it over with, along x and z.)
            public void FindSlope(Vector2 turned)
            {
                middle = sum / area;
                float alongX = xx - sum.x * middle.x, alongZ = zz - sum.y * middle.y, mixed = xz - sum.x * middle.y;
                float both = alongX + alongZ, apart = alongX * alongZ - mixed * mixed;
                // (All in one line: it only withstands what turns it along that line.)
                if (apart > 1e-3f * both * both) slope = new Vector2(alongZ * turned.x - mixed * turned.y, alongX * turned.y - mixed * turned.x) / apart;
                else if (both > 1e-3f) slope = turned / both;
            }
        }

        Standing2D[] stands;
        const float Bends = 2f;               // of what an earthquake pushes a storey sideways with: as much more its columns and walls carry together
        const float Under = 6f;               // m: what lies this far to the side of its middle still holds a load up
        const float TakenIn = 1f;              // m: how deep below the top a load is taken
        const float Spread = 4f;              // m: how far round its middle it presses hard

        /// <summary>Initializes a new instance of the <see cref="StrainLoads"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal StrainLoads(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            levels = building.levels;
            pushes = building.pushes;
            sway = building.sway;
            strainParts = building.strainParts;
            fieldLoads = building.fieldLoads;
        }

        /// <summary>
        /// What a push from the side puts on every column and wall: as in a post that is bent, more the further it stands from the
        /// middle of all that stands at its height, on the far side added and on the near side taken off. An earthquake bends all of them.
        /// </summary>
        internal void Overturn(int parts)
        {
            anyTipped = pushes.felt.Count > 0;
            if (!anyTipped) return;
            int count = levels.across.Length;
            if (tipped == null || tipped.Length < parts) tipped = new float[structure.pieceCount];
            stands ??= new Standing2D[count];
            System.Array.Clear(stands, 0, count);
            System.Array.Clear(tipped, 0, parts);
            for (int i = 0; i < parts; i++)
            {
                if (!Upright(i, out var box, out float section)) continue;
                var (low, high) = LevelsOf(box);
                for (int k = low; k <= high; k++) stands[k].Add(box, section);
            }
            for (int k = 0; k < count; k++)
            {
                if (stands[k].area <= 0f) continue;
                float height = levels.foot + k * building.levelHeight;
                stands[k].FindSlope(pushes.TurnedOver(height, columns: true));
                stands[k].bends = Bends * sway.PushAbove(height) / stands[k].area;
            }

            for (int i = 0; i < parts; i++)
            {
                if (!Upright(i, out var box, out float section)) continue;
                Standing2D s = stands[LevelsOf(box).low];
                tipped[i] = Vector2.Dot(new Vector2(box.center.x, box.center.z) - s.middle, s.slope) * section + s.bends * section;
            }
        }

        // Columns and walls, whole or a piece of one: floors only pass it on.
        bool Upright(int part, out Bounds box, out float section)
        {
            int from = strainParts.partSource[part], m = pieces.ElementOf(from);
            box = default; section = 0f;
            if (pieces.flat[m] || pieces.Shatters(m)) return false;
            var e = structure.elements[m];
            var shape = structure.shapes[e.shape];
            box = from >= 0 ? e.bounds : Geometry.Across(shape.pieces[~from - e.firstPiece].bounds, e.toStructure);
            section = from >= 0 ? shape.volume * Mathf.Abs(e.toStructure.determinant) / Mathf.Max(0.01f, box.size.y) : strainParts.pieceSection[~from];
            return true;
        }

        // The levels whose middle it stands across, or the one its own middle is in.
        (int low, int high) LevelsOf(Bounds box)
        {
            int last = levels.across.Length - 1;
            int low = Mathf.CeilToInt((box.min.y - levels.foot) / building.levelHeight - 0.5f), high = Mathf.FloorToInt((box.max.y - levels.foot) / building.levelHeight - 0.5f);
            if (high < low) low = high = Mathf.FloorToInt((box.center.y - levels.foot) / building.levelHeight);
            return (Mathf.Clamp(low, 0, last), Mathf.Clamp(high, 0, last));
        }

        /// <summary>Adds what fields put on each part (see <see cref="RuptureField.load"/>).</summary>
        internal void PutOnByFields(StrainSolver solver)
        {
            if (fieldLoads.IsNone) return;
            for (int i = 0; i < solver.parts; i++) solver.weight[i] += fieldLoads.On(strainParts.partSource[i]);
        }

        /// <summary>Shares a weight that has come down over what stands highest under it: most on the nearest.</summary>
        internal void PutOn(StrainSolver solver, int level, float weight, Vector2 at)
        {
            float high = levels.foot + (level + 1.5f) * building.levelHeight, top = float.MinValue, sum = 0f;
            for (int i = 0; i < solver.parts; i++)
            {
                Vector3 c = pieces.CentreOf(strainParts.partSource[i]);
                if (c.y <= high && c.y > top && Away(c, at) < Under * Under) top = c.y;
            }
            if (top <= float.MinValue) return;
            for (int i = 0; i < solver.parts; i++) if (Takes(i, top, at, out float take)) sum += take;
            for (int i = 0; i < solver.parts; i++) if (Takes(i, top, at, out float take)) solver.weight[i] += weight * take / sum;
        }

        // Whether a part is one of the highest, and then how much of such a weight it takes, to be shared out.
        bool Takes(int part, float top, Vector2 at, out float take)
        {
            Vector3 c = pieces.CentreOf(strainParts.partSource[part]);
            float far = Away(c, at) / (Spread * Spread);
            take = pieces.MassOf(strainParts.partSource[part]) / (1f + far * far);
            return c.y <= top && c.y >= top - TakenIn;
        }

        static float Away(Vector3 c, Vector2 at) => (new Vector2(c.x, c.z) - at).sqrMagnitude;
    }
}
