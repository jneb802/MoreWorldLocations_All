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
        for (int i = 0; i <= 5; i++)
            yield return Route(i);
        foreach (Vector3 p in Slabs)
            yield return p;
    }
    static void Budget(Transform group)
    {
        HashSet<Renderer> lower = new HashSet<Renderer>();
        foreach (LODGroup g in group.GetComponentsInChildren<LODGroup>())
        {
            LOD[] lod = g.GetLODs();
            foreach (LOD l in lod.Skip(1))
                foreach (Renderer r in l.renderers)
                    if (!lod[0].renderers.Contains(r))
                        lower.Add(r);
        }
        Renderer[] visible =
            group.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !lower.Contains(r)).ToArray();
        long count = 0;
        foreach (Renderer r in visible)
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : mf ? mf.sharedMesh : null;
            if (!m)
                continue;
            for (int j = 0; j < m.subMeshCount; j++)
                if (m.GetTopology(j) == MeshTopology.Triangles)
                    count += m.GetIndexCount(j) / 3;
        }
        log.WriteLine($"BUDGET {group.name} enabled {visible.Length} triangles {count}");
    }
    static void Checks()
    {
        Budget(root);
        MeshCollider[] hulls =
            bp.GetComponentsInChildren<MeshCollider>().Where(m => m.transform.parent == bp && m.convex).ToArray();
        if (hulls.Any(c => !c.sharedMesh || c.sharedMesh.vertexCount == 0))
            throw new Exception("missing hull");
        log.WriteLine($"Loaded convex hulls {hulls.Length} material {basalt.name}");
        foreach (string part in new[] { "Ascent", "Table", "WestSpur", "Shore" })
            log.WriteLine($"Bounds {part} {bp.Find(part).GetComponent<MeshFilter>().sharedMesh.bounds}");
        foreach (Transform child in bp)
            if (child.name.Contains("AshlandsTree"))
                log.WriteLine($"Tree {B(child.gameObject)}");
        GameObject fort = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/world/Locations/Ashlands/CharredFortress.prefab"));
        Budget(fort.transform);
        U.DestroyImmediate(fort);
        InitWalk();
        Physics.SyncTransforms();
        Vector3 oldTrap = V(-.6f, 11.94f, -15.45f);
        log.WriteLine(
            $"Former trap occupied by solid {Physics.CheckCapsule(oldTrap+Vector3.up*radius,oldTrap+Vector3.up*(height-radius),radius,walkMask,ignore)}");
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
                {
                    if (holes++ < 6)
                        log.WriteLine($"floor miss {i} {j} {h.point} {h.collider?.name}");
                }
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
                float a = First + i * (Last - First) / 400;
                Vector3 p = Route(a, .1f * j);
                n++;
                // Sweep the rounded base of the player onto both triangles at each seam.
                Vector3 from = p + Vector3.up * (radius + .6f);
                bool floor = Physics.SphereCast(from, radius, Vector3.down, out RaycastHit h, 1.2f, walkMask, ignore);
                Vector3 bottom = from - Vector3.up * h.distance + Vector3.up * .006f;
                if (!floor || (h.collider.name != "Ascent" && !(a < 1 && p.y == 0 && h.collider.name == "Shore")) ||
                    h.normal.y < .788f ||
                    Physics.CheckCapsule(bottom, bottom + Vector3.up * (height - 2 * radius), radius, walkMask, ignore))
                {
                    if (blocked++ < 28)
                        log.WriteLine($"obstruction {p} {h.point} {h.collider?.name} normal {h.normal.y}");
                }
            }
        log.WriteLine($"2 m corridor {n} blocked {blocked}");
        // Model the terrain at the lava datum only to distinguish an open drop from an enclosed pit.
        GameObject datum = GameObject.CreatePrimitive(PrimitiveType.Cube);
        datum.name = "Outside";
        datum.transform.localScale = V(60, 1, 60);
        datum.transform.position = Vector3.down * .51f;
        Scan("site", .15f);
        U.DestroyImmediate(datum);
    }
}
