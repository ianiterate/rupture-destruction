using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>One part in a merged mesh: which, where it stands, and its place among the corners and corner numbers.</summary>
    struct MergedEntry
    {
        public MergedPart part;
        public Matrix4x4 matrix;
        public int vertex, index;

        /// <summary>Whose place it goes by, where the places are told apart from the parts (see <see cref="MergedDraw.Again"/>).</summary>
        public int who;
        public byte moved;
    }

    /// <summary>What a gathering comes to: how much there is, how much of it moved, and the box round it all.</summary>
    struct MergedPlan
    {
        public bool same;
        public int vertices, indices, moved, from, to, vertexGroups, indexGroups;
        public Vector3 low, high;
    }

    /// <summary>
    /// Compares a gathering with the one before. The same parts in the same order keep their places, and only
    /// what moved is written again; anything else is written afresh. For the graphics card it also lists the
    /// parts to place and shares them over groups of threads.
    /// </summary>
    [BurstCompile]
    struct MergedPlanJob : IJob
    {
        public NativeArray<MergedEntry> entries;
        [ReadOnly] public NativeArray<MergedEntry> before;
        [ReadOnly] public NativeArray<Bounds> boxes;
        public int count;
        public bool comparable, onCard;
        [WriteOnly] public NativeArray<MergedCard.Placed> placed;
        [WriteOnly] public NativeArray<Vector2Int> work;
        public NativeArray<MergedPlan> plan;

        public void Execute()
        {
            var p = new MergedPlan { same = comparable, low = Vector3.positiveInfinity, high = Vector3.negativeInfinity };
            for (int i = 0; i < count; i++) Lay(ref p, i);
            for (int i = 0; i < count; i++) Send(ref p, i);
            if (onCard) Share(ref p);
            plan[0] = p;
        }

        // Where an entry comes in the buffers, and whether it still lies there as it was drawn last.
        void Lay(ref MergedPlan p, int i)
        {
            var e = entries[i];
            e.vertex = p.vertices;
            e.index = p.indices;
            e.moved = 1;
            p.vertices += e.part.vertexCount;
            p.indices += e.part.indexCount;
            if (p.same)
            {
                var was = before[i];
                if (was.part.source != e.part.source || was.part.vertex != e.part.vertex || was.part.index != e.part.index) p.same = false;
                else if (was.matrix.Equals(e.matrix)) e.moved = 0;
            }
            Box(ref p, e);
            entries[i] = e;
        }

        // Counts what has to be written again: what moved, or all of it when they are not the same entries as before.
        void Send(ref MergedPlan p, int i)
        {
            var e = entries[i];
            if (!p.same && e.moved == 0)
            {
                e.moved = 1;
                entries[i] = e;
            }
            if (e.moved == 0) return;
            if (p.moved == 0) p.from = e.vertex;
            p.to = e.vertex + e.part.vertexCount;
            if (onCard) placed[p.moved] = ForCard(e);
            p.moved++;
        }

        // The box round a part as it stands now, from the box round its shape.
        void Box(ref MergedPlan p, MergedEntry e)
        {
            var m = e.matrix;
            var box = boxes[e.part.box];
            Vector3 c = box.center, h = box.extents;
            var middle = new Vector3(
                (m.m00 * c.x) + (m.m01 * c.y) + (m.m02 * c.z) + m.m03,
                (m.m10 * c.x) + (m.m11 * c.y) + (m.m12 * c.z) + m.m13,
                (m.m20 * c.x) + (m.m21 * c.y) + (m.m22 * c.z) + m.m23);
            var half = new Vector3(
                (Mathf.Abs(m.m00) * h.x) + (Mathf.Abs(m.m01) * h.y) + (Mathf.Abs(m.m02) * h.z),
                (Mathf.Abs(m.m10) * h.x) + (Mathf.Abs(m.m11) * h.y) + (Mathf.Abs(m.m12) * h.z),
                (Mathf.Abs(m.m20) * h.x) + (Mathf.Abs(m.m21) * h.y) + (Mathf.Abs(m.m22) * h.z));
            p.low = Vector3.Min(p.low, middle - half);
            p.high = Vector3.Max(p.high, middle + half);
        }

        static MergedCard.Placed ForCard(MergedEntry e)
        {
            var m = e.matrix;
            Vector3 a = new(m.m00, m.m10, m.m20), b = new(m.m01, m.m11, m.m21), c = new(m.m02, m.m12, m.m22);
            return new MergedCard.Placed
            {
                a = a, b = b, c = c, at = new Vector3(m.m03, m.m13, m.m23),
                poolVertex = e.part.vertex, vertexCount = e.part.vertexCount, vertex = e.vertex, side = Vector3.Dot(a, Vector3.Cross(b, c)) < 0f ? -1 : 1,
                poolIndex = e.part.index, indexCount = e.part.indexCount, index = e.index,
            };
        }

        // The corners of every moved part first, then, when the parts are not the same as before, their corner numbers.
        void Share(ref MergedPlan p)
        {
            int at = 0, part = 0;
            for (int i = 0; i < count; i++)
            {
                if (entries[i].moved == 0) continue;
                for (int k = 0; k < entries[i].part.vertexCount; k += MergedCard.CornersEach) work[at++] = new Vector2Int(part, k);
                part++;
            }
            p.vertexGroups = at;
            if (p.same) return;
            for (int i = 0; i < count; i++)
                for (int k = 0; k < entries[i].part.indexCount; k += MergedCard.NumbersEach) work[at++] = new Vector2Int(i, k);
            p.indexGroups = at - p.vertexGroups;
        }
    }
}
