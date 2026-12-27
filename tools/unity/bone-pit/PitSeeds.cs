using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using R = UnityEngine.Random;
public static partial class Fort259
{
    static int Hash16(string s)
    {
        unchecked
        {
            int a = 5381, b = a;
            for (int i = 0; i < s.Length; i++)
                if (i % 2 == 0)
                    a = a * 33 ^ s[i];
                else
                    b = b * 33 ^ s[i];
            return a + b * 1566083941;
        }
    }
    static WorldGenerator gen;
    // Interpolate corner biomes before sampling the two heightmap triangles.
    static float Blend16(float x, float z)
    {
        int u = Mathf.FloorToInt((x + 32) / 64) * 64 - 32, v = Mathf.FloorToInt((z + 32) / 64) * 64 - 32;
        float H(int a, int b) => gen.GetBiomeHeight(gen.GetBiome(a, b), x, z, out Color mask);
        float t = Mathf.SmoothStep(0, 1, (x - u) / 64);
        return Mathf.Lerp(Mathf.Lerp(H(u, v), H(u + 64, v), t), Mathf.Lerp(H(u, v + 64), H(u + 64, v + 64), t),
                          Mathf.SmoothStep(0, 1, (z - v) / 64));
    }
    static float Base16(float x, float z)
    {
        int u = Mathf.FloorToInt(x), v = Mathf.FloorToInt(z);
        float a = x - u, b = z - v;
        float h = Blend16(u, v), r = Blend16(u + 1, v), t = Blend16(u, v + 1), d = Blend16(u + 1, v + 1);
        return a + b < 1 ? h + (r - h) * a + (t - h) * b : d + (t - d) * (1 - a) + (r - d) * (1 - b);
    }
    static void Record16(string seed, string pass, string site, Vector3 p, int i, float delta)
    {
        log.WriteLine($"{seed},{pass},{site},{i},{p.x:R},{p.z:R},{p.y:R},{Base16(p.x,p.z):R},{delta:F3}");
        using (BinaryWriter w = new BinaryWriter(
                   File.Create(D + seed + pass + site + i + ".bin"))) for (int z = -22; z <= 22; z++) for (int x = -22;
                                                                                                           x <= 22; x++)
            w.Write(Blend16(Mathf.Floor(p.x) + x, Mathf.Floor(p.z) + z));
    }
    // In FORT_OUT, prior.tsv lists seed and occupied zone X Z before these sites (tab separated).
    // coords.tsv lists seed and earlier Treehouse world X Z (space separated). No header.
    // Run depths.py on the resulting grids with the old and new bundle directories.
    public static void SeedCounts()
    {
        Load();
        string[] sites = { "MWL_BonePit1", "MWL_BurntHall1", "MWL_StrandedShips1", "MWL_TreeFort1" };
        string[] earlier = File.ReadAllLines(Path.Combine(D, "prior.tsv"));
        using (log = new StreamWriter(D + "sites.csv"))
        {
            log.AutoFlush = true;
            log.WriteLine("seed,pass,site,index,x,z,point,mesh,delta");
            foreach (string seed in new[] { "zYgDyPWWcy" }.Concat(earlier.Select(l => l.Split('\t')[0]).Distinct()))
            {
                int k = Hash16(seed);
                WorldGenerator.Initialize(new World { m_seed = k, m_worldGenVersion = 2 });
                gen = WorldGenerator.instance;
                // The client rounded the coordinates. Keep both probes out of the site totals.
                if (seed == "zYgDyPWWcy")
                {
                    foreach (Vector3 q in new[] { V(1855, 0, 1528), V(1854.75f, 0, 1527.50f) })
                    {
                        Vector3 p = q;
                        p.y = gen.GetHeight(p.x, p.z);
                        Record16(seed, "probe", sites[2], p, q.x == 1855 ? 1 : 2, 0);
                    }
                }
                foreach (string mode in new[] { "old", "median" })
                {
                    HashSet<Vector2Int> occupied =
                        new HashSet<Vector2Int>(earlier.Where(l => l.StartsWith(seed + "\t"))
                                                    .Select(l => l.Split('\t'))
                                                    .Select(a => new Vector2Int(int.Parse(a[1]), int.Parse(a[2]))));
                    foreach (string site in sites)
                    {
                        bool fort = site == sites[3];
                        int radius = fort ? 18 : 20, count = new[] { 10, 8, 6, 5 }[System.Array.IndexOf(sites, site)];
                        R.InitState(unchecked(k + Hash16(site)));
                        List<Vector3> used = new List<Vector3>();
                        if (fort)
                            foreach (string row in File.ReadLines(D + "coords.tsv")
                                         .Where(l => l.StartsWith(seed + " ")))
                                used.Add(V(float.Parse(row.Split(' ')[1]), 30, float.Parse(row.Split(' ')[2])));
                        for (int step = 0, n = 0; step < 200000 && n < count; step++)
                        {
                            Vector2Int id;
                            do
                            {
                                id = new Vector2Int(R.Range(-156, 156), R.Range(-156, 156));
                            } while (id.magnitude * 64 >= 10000);
                            if (occupied.Contains(id))
                                continue;
                            if ((fort || mode == "median") &&
                                gen.GetBiomeArea(V(id.x * 64, 0, id.y * 64)) != Heightmap.BiomeArea.Median)
                                continue;
                            for (int j = 0; j < 20; j++)
                            {
                                Vector3 p = V(id.x * 64 + R.Range(radius - 32f, 32f - radius), 0,
                                              id.y * 64 + R.Range(radius - 32f, 32f - radius));
                                if (p.magnitude < 500 || gen.GetBiome(p.x, p.z) != Heightmap.Biome.Swamp)
                                    continue;
                                p.y = gen.GetHeight(p.x, p.z);
                                if (p.y < 30 || p.y > (fort ? 32 : 30.35f))
                                    continue;
                                gen.GetTerrainDelta(p, radius, out float delta, out Vector3 slope);
                                if (delta > 5 || used.Any(u => Vector3.Distance(u, p) < 512))
                                    continue;
                                used.Add(p);
                                occupied.Add(id);
                                Record16(seed, mode, site, p, ++n, delta);
                                break;
                            }
                        }
                    }
                }
            }
        }
    }
}
