using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using V = UnityEngine.Vector3;
using U = UnityEngine.Object;

// CAVE_OUT points at a directory named for the cave, e.g. wraith-1.
// Each numbered text file is a complete layout. A stop file ends an interactive review.
public static partial class Astra
{
    static string id;
    static float z0;
    static V camera, aim;
    static float angle;
    static bool swamp;
    static float WalkHeight(Transform loc, GameObject ground, float z)
    {
        float y = GroundY(ground, 0, z);
        foreach (RaycastHit h in Physics.RaycastAll(loc.TransformPoint(new V(0, y + .32f, z)), V.down, .35f, -1,
                                                    QueryTriggerInteraction.Ignore))
            y = Mathf.Max(y, loc.InverseTransformPoint(h.point).y);
        return y;
    }
    static void Build(string file)
    {
        string src = caves[id][0];
        if (id == "wraith" || id == "cores")
            src = Variant(id).Replace("Astra229", "Fix47");
        GameObject g = PrefabUtility.LoadPrefabContents(src);
        root = g.transform;
        if (!root.Find("Exterior/Gateway") || !root.Find("Interior"))
            throw new Exception(src);
        Clear(root);
        z0 = Gate().z;
        // Extend only the outside portal surface below the sill. Keep the trigger unchanged.
        Transform face = ex.Find("Gateway/Cube");
        BoxCollider solid = face.GetComponent<BoxCollider>();
        V worldCenter = face.TransformPoint(solid.center);
        V size = V.Scale(face.localScale, solid.size);
        face.localScale += id == "spring" ? new V(.91f, 1.14f, 0) : new V(0, .4f, 0);
        face.localPosition += id == "spring" ? new V(.27f, .17f, -.29f) : new V(0, -.2f, 0);
        solid.center = face.InverseTransformPoint(worldCenter);
        solid.size = new V(size.x / face.localScale.x, size.y / face.localScale.y, size.z / face.localScale.z);
        int order = 0;
        foreach (string row in File.ReadLines(file))
        {
            string[] a = row.Split(' ');
            string n = a[0];
            float[] p = a.Skip(1).Select(float.Parse).Concat(new float[10]).ToArray();
            if (n == "camera")
            {
                camera = new V(p[0], p[1], z0 + p[2]);
                aim = new V(p[3], p[4], z0 + p[5]);
                angle = p[6];
            }
            else if (n == "ground")
            {
                Terrain("Ground" + order, p[0], 0, z0 + p[1], p[4] > 0, p[4], p[3] > 0, p[3], p[5], p[2], p[6] > 0,
                        0, p[6], order++, p[7] > 0);
            }
            else if (a.Length == 10)
            {
                Sized(n, p[0], p[1], z0 + p[2], p[3], p[4], p[5], p[6], p[7], p[8]);
            }
            else
                Mock(n, p[0], p[1], z0 + p[2], p[3], p[4], p[5]);
        }
        if (!PrefabUtility.SaveAsPrefabAsset(g, Variant(id)))
            throw new Exception("save");
        PrefabUtility.UnloadPrefabContents(g);
    }
    static void Measure(GameObject ground)
    {
        Physics.SyncTransforms();
        foreach (Transform t in ex)
        {
            if (!t.name.StartsWith("JVLmock_"))
                continue;
            foreach (Light lamp in t.GetComponentsInChildren<Light>(true))
                if (lamp.renderMode == LightRenderMode.ForcePixel)
                    log.WriteLine("Important vanilla light " + t.name);
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) != reg[t.name.Substring(8)])
                throw new Exception("link " + t.name);
            if (t.name.Contains("RockDolmen"))
            {
                float y = -99;
                foreach (RaycastHit h in Physics.SphereCastAll(t.position + V.up * 50, 3, V.down, 200, -1,
                                                               QueryTriggerInteraction.Ignore))
                    if (!h.transform.IsChildOf(t))
                        y = Mathf.Max(y, h.point.y);
                log.WriteLine("cap y " + t.position.y + " support " + y);
                foreach (Transform o in ex)
                    if (o.name.Contains("Rock_7"))
                    {
                        float maxDepth = -99;
                        int bearing = 0;
                        Collider[] top = t.GetComponentsInChildren<Collider>();
                        Collider[] bottom = o.GetComponentsInChildren<Collider>();
                        for (int i = -80; i <= 80; i++)
                            for (int j = -50; j <= 80; j++)
                            {
                                V p = root.TransformPoint(new V(i * .05f, 0, j * .05f));
                                float lo = 99, hi = -99;
                                foreach (Collider b in top)
                                    if (b.Raycast(new Ray(p - V.up * 5, V.up), out RaycastHit u, 15))
                                        lo = Mathf.Min(lo, u.point.y);
                                foreach (Collider b in bottom)
                                    if (b.Raycast(new Ray(p + V.up * 8, V.down), out RaycastHit v, 15))
                                        hi = Mathf.Max(hi, v.point.y);
                                maxDepth = Mathf.Max(maxDepth, hi - lo);
                                if (hi >= lo)
                                    bearing++;
                            }
                        log.WriteLine("bearing " + o.localPosition + " overlap area " + bearing * .0025f +
                                      " depth " + maxDepth);
                    }
            }
            if (t.name.Contains("Pickable") || t.name.Contains("Bush") || t.name.Contains("shrub") ||
                t.name.Contains("Beech"))
                log.WriteLine(t.name + " ground " + GroundY(ground, t.localPosition.x, t.localPosition.z));
        }
        if (id == "wraith")
            foreach (float z in new[] { -.7f, 0, .7f })
            {
                float last = 0, max = 0;
                for (float x = 9; x > 2; x -= .1f)
                {
                    if (Physics.Raycast(root.TransformPoint(new V(x, 8, z0 + z)), V.down, out RaycastHit h, 20, -1,
                                        QueryTriggerInteraction.Ignore))
                    {
                        float y = h.point.y;
                        if (x < 8.99f)
                            max = Mathf.Max(max, y - last);
                        last = y;
                    }
                }
                log.WriteLine("bank step " + z + " " + max);
            }
    }
    public static void Recheck()
    {
        D = Environment.GetEnvironmentVariable("CAVE_OUT");
        using (log = new StreamWriter(D + "validation.txt"))
        {
            reg = AssetDatabase.GetAllAssetPaths()
                      .Where(p => p.EndsWith(".prefab"))
                      .GroupBy(p => Path.GetFileNameWithoutExtension(p))
                      .ToDictionary(g => g.Key, g => g.First());
            foreach (string key in caves.Keys)
            {
                id = key;
                swamp = caves[id][2] == "swamp";
                foreach (bool fall in new[] { false, true })
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    root = ((GameObject)PrefabUtility.InstantiatePrefab(
                                AssetDatabase.LoadAssetAtPath<GameObject>(Variant(id))))
                               .transform;
                    root.Find("Interior").gameObject.SetActive(false);
                    ex = root.Find("Exterior");
                    z0 = Gate().z;
                    foreach (Transform t in ex)
                        if (t.name.StartsWith("JVLmock_"))
                        {
                            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                            if (Path.GetFileNameWithoutExtension(path) != t.name.Substring(8))
                                throw new Exception(path);
                            reg[t.name.Substring(8)] = path;
                        }
                    GameObject ground = Ground(root, (x, z) => fall ? -.1f * z : 0, Color.white, caves[id][2]);
                    Measure(ground);
                    Checks(root, ground, id + (fall ? " slope" : " flat"));
                }
            }
        }
    }
    public static void All()
    {
        string output = Environment.GetEnvironmentVariable("CAVE_OUT");
        foreach (string cave in new[] { "wraith", "iron", "cores", "spring" })
        {
            string dir = output + cave + "/";
            Directory.CreateDirectory(dir);
            File.Copy(output + cave + ".txt", dir + "1.txt", true);
            File.WriteAllText(dir + "stop", "");
            Environment.SetEnvironmentVariable("CAVE_OUT", dir);
            Run();
        }
        Environment.SetEnvironmentVariable("CAVE_OUT", output);
    }
    public static void Run()
    {
        string dir = Environment.GetEnvironmentVariable("CAVE_OUT");
        id = Path.GetFileName(dir.TrimEnd('/')).Split('-')[0];
        string biome = caves[id][2];
        swamp = biome == "swamp";
        reg = new Dictionary<string, string>();
        foreach (string l in File.ReadLines("Assets/StreamingAssets/SoftRef/manifest_extended")
                     .Select(s => s.Trim())
                     .Where(l => l.StartsWith("path in bundle: Assets/") && l.EndsWith(".prefab")))
        {
            string n = Path.GetFileNameWithoutExtension(l);
            if (!reg.ContainsKey(n))
                reg[n] = l.Substring(16);
        }
        if (!AssetDatabase.IsValidFolder("Assets/Astra229"))
            AssetDatabase.CreateFolder("Assets", "Astra229");
        for (int round = 1; round <= 12; round++)
        {
            string file = dir + round + ".txt";
            for (int i = 0; i < 240 && !File.Exists(file); i++)
            {
                if (File.Exists(dir + "stop"))
                    return;
                System.Threading.Thread.Sleep(1000);
            }
            if (!File.Exists(file))
                return;
            D = dir + round + "/";
            Directory.CreateDirectory(D);
            using (log = new StreamWriter(D + "check.txt"))
            {
                log.AutoFlush = true;
                Build(file);
                foreach (bool fall in new[] { false, true })
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    root = ((GameObject)PrefabUtility.InstantiatePrefab(
                                AssetDatabase.LoadAssetAtPath<GameObject>(Variant(id))))
                               .transform;
                    root.Find("Interior").gameObject.SetActive(false);
                    ex = root.Find("Exterior");
                    GameObject ground = Ground(root, (x, z) => fall ? -.1f * z : 0, Color.white, biome);
                    Measure(ground);
                    Checks(root, ground, fall ? "slope" : "flat");
                    Preview(ground, fall);
                }
            }
            File.WriteAllText(D + "done", "ok");
        }
    }
}
