using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using U = UnityEngine.Object;
public static partial class Sap256
{
    static void Audit()
    {
        Location location = root.GetComponent<Location>();
        if (location.m_hasInterior || !string.IsNullOrEmpty(location.m_discoverLabel))
            throw new Exception("incorrect location flags");
        foreach (string n in new[] { "cliff_mistlands1", "cliff_mistlands2", "rock_mistlands1",
                                     "rock_mistlands2" })
        {
            GameObject g = U.Instantiate(Asset(n), Vector3.zero, Quaternion.identity);
            MeshFilter mesh = g.GetComponentInChildren<MeshFilter>();
            Bounds bounds =
                new Bounds(mesh.transform.TransformPoint(mesh.sharedMesh.vertices[0]), Vector3.zero);
            foreach (Vector3 v in mesh.sharedMesh.vertices)
                bounds.Encapsulate(mesh.transform.TransformPoint(v));
            log.WriteLine($"VERTICES {n} {bounds.size:F3}");
            U.DestroyImmediate(g);
        }
        int count = 0;
        foreach (Transform t in Pieces())
        {
            GameObject source = Asset(t.name.Substring(8));
            if (PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) != source &&
                PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject) != source)
                log.WriteLine("reference mismatch " + t.name);
            if (t.localScale != source.transform.localScale &&
                (!Sync(source) ||
                 !(t.name.Contains("mistlands") || t.name.Contains("Ygg") || t.name.Contains("Birch"))))
                throw new Exception("scale " + t.name);
            if (!t.GetComponent<ZNetView>())
                log.WriteLine("no ZNetView " + t.name);
            if (!t.GetComponent<ResourceRoot>() && !t.GetComponent<WearNTear>() &&
                !t.GetComponent<Destructible>() && !t.GetComponent<TreeBase>() &&
                !t.GetComponent<CreatureSpawner>())
                log.WriteLine("check damage " + t.name);
            count++;
        }
        int missing = root.GetComponentsInChildren<Transform>(true).Sum(
            t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        log.WriteLine($"AUDIT {count} mocks, missing scripts {missing}, direct children {bp.childCount}");
    }

    // Test the underside of each tile against actual cliff colliders and ground.
    static void Bearing()
    {
        MeshCollider[] rocks = Pieces()
                                   .Where(t => t.name.Contains("cliff_mistlands"))
                                   .Select(t => t.GetComponentInChildren<MeshCollider>())
                                   .ToArray();
        foreach (Transform tile in Pieces().Where(t => t.name == "JVLmock_blackmarble_floor"))
        {
            int rock = 0, earth = 0;
            for (int i = -9; i <= 9; i++)
                for (int j = -9; j <= 9; j++)
                {
                    Vector3 p = tile.position + V(i * .1f, 1, j * .1f);
                    if (rocks.Any(c => c.Raycast(new Ray(p, Vector3.down), out RaycastHit h, 1.51f)))
                        rock++;
                    if (Gy(p.x, p.z) >= 11)
                        earth++;
                }
            log.WriteLine($"bearing {tile.position} rock {rock} ground {earth} of 361");
        }
    }
    static void Slopes()
    {
        for (int i = -1; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            Ground((x, z) => i < 0 ? 0 : .26795f * (x * Mathf.Cos(a) + z * Mathf.Sin(a)), .37f, -.41f);
            int misses = 0;
            float low = 99, high = -99, grade = 0;
            foreach (Transform t in Pieces().Where(t => t.name.Contains("mistlands")))
            {
                MeshCollider c = t.GetComponentInChildren<MeshCollider>();
                float depth = -99;
                foreach (Vector3 v in c.sharedMesh.vertices)
                {
                    Vector3 p = c.transform.TransformPoint(v);
                    depth = Mathf.Max(depth, Gy(p.x, p.z) - p.y);
                }
                if (depth < 0)
                {
                    log.WriteLine("open foot " + t.position + " by " + (-depth));
                    misses++;
                }
            }
            for (float z = -28; z <= 28; z += .25f)
            {
                float g = Gy(0, z);
                low = Mathf.Min(low, g);
                high = Mathf.Max(high, g);
                grade = Mathf.Max(grade, Mathf.Abs(g - Gy(0, z - .25f)) * 4);
            }
            log.WriteLine(
                $"plane {i} unburied {misses} valley range {low:F2}..{high:F2} max grade {Mathf.Atan(grade)*Mathf.Rad2Deg:F1}");
            Support();
            Lane(true, 0);
        }
        Ground((x, z) => 0);
    }
    // Validation only. This does not modify or export the saved location.
    public static void Verify()
    {
        Start();
        string path = Dir + "/" + Id + ".prefab";
        root = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)))
                   .transform;
        bp = root.Find("Blueprint");
        Audit();
        InitWalk();
        Ground((x, z) => 0);
        Approach(true);
        Scan("local", .12f, true);
        Scan("local15", .15f, true);
        log.WriteLine("DONE");
        log.Close();
    }
    public static void Run()
    {
        Start();
        Build(3);
        Finish();
        string path = Dir + "/" + Id + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
        U.DestroyImmediate(root.gameObject);
        root = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)))
                   .transform;
        bp = root.Find("Blueprint");
        AssetDatabase.ExportPackage(path, D + Id + ".unitypackage", ExportPackageOptions.Default);
        Audit();
        Extractor();
        Checks();
        InitWalk();
        Slopes();
        Bearing();
        foreach (float z in new[] { -.4f, -.2f, 0, .2f, .4f })
            Lane(false, z);
        Approach(true);

        Scan("flat12", .12f, true);
        Scan("flat15", .15f, true);
        Pictures("cleft");
        Ground((x, z) => z * .176327f);
        Support();
        Lane(true, 0);
        Scan("slope10", .15f, true);
        Pictures("slope");
        log.WriteLine("DONE");
        log.Close();
    }
}
