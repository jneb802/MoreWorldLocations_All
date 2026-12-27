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
    static IEnumerable<Vector3> Probes()
    {
        yield return Summit;
        for (int i = 0; i < 3; i++)
            yield return Grave(i) + (Grave(i) - Summit) * .15f;
        for (int i = 0; i <= 12; i++)
            yield return RayAt(12 + i * 8, 17.05f, Elevation(12 + i * 8));
        for (int a = 0; a < 360; a += 30)
            yield return RayAt(a, 21.5f, 0);
    }
    static void Checks()
    {
        InitWalk();
        Physics.SyncTransforms();
        // Require direct support from the mesa even with all destructible rocks and the tree gone.
        int supportMask = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
        foreach (WearNTear w in bp.GetComponentsInChildren<WearNTear>())
        {
            bool supported = w.GetComponentsInChildren<Collider>()
                                 .Where(c => c.enabled && !c.isTrigger && !c.attachedRigidbody)
                                 .Any(c => Physics
                                               .OverlapBox(c.bounds.center, c.bounds.extents + Vector3.one * .15f,
                                                           Quaternion.identity, supportMask, ignore)
                                               .Any(h => h.transform == bp.Find("Table")));
            log.WriteLine($"direct table support {w.name} {supported}");
        }
        foreach (Transform t in bp.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("JVLmock_")))
        {
            GameObject a = Asset(t.name.Substring(8));
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t) != AssetDatabase.GetAssetPath(a) ||
                !PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) ||
                (!Sync(a) && t.localScale != a.transform.localScale))
                throw new Exception("link or scale " + t.name);
            log.WriteLine(
                $"mock {t.name} {t.position:F2} scale {t.localScale.x} wear {t.GetComponent<WearNTear>()!=null}");
        }
        int missing = root.GetComponentsInChildren<Transform>(true).Sum(
            t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        int areas = root.GetComponentsInChildren<EffectArea>(true).Count(
            t => (new SerializedObject(t).FindProperty("m_type").intValue & 4) != 0);
        log.WriteLine(
            $"missing {missing} PlayerBase {areas} spawners {bp.GetComponentsInChildren<CreatureSpawner>(true).Length} wear {bp.GetComponentsInChildren<WearNTear>(true).Length}");
        int flat = 0, holes = 0;
        for (int i = -140; i <= 140; i++)
            for (int j = -140; j <= 140; j++)
            {
                if (i * i + j * j > 19600)
                    continue;
                if (!Physics.Raycast(Summit + V(.1f * i, .04f, .1f * j), Vector3.down, out RaycastHit h, .08f, walkMask,
                                     ignore) ||
                    Mathf.Abs(h.point.y - H) > .002f)
                    holes++;
                else
                    flat++;
            }
        log.WriteLine($"14 m radius flat {flat} holes {holes}");
        for (int i = 0; i < 3; i++)
        {
            Vector3 g = Grave(i), d = (g - Summit).normalized;
            Vector3 eye = bp.Find("PerchFlight").position;
            Physics.Linecast(eye, g + Vector3.up * .7f, out RaycastHit hit, walkMask, ignore);
            float margin = 0;
            for (float r = .85f; r < 16; r += .05f)
            {
                Vector3 p = g + d * r;
                if (!Physics.Raycast(p + Vector3.up * .1f, Vector3.down, .15f, walkMask, ignore) ||
                    Physics.CheckCapsule(p + Vector3.up * (radius + .01f), p + Vector3.up * (height - radius + .01f),
                                         radius, walkMask, ignore))
                    break;
                margin = r;
            }
            log.WriteLine(
                $"grave {i} radius {Vector3.Distance(g,Summit)} pair {Vector3.Distance(g,Grave((i+1)%3)):F2} line hit {hit.collider?.name} at {hit.point} clear behind {margin:F2}");
        }
        int blocked = 0, n = 0;
        for (int i = 0; i <= 400; i++)
            for (int j = -10; j <= 10; j++)
            {
                float a = First + i * .24f;
                Vector3 p = RayAt(a, 17.4f + .1f * j, Elevation(a));
                n++;
                // Sweep the rounded base of the player onto both triangles at each seam.
                Vector3 from = p + Vector3.up * (radius + .35f);
                bool floor = Physics.SphereCast(from, radius, Vector3.down, out RaycastHit h, .7f, walkMask, ignore);
                Vector3 bottom = from - Vector3.up * h.distance + Vector3.up * .006f;
                if (!floor || (h.collider.name != "Ascent" && !(i < 5 && h.collider.name == "Shore")) ||
                    h.normal.y < .788f ||
                    Physics.CheckCapsule(bottom, bottom + Vector3.up * (height - 2 * radius), radius, walkMask, ignore))
                {
                    if (blocked++ < 8)
                        log.WriteLine($"obstruction {p} {h.point} {h.collider?.name} normal {h.normal.y}");
                }
            }
        log.WriteLine($"2 m corridor {n} blocked {blocked}");
        Scan("site", .15f);
    }
}
