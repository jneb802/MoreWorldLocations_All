using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System;
using U = UnityEngine.Object;
public static partial class Fort259
{
    static void Test(string label, bool grid)
    {
        Transform[] trees = Pieces().Where(t => t.GetComponent<TreeBase>()).ToArray();
        foreach (Transform t in trees)
            t.gameObject.SetActive(false);
        Physics.SyncTransforms();
        Support();
        foreach (Transform t in Pieces())
        {
            Vector3 p = t.position;
            if ((t.GetComponent<TreeBase>() || t.name.EndsWith("wood_pole_log_4") && p.y == 2) &&
                Mathf.Abs(Gy(p.x, p.z)) > .02f)
                log.WriteLine($"foot {t.name} {p} ground {Gy(p.x,p.z):F3}");
        }
        foreach (Transform t in trees)
            t.gameObject.SetActive(true);
        Physics.SyncTransforms();
        foreach (CreatureSpawner s in bp.GetComponentsInChildren<CreatureSpawner>())
        {
            Vector3 p = s.transform.position;
            if (!Physics.Raycast(p + Vector3.up, Vector3.down, out RaycastHit hit, 1000, walkMask, ignore))
                throw new Exception("no floor");
            bool blocked = Physics.CheckCapsule(hit.point + Vector3.up * .81f, hit.point + Vector3.up * 2.2f, .8f,
                                                walkMask, ignore);
            log.WriteLine($"{label} {s.name} at {p} floor {hit.point.y:F2} {hit.collider.name} blocked {blocked}");
        }
        int wet = 0, blockedBank = 0;
        Collider[] inPit = Physics.OverlapCapsule(V(9.5f, 0, 12.5f), V(9.5f, 14, 12.5f), 5, walkMask, ignore)
                               .Where(c => c.gameObject != ground)
                               .ToArray();
        log.WriteLine($"Dig obstructions {inPit.Length}");
        for (int a = 0; a < 360; a++)
            for (int r = 0; r <= 16; r++)
            {
                Vector3 q = V(9.5f, 0, 12.5f) + Quaternion.Euler(0, a, 0) * V(0, 0, .5f * r);
                q.y = Gy(q.x, q.z);
                if (q.y <= Water)
                    wet++;
                if (r >= 9 && r < 16 &&
                    Physics.CheckCapsule(q + Vector3.up * .5f, q + Vector3.up * 1.4f, .49f, walkMask, ignore))
                    blockedBank++;
            }
        log.WriteLine($"{label} wet {wet} blocked bank {blockedBank}");
        if (grid)
        {
            Routes();
            Scan(label, .15f);
            if (label == "s0-0")
                Scan("fine", .12f);
        }
    }
    public static void Check()
    {
        Export(false);
    }
    public static void Run()
    {
        Export(true);
    }
    static void Export(bool pictures)
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "check.txt"))
        {
            log.AutoFlush = true;

            string path = Dir + "/" + Id + ".prefab";
            if (pictures)
            {
                Site();
                Build();
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
                U.DestroyImmediate(root.gameObject);
            }
            root = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)))
                       .transform;
            bp = root.Find("Blueprint");
            if (pictures)
                AssetDatabase.ExportPackage(path, D + Id + ".unitypackage", ExportPackageOptions.Default);
            foreach (Transform t in Pieces())
            {
                GameObject a = Asset(t.name.Substring(8));
                if (t.localScale != a.transform.localScale ||
                    PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject) != a)
                    log.WriteLine("source or size mismatch " + t.name);
            }
            int missing = root.GetComponentsInChildren<Transform>(true).Sum(
                t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int areas = root.GetComponentsInChildren<EffectArea>(true).Count(
                t => (new SerializedObject(t).FindProperty("m_type").intValue & 4) != 0);
            log.WriteLine($"AUDIT {Pieces().Length} missing {missing} player base {areas}");
            InitWalk();
            foreach (Transform t in Pieces().Where(t => t.GetComponent<TreeBase>()))
            {
                Collider tree = t.GetComponentInChildren<Collider>();
                foreach (Transform deck in Pieces().Where(d => d.name.Contains("wood_floor")))
                {
                    if (Physics.OverlapBox(deck.position, deck.name.EndsWith("1x1") ? V(.5f, .1f, .5f) : V(1, .1f, 1))
                            .Contains(tree))
                        log.WriteLine($"TRUNK {t.position} contacts deck {deck.position}");
                }
            }
            foreach (int slope in new[] { 0, 5, 10 })
                for (int i = 0; i < (slope == 0 ? 1 : 8); i++)
                {
                    Vector3 axis = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward * Mathf.Tan(slope * Mathf.Deg2Rad);
                    Ground((x, z) => x * axis.x + z * axis.z);
                    Test($"s{slope}-{i}", i == 0);
                }
            Ground((x, z) => -.58f + .24f * Mathf.PerlinNoise(x * .3f, z * .3f));
            if (pictures)
            {
                Pictures("fort");
                Ship260.Run();
            }
            log.WriteLine("DONE");
        }
    }
}
