using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using U = UnityEngine.Object;
public static partial class Fort259
{
    static Vector3[] PitProbes() => new[] { V(-4, 3.86f, -18), V(-12, 0, -10), V(-7, 0, 10), V(0, 0, 9), V(9, 0, 0) };
    static void PitTest(string label, bool scan)
    {
        log.WriteLine("TEST " + label);
        Transform[] flora =
            Pieces()
                .Where(t => t.GetComponent<TreeBase>() || t.name.Contains("Bush") || t.name.Contains("Pickable"))
                .ToArray();
        foreach (Transform t in flora)
            t.gameObject.SetActive(false);
        Physics.SyncTransforms();
        Support();
        foreach (Transform t in flora)
            t.gameObject.SetActive(true);
        Physics.SyncTransforms();
        foreach (Transform t in Pieces())
        {
            Vector3 p = t.position;
            if (t.GetComponent<CreatureSpawner>())
            {
                bool blocked = Physics.CheckCapsule(V(p.x, .81f, p.z), V(p.x, 2.2f, p.z), .8f, walkMask, ignore);
                log.WriteLine($"{t.name} {p} floor {Gy(p.x,p.z)} blocked {blocked}");
            }
            if (t.name.Contains("Pickable") || t.name.Contains("Treasure") || t.name.Contains("Bush") ||
                t.GetComponent<TreeBase>())
                if (!Physics.Raycast(p + Vector3.up * .12f, Vector3.down, out RaycastHit rest, .26f, walkMask,
                                     ignore) ||
                    rest.collider.transform.IsChildOf(t))
                    log.WriteLine("Check base " + t.name + " " + p);
        }
        foreach (float r in new[] { 5f, 9f })
        {
            Collider[] hit = Physics.OverlapCapsule(Vector3.zero, Vector3.up * 14, r, walkMask, ignore)
                                 .Where(c => c.gameObject != ground)
                                 .ToArray();
            log.WriteLine(
                $"Inside radius {r} {hit.Length} " +
                string.Join(" ", hit.Select(c => c.GetComponentInParent<ZNetView>()?.transform.position).Distinct()));
        }
        foreach (float x in new[] { -6.43f, -6, -5, -4, -3, -2, -1.57f })
            Line("stairs", x, new[] { V(x, 3.86f, -18.8f), V(x, 3.86f, -17), V(x, 0, -9), V(x, 0, -7) });
        Line("passage", 0, new[] { V(-7, 0, -8), V(-8, 0, -8.9f), V(-8, 0, -10), V(-13, 0, -10) });
        Line("loot", 0, new[] { V(-7, 0, -8), V(-6, 0, 0), V(-7, 0, 10), V(-1, 0, 9), V(5, 0, 5) });
        Vector3[] ring = Enumerable.Range(0, 361).Select(i => Quaternion.Euler(0, i, 0) * V(0, 0, 6.8f)).ToArray();
        Line("bank", 0, ring);
        Line("inlet", 0, new[] { V(10, 0, 0), V(5, 0, 0) });
        if (scan)
            Scan(label, .15f);
    }
    public static void VerifyPit()
    {
        Id = "MWL_BonePit1";
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "check.txt"))
        {
            log.AutoFlush = true;
            Pit();
            string path = Dir + "/" + Id + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            U.DestroyImmediate(root.gameObject);
            root = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)))
                       .transform;
            bp = root.Find("Blueprint");
            foreach (Transform t in Pieces())
            {
                GameObject a = Asset(t.name.Substring(8));
                if (t.localScale != a.transform.localScale ||
                    PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject) != a)
                    throw new Exception("source or size " + t.name);
            }
            foreach (string n in Pieces().Select(t => t.name.Substring(8)).Distinct())
                log.WriteLine(n + " " + Use(Asset(n)));
            int missing = root.GetComponentsInChildren<Transform>(true).Sum(
                t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int areas = root.GetComponentsInChildren<EffectArea>(true).Count(
                t => (new SerializedObject(t).FindProperty("m_type").intValue & 4) != 0);
            log.WriteLine($"AUDIT {Pieces().Length} missing {missing} player base {areas}");
            foreach (WearNTear w in root.GetComponentsInChildren<WearNTear>()
                         .Where(w => w.name.Contains("stone_"))
                         .GroupBy(w => w.name)
                         .Select(g => g.First()))
            {
                HitData hit = new HitData();
                hit.m_damage.m_pickaxe = 33;
                hit.ApplyResistance(w.m_damages, out HitData.DamageModifier modifier);
                log.WriteLine(
                    $"First pickaxe {w.name} {modifier} damage {hit.GetTotalDamage()} remaining {w.m_health-hit.GetTotalDamage()}");
            }
            InitWalk();
            for (int i = -1; i < 8; i++)
            {
                Water = i % 2 == 0 ? 0 : -.35f;
                Vector3 axis = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward * (i < 0 ? 0 : 5f / 40);
                Ground((x, z) => x * axis.x + z * axis.z,
                       i < 0        ? 0
                       : i % 2 == 0 ? .49f
                                    : -.49f,
                       i < 0        ? 0
                       : i % 3 == 0 ? .49f
                                    : -.49f);
                PitTest("s" + i, i < 0);
                if (i == 0 || i == 4)
                {
                    // Test falls on the same bank with a shallow shore. Deep water requires swimming.
                    Ground((x, z) => Mathf.Max(-.65f, x * axis.x + z * axis.z), .49f, i == 0 ? .49f : -.49f);
                    Scan("shore" + i, .15f);
                }
            }
            PrefabAsset();
        }
    }
    static void PrefabAsset()
    {
        AssetDatabase.ExportPackage(Dir + "/" + Id + ".prefab", D + Id + ".unitypackage", ExportPackageOptions.Default);
        Ship260.Build(Id, 20, 5);
        Water = -.08f;
        Ground((x, z) => -.58f + .24f * Mathf.PerlinNoise(x * .3f, z * .3f));
        Pictures("main");
        log.WriteLine("DONE");
    }
}
