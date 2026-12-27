using UnityEngine;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
public static partial class Fort259
{
    // Tab-separated seed, integer seed, occupied zone X and Z from the #244 runs.
    public static void SeedCounts()
    {
        Load();
        using (log = new StreamWriter(D + "seeds.txt"))
        {
            log.AutoFlush = true;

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
                foreach (string site in new[] { "MWL_BonePit1", "MWL_BurntHall1", "MWL_StrandedShips1" })
                {
                    bool pit = site == "MWL_BonePit1", hall = site == "MWL_BurntHall1";
                    int count = pit ? 10 : hall ? 8 : 6;
                    UnityEngine.Random.InitState(unchecked(world.m_seed + (pit    ? 0x1b59e5c7
                                                                           : hall ? 0x6efec6fc
                                                                                  : (int)0x0b153c7c)));
                    List<Vector3> used = new List<Vector3>();
                    int attempts = 0;
                    for (; attempts < 200000 && used.Count < count; attempts++)
                    {
                        Vector2Int id;
                        do
                        {
                            id = new Vector2Int(UnityEngine.Random.Range(-156, 156),
                                                UnityEngine.Random.Range(-156, 156));
                        } while (id.magnitude * 64 >= 10000);
                        if (occupied.Contains(id))
                            continue;
                        for (int i = 0; i < 20; i++)
                        {
                            Vector3 p = V(id.x * 64 + UnityEngine.Random.Range(-12f, 12f), 0,
                                          id.y * 64 + UnityEngine.Random.Range(-12f, 12f));
                            if (p.magnitude < 500 || g.GetBiome(p.x, p.z) != Heightmap.Biome.Swamp)
                                continue;
                            p.y = g.GetHeight(p.x, p.z);
                            if (p.y < 30 || p.y - 30 > .35f)
                                continue;
                            g.GetTerrainDelta(p, 20, out float delta, out Vector3 slope);
                            if (delta > 5 || used.Any(u => Vector3.Distance(u, p) < 512))
                                continue;
                            used.Add(p);
                            occupied.Add(id);
                            log.WriteLine($"SITE {site} {group.Key} {p} delta {delta}");
                            break;
                        }
                    }
                    log.WriteLine(
                        $"COUNT {site} {group.Key} earlier {group.Count()} attempts {attempts} placed {used.Count}");
                }
            }
        }
    }
}
