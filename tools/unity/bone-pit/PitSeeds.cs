using UnityEngine;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
public static partial class Fort259
{
    // Tab-separated seed, integer seed, free Swamp zone X and Z from the #244 runs.
    public static void SeedCounts()
    {
        Load();
        using (log = new StreamWriter(D + "seeds.txt"))
        {
            log.AutoFlush = true;
            Capacity();
            // Replay the priority search against a fixed set of all earlier reservations.
            foreach (IGrouping<string, string[]> group in File.ReadLines(Path.Combine(D, "..", "occupied.tsv"))
                         .Select(l => l.Split('\t'))
                         .GroupBy(r => r[0]))
            {
                World world = new World { m_seed = int.Parse(group.First()[1]), m_worldGenVersion = 2 };
                WorldGenerator.Initialize(world);
                WorldGenerator g = WorldGenerator.instance;
                HashSet<Vector2Int> occupied =
                    new HashSet<Vector2Int>(group.Select(r => new Vector2Int(int.Parse(r[2]), int.Parse(r[3]))));
                UnityEngine.Random.InitState(unchecked(world.m_seed + (int)0x1b59e5c7));
                // Seed offset above is the stable hash of MWL_BonePit1.
                List<Vector3> used = new List<Vector3>();
                int attempts = 0;
                for (; attempts < 200000 && used.Count < 10; attempts++)
                {
                    Vector2Int id;
                    do
                    {
                        id = new Vector2Int(UnityEngine.Random.Range(-156, 156), UnityEngine.Random.Range(-156, 156));
                    } while (id.magnitude * 64 >= 10000);
                    if (occupied.Contains(id))
                        continue;
                    for (int i = 0; i < 20; i++)
                    {
                        Vector3 p = V(id.x * 64 + UnityEngine.Random.Range(-14f, 14f), 0,
                                      id.y * 64 + UnityEngine.Random.Range(-14f, 14f));
                        if (p.magnitude < 500 || g.GetBiome(p.x, p.z) != Heightmap.Biome.Swamp)
                            continue;
                        p.y = g.GetHeight(p.x, p.z);
                        if (p.y < 30 || p.y - 30 > .35f)
                            continue;
                        g.GetTerrainDelta(p, 18, out float delta, out Vector3 slope);
                        if (delta > 5 || used.Any(u => Vector3.Distance(u, p) < 512))
                            continue;
                        used.Add(p);
                        occupied.Add(id);
                        log.WriteLine($"SITE {group.Key} {p} delta {delta}");
                        break;
                    }
                }
                log.WriteLine($"COUNT {group.Key} earlier {group.Count()} attempts {attempts} pits {used.Count}");
            }
        }
    }
    static void Capacity()
    {
        foreach (IGrouping<string, string[]> group in File.ReadLines(Path.Combine(D, "..", "zones.tsv"))
                     .Select(l => l.Split('\t'))
                     .GroupBy(r => r[0]))
        {
            World world = new World { m_seed = int.Parse(group.First()[1]), m_worldGenVersion = 2 };
            WorldGenerator.Initialize(world);
            WorldGenerator g = WorldGenerator.instance;
            UnityEngine.Random.InitState(world.m_seed);
            List<Vector3> used = new List<Vector3>();
            int candidates = 0;
            foreach (string[] row in group.OrderBy(r => UnityEngine.Random.value))
            {
                Vector3 zone = V(64 * int.Parse(row[2]), 0, 64 * int.Parse(row[3]));
                for (int i = 0; i < 20; i++)
                {
                    Vector3 p = zone + V(UnityEngine.Random.Range(-14f, 14f), 0, UnityEngine.Random.Range(-14f, 14f));
                    if (p.magnitude < 500 || g.GetBiome(p.x, p.z) != Heightmap.Biome.Swamp)
                        continue;
                    float h = g.GetHeight(p.x, p.z) - 30;
                    if (h < 0 || h > .35f)
                        continue;
                    g.GetTerrainDelta(p, 18, out float delta, out Vector3 slope);
                    if (delta > 5)
                        continue;
                    candidates++;
                    if (!used.Any(u => Vector3.Distance(u, p) < 512))
                        used.Add(p);
                    break;
                }
            }
            log.WriteLine(
                $"SEED {group.Key} free {group.Count()} eligible {candidates} spaced {used.Count} of request {Math.Min(10,used.Count)}/10");
        }
    }
}
