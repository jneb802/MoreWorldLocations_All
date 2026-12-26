using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
// Build four individual Windows bundles from the reviewed variants.
// The sibling mats file lists the game material names that must become Jotunn references.
public static class AstraShip
{
    const string ship = "Assets/AstraShip/";
    public static void BridgeAndBuild()
    {
        Astra.Run();
        Run();
    }
    public static void RenderAndBuild()
    {
        Astra.All();
        Run();
    }
    public static void Run()
    {
        Astra.Recheck();
        string d = Environment.GetEnvironmentVariable("CAVE_OUT");
        HashSet<string> mats = new HashSet<string>(File.ReadAllLines(d + "/../mats"));
        Directory.CreateDirectory(d + "/bundles");
        if (!AssetDatabase.IsValidFolder("Assets/AstraShip"))
            AssetDatabase.CreateFolder("Assets", "AstraShip");
        using (StreamWriter log = new StreamWriter(d + "/audit.txt"))
        {
            foreach ((string, string, string)cv in new[] { ("MWL_StagSpring1", "stagspring-2", "Meadows/"),
                                                           ("MWL_CoreChamber1", "threecores-1", "Blackforest/"),
                                                           ("MWL_IronmouthCrypt1", "ironmouth-2", "Swamp/"),
                                                           ("MWL_WraithCrossing1", "wraith-2", "Swamp/") })
            {
                string n = cv.Item1;
                string src = "Assets/Astra229/" + n + "__" + cv.Item2 + ".prefab";
                string address = "Assets/WarpProjects/More World Locations/" + cv.Item3 + n + ".prefab";
                GameObject g = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(src));
                g.name = n;
                Location l = g.GetComponent<Location>();
                l.m_interiorPrefab = null;
                if (n.Contains("Core"))
                    l.m_interiorRadius = 29;
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                {
                    if (!t || !t.name.StartsWith("JVLmock_"))
                        continue;
                    GameObject e = new GameObject(t.name);
                    e.transform.SetParent(t.parent, false);
                    e.transform.localPosition = t.localPosition;
                    e.transform.localRotation = t.localRotation;
                    e.transform.localScale = t.localScale;
                    e.transform.SetSiblingIndex(t.GetSiblingIndex());
                    e.SetActive(t.gameObject.activeSelf);
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                }
                foreach (Transform rock in g.GetComponentsInChildren<Transform>(true).Where(
                             t => t.name.StartsWith("Static ")))
                {
                    foreach (Component c in rock.GetComponentsInChildren<Component>(true))
                        if (c && c.GetType().Name == "MaterialVariationWorld")
                            UnityEngine.Object.DestroyImmediate(c);
                }
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] a = r.sharedMaterials;
                    for (int i = 0; i < a.Length; i++)
                    {
                        Material m = a[i];
                        if (!m || m.name.StartsWith("JVLmock_"))
                            continue;
                        if (!mats.Contains(m.name))
                        {
                            throw new Exception("Unknown material " + m.name + " " +
                                                AssetDatabase.GetAssetPath(m));
                        }
                        string path = ship + "JVLmock_" + m.name + ".mat";
                        Material mock = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!mock)
                        {
                            mock = new Material(AssetDatabase.LoadAssetAtPath<Material>(
                                "Assets/GameElements/InteriorStuff/JVLmock_exirt_portal.mat"));
                            AssetDatabase.CreateAsset(mock, path);
                        }
                        a[i] = mock;
                    }
                    r.sharedMaterials = a;
                }
                string p = ship + n + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(g, p);
                UnityEngine.Object.DestroyImmediate(g);
                AssetDatabase.SaveAssets();
                GameObject saved = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                Dictionary<string, int> scripts = new Dictionary<string, int>();
                int net = 0, wear = 0, missing = 0;
                foreach (Transform t in saved.GetComponentsInChildren<Transform>(true))
                {
                    GameObject o = t.gameObject;
                    if (o.GetComponents<Component>().Any(x => !x))
                    {
                        missing++;
                        log.WriteLine("MISSING SCRIPT " + o.name);
                    }
                    if (LayerMask.LayerToName(o.layer) == "" ||
                        !UnityEditorInternal.InternalEditorUtility.tags.Contains(o.tag))
                        log.WriteLine("INVALID " + o.name + " " + o.tag + " " + o.layer);
                    foreach (MonoBehaviour mb in o.GetComponents<MonoBehaviour>())
                    {
                        if (!mb)
                            continue;
                        string k = mb.GetType().Name;
                        scripts[k] = scripts.ContainsKey(k) ? scripts[k] + 1 : 1;
                        if (k == "ZNetView")
                        {
                            net++;
                            log.WriteLine("OWN NETWORK OBJECT " + o.name);
                        }
                        if (k == "WearNTear")
                        {
                            wear++;
                            log.WriteLine("OWN WEARNTEAR " + o.name);
                        }
                    }
                }
                Transform ex = saved.transform.Find("Exterior");
                log.WriteLine(
                    "EXTERIOR " + n + " " +
                    string.Join(", ", ex.Cast<Transform>()
                                          .GroupBy(t => t.name)
                                          .OrderBy(x => x.Key)
                                          .Select(x => x.Key.Replace("JVLmock_", "") + " x" + x.Count())));
                foreach (Transform t in ex.Cast<Transform>()
                             .Where(t => t.name.StartsWith("JVLmock_") &&
                                         (t.localScale - Vector3.one).magnitude > 1e-4f)
                             .GroupBy(t => t.name)
                             .Select(x => x.First()))
                    log.WriteLine("SCALED MOCK " + n + " " + t.name + " " + t.localScale.ToString("F2") +
                                  " (and others of this name)");
                log.WriteLine("SCRIPTS " + n + " " +
                              string.Join(" ", scripts.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value)));
                log.WriteLine(
                    "SUMMARY " + n + " own network objects " + net + " own WearNTear " + wear +
                    " missing scripts " + missing + " mock names " +
                    saved.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("JVLmock_")));
                if (net + wear + missing != 0)
                    throw new Exception("Unexpected components in " + n);
                string b = n.ToLowerInvariant();
                AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
                    d + "/bundles",
                    new[] { new AssetBundleBuild { assetBundleName = b, assetNames = new[] { p },
                                                   addressableNames = new[] { address } } },
                    BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows);
                if (!manifest)
                    throw new Exception(n);
                log.WriteLine(n + " dependencies " + manifest.GetAllDependencies(b).Length);
                log.Flush();
            }
        }
    }
}
