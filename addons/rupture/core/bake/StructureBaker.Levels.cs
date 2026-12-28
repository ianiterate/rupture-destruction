// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;

namespace Rupture.Editor
{
    // The order a building is built in, for one that breaks from large to small: storeys, in them rooms, in those elements.
    public static partial class StructureBaker
    {
        const int Rounds = 4;       // of moving elements to the room they are joined to

        static void FindLevels(Draft draft, List<BakedLink> links, float roomSize)
        {
            if (draft.elements.Length == 0) return;
            var storeys = StoreyFinder.Find(draft.elements, draft.bounds);
            var rooms = Rooms(draft, storeys, roomSize);
            var joins = Joins(draft, links);
            int round = 0;
            while (round < Rounds && JoinUp(storeys, rooms, joins)) round++;
            LevelNumbers.Close(rooms);
            for (int i = 0; i < draft.elements.Length; i++)
            {
                draft.elements[i].storey = storeys[i] + 1;
                draft.elements[i].room = rooms[i] + 1;
            }
        }

        // The rooms of all storeys, numbered through.
        static int[] Rooms(Draft draft, int[] storeys, float roomSize)
        {
            var members = new SortedDictionary<int, List<int>>();
            for (int i = 0; i < storeys.Length; i++)
            {
                if (!members.TryGetValue(storeys[i], out var list)) members[storeys[i]] = list = new List<int>();
                list.Add(i);
            }

            var rooms = new int[storeys.Length];
            int next = 0;
            foreach (var list in members.Values)
            {
                var found = RoomFinder.Find(draft.elements, draft.shapes, list, roomSize);
                int count = LevelNumbers.Close(found);
                for (int i = 0; i < found.Length; i++) rooms[list[i]] = next + found[i];
                next += count;
            }

            return rooms;
        }

        // Per element: which others it is joined to, and by how much, m2.
        static List<(int other, float area)>[] Joins(Draft draft, List<BakedLink> links)
        {
            var elementOf = new int[draft.pieces];
            for (int i = 0; i < draft.elements.Length; i++)
            {
                int first = draft.elements[i].firstPiece, count = draft.shapes[draft.elements[i].shape].pieces.Length;
                for (int g = first; g < first + count; g++) elementOf[g] = i;
            }

            var joins = new List<(int, float)>[draft.elements.Length];
            for (int i = 0; i < joins.Length; i++) joins[i] = new List<(int, float)>();
            foreach (var link in links)
            {
                if (link.b < 0) continue;
                int a = elementOf[link.a], b = elementOf[link.b];
                joins[a].Add((b, link.area));
                joins[b].Add((a, link.area));
            }

            return joins;
        }

        // An element that nothing joins to its own room goes with the room of its storey it is joined to most: it would come off alone.
        static bool JoinUp(int[] storeys, int[] rooms, List<(int other, float area)>[] joins)
        {
            bool moved = false;
            var to = new SortedDictionary<int, float>();
            for (int i = 0; i < rooms.Length; i++)
            {
                to.Clear();
                foreach (var (other, area) in joins[i])
                    if (storeys[other] == storeys[i]) to[rooms[other]] = to.TryGetValue(rooms[other], out float so) ? so + area : area;
                if (to.Count == 0 || to.ContainsKey(rooms[i])) continue;
                int best = -1;
                foreach (int room in to.Keys) if (best < 0 || to[room] > to[best]) best = room;
                rooms[i] = best;
                moved = true;
            }

            return moved;
        }
    }
}
