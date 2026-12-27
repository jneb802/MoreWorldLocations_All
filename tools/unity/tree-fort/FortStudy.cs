using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
public static partial class Fort259
{
    public static void Study()
    {
        Load();
        using (log = new StreamWriter(D + "study.txt"))
        {
            foreach (string n in ("SwampTree1 SwampTree1_log wood_floor wood_stepladder wood_stair wood_beam " +
                                  "wood_beam_45 wood_wall_half woodwall wood_wall_roof_45 wood_roof_45 wood_roof " +
                                  "wood_pole_log_4 wood_log_45 wood_fence wood_pole wood_pole2 wood_beam_1 gas_flame " +
                                  "Spawner_Wraith TreasureChest_swamp Spawner_imp_respawn")
                         .Split(' '))
            {
                try
                {
                    GameObject g = Object.Instantiate(Asset(n), Vector3.zero, Quaternion.identity);
                    Physics.SyncTransforms();
                    Bounds b = B(g);
                    log.WriteLine(n + " " + b.min.ToString("F2") + " " + b.max.ToString("F2") + " sync " + Sync(g) +
                                  " " + Use(g));
                    foreach (Collider c in g.GetComponentsInChildren<Collider>().Take(5))
                        log.WriteLine("coll " + c.bounds.min.ToString("F2") + " " + c.bounds.max.ToString("F2"));
                    log.WriteLine(string.Join(" ", g.GetComponentsInChildren<Transform>()
                                                       .Where(t => t.tag == "snappoint")
                                                       .Select(t => t.position.ToString("F1"))));
                    Object.DestroyImmediate(g);
                }
                catch (System.Exception e)
                {
                    log.WriteLine(e.Message);
                }
            }
        }
    }
}
