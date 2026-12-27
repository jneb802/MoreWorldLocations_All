using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Choosing258
{
    public static void Study()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "study.txt") { AutoFlush = true })
        {
            log.WriteLine("Linear " + Ore47Game.On);
            foreach (string name in (
                         "cliff_ashlands4 cliff_ashlands5 cliff_ashlands6 cliff_ashlands7_HalfArch cliff_ashlands8 " +
                         "FlowRock FlowRock_Pointy FlowArch_1 FlowArch_2 Ashlands_LavaRock1 Ashlands_LavaRock5 " +
                         "Ashlands_LavaRock6 Ashlands_LavaRock8 lavarock_ashlands1 Ashlands_Ruins_Ramp " +
                         "Ashlands_Ruins_Floor_3x3 Ashlands_Ruins_Floor_6x6 Ashlands_Ruins_Wall_Broken3_4x6 " +
                         "Ashlands_Ruins_twist_PillarBaseSmall Ashlands_Pillar4 Ashlands_Pillar4_tip_broken1 " +
                         "Ashlands_Pillar4_tip_broken2 Ashlands_Pillar4_tip3_broken1 AshlandsTree1 AshlandsTree3 " +
                         "AshlandsTree4 AshlandsTree5 AshlandsTree6 Skull1 Skull2 GraveStone_CharredFaderLocation " +
                         "FallenValkyrie")
                         .Split(' '))
            {
                string path =
                    reg.ContainsKey(name) ? reg[name] : "Assets/world/Props/Ashlands/Rocks/model/" + name + ".prefab";
                GameObject a = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!a)
                {
                    log.WriteLine("missing " + name);
                    continue;
                }
                GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(a);
                g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Physics.SyncTransforms();
                Bounds b = B(g);
                log.WriteLine(
                    $"{name} {b.size:F2} minY {b.min.y:F2} sync {(Sync(a)?1:0)} manifest {reg.ContainsKey(name)} colliders {g.GetComponentsInChildren<Collider>().Length} wear {g.GetComponentsInChildren<WearNTear>().Length} materials {string.Join(",",g.GetComponentsInChildren<MeshRenderer>().Select(r=>r.sharedMaterial?.name).Distinct().Take(3))}");
                U.DestroyImmediate(g);
            }
            foreach (string n in new[] { "CharredRuins2", "CharredTowerRuins1", "MorgenHole1", "SulfurArch",
                                         "VoltureNest", "FaderLocation" })
            {
                GameObject a =
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/world/Locations/Ashlands/" + n + ".prefab");
                Transform[] parts = a.GetComponentsInChildren<Transform>(true);
                log.WriteLine(n + " terrain " + a.GetComponentsInChildren<TerrainModifier>(true).Length + " lights " +
                              a.GetComponentsInChildren<Light>(true).Length);
                foreach (IGrouping<string, Transform> group in parts.GroupBy(t => t.name.Split(' ')[0])
                             .Where(p => p.Key.StartsWith("cliff_") || p.Key.StartsWith("Ashlands_") ||
                                         p.Key.StartsWith("GraveStone_")))
                {
                    log.WriteLine(
                        $" {group.Key} x{group.Count()} y {group.Min(t=>t.position.y):F1}..{group.Max(t=>t.position.y):F1} scale {group.Min(t=>t.lossyScale.x):F2}..{group.Max(t=>t.lossyScale.x):F2}");
                }
            }
            log.WriteLine("DONE");
        }
    }
}
