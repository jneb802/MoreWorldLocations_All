using System.Collections.Generic;
using UnityEngine;
using Biome = Heightmap.Biome;

namespace More_World_Locations_AIO
{
    // Test the connected mountain, including curved ridges and internal pockets.
    // A lattice gives a shared answer for all candidates on the same mountain.
    internal static class MountainBorder
    {
        internal const int Step = 16;
        private static WorldGenerator? world;
        private static readonly Dictionary<Vector2Int, bool> Answers = new Dictionary<Vector2Int, bool>();
        private static readonly Queue<Vector2Int> Pending = new Queue<Vector2Int>();
        private static readonly HashSet<Vector2Int> Seen = new HashSet<Vector2Int>();

        internal static bool Applies(string name)
        {
            return name == "MWL_MountainDvergrShrine1" || name == "MWL_MountainDvergrShrine2";
        }

        internal static bool Surrounded(Vector3 point)
        {
            WorldGenerator generator = WorldGenerator.instance;
            if (!ReferenceEquals(generator, world))
            {
                Answers.Clear();
                world = generator;
            }
            Vector2Int start = new Vector2Int(Mathf.RoundToInt(point.x / Step), Mathf.RoundToInt(point.z / Step));
            bool accepted;
            if (Answers.TryGetValue(start, out accepted)) return accepted;
            if (generator.GetBiome(start.x * Step, start.y * Step) != Biome.Mountain) return false;
            Pending.Clear();
            Seen.Clear();
            Pending.Enqueue(start);
            Seen.Add(start);
            accepted = true;
            while (Pending.Count > 0 && accepted)
            {
                Vector2Int cell = Pending.Dequeue();
                for (int x = -1; x <= 1 && accepted; x++)
                for (int z = -1; z <= 1 && accepted; z++)
                {
                    Vector2Int next = new Vector2Int(cell.x + x, cell.y + z);
                    if (Seen.Contains(next)) continue;
                    bool known;
                    if (Answers.TryGetValue(next, out known))
                    {
                        accepted = known;
                        continue;
                    }
                    Biome biome = generator.GetBiome(next.x * Step, next.y * Step);
                    if (biome == Biome.Mistlands) continue;
                    if (biome != Biome.Mountain) { accepted = false; break; }
                    Seen.Add(next);
                    Pending.Enqueue(next);
                }
            }
            foreach (Vector2Int cell in Seen) Answers[cell] = accepted;
            return accepted;
        }
    }
}
