using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
// The Sap Cleft (#256). Run in the linear preview clone with Ore47Game.cs.
// Set SAP_OUT to a directory ending in /. Blocks renders the comparison.
// Run exports one outside prefab, reloads it for validation and renders both terrain cases.
public static partial class Sap256
{
    const string Id = "MWL_SapCleft1", Dir = "Assets/WarpProjects/More World Locations/Mistlands";
    static string D;
    static StreamWriter log;
    static Dictionary<string, string> reg;
    static Transform root, bp;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static GameObject Asset(string n)
    {
        string p;
        if (!reg.TryGetValue(n, out p))
            throw new Exception("not in the game list: " + n);
        GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
        if (!g)
            throw new Exception("not in this project: " + p);
        return g;
    }
    static bool Sync(GameObject a)
    {
        Component z = a.GetComponent("ZNetView");
        return z && new SerializedObject(z).FindProperty("m_syncInitialScale").boolValue;
    }
    static Bounds B(GameObject g)
    {
        HashSet<Renderer> skip = new HashSet<Renderer>();
        foreach (LODGroup l in g.GetComponentsInChildren<LODGroup>())
        {
            LOD[] s = l.GetLODs();
            for (int i = 1; i < s.Length; i++)
                foreach (Renderer r in s[i].renderers)
                    if (r && !s[0].renderers.Contains(r))
                        skip.Add(r);
        }
        Renderer[] q = g.GetComponentsInChildren<Renderer>()
                           .Where(r => r.enabled && !(r is ParticleSystemRenderer) && !skip.Contains(r))
                           .ToArray();
        if (q.Length == 0)
            return new Bounds(g.transform.position, Vector3.zero);
        Bounds b = q[0].bounds;
        foreach (Renderer r in q)
            b.Encapsulate(r.bounds);
        return b;
    }
    // piece with its pivot at x y z. Only natural objects that save their size may have k!=1
    static GameObject P(string n, float x, float y, float z, float yaw = 0, float pitch = 0, float roll = 0,
                        float k = 1, Transform parent = null)
    {
        GameObject a = Asset(n);
        if (k != 1 && !Sync(a))
            throw new Exception("the game does not save a changed size: " + n);
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(a, parent ? parent : bp);
        g.name = "JVLmock_" + n;
        g.transform.localPosition = V(x, y, z);
        g.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        g.transform.localScale = a.transform.localScale * k;
        return g;
    }
    // stair with its low end at height y; the surface rises towards dir (0 +z, 90 +x, 180 -z, 270 -x)
    static readonly Dictionary<string, float> up = new Dictionary<string, float>();
    static GameObject Stair(string n, float x, float y, float z, float dir)
    {
        float own;
        if (!up.TryGetValue(n, out own))
        {
            GameObject t = U.Instantiate(Asset(n), V(500, 0, 500), Quaternion.identity);
            Physics.SyncTransforms();
            float best = -9;
            own = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 o = Quaternion.Euler(0, 90 * i, 0) * V(0, 0, .75f) + V(500, 9, 500);
                RaycastHit h;
                if (Physics.Raycast(o, Vector3.down, out h, 20) && h.point.y > best)
                {
                    best = h.point.y;
                    own = 90 * i;
                }
            }
            up[n] = own;
            U.DestroyImmediate(t);
            log.WriteLine(n + " rises towards " + own);
        }
        return P(n, x, y, z, dir - own);
    }
    static int nt;
    static TerrainModifier T(float x, float y, float z, int order)
    {
        GameObject g = new GameObject(Id + "_Terrain" + (++nt));
        g.transform.SetParent(root, false);
        g.transform.localPosition = V(x, y, z);
        TerrainModifier m = g.AddComponent<TerrainModifier>();
        m.m_sortOrder = order;
        m.m_level = m.m_smooth = m.m_paintCleared = false;
        m.m_square = true;
        return m;
    }
    static void Load()
    {
        D = Environment.GetEnvironmentVariable("SAP_OUT");
        reg = new Dictionary<string, string>();
        foreach (string a in File.ReadAllText("Assets/StreamingAssets/SoftRef/manifest_extended")
                     .Split('\n')
                     .Select(q => q.Trim())
                     .Where(q => q.StartsWith("path in bundle: Assets/") && q.EndsWith(".prefab"))
                     .Select(q => q.Substring(16)))
        {
            string n = Path.GetFileNameWithoutExtension(a);
            if (!reg.ContainsKey(n))
                reg[n] = a;
        }
    }
    static void Bridge(float k, float h)
    {
        GameObject r = P("YggdrasilRoot", -k, 12 + h * .55f, 2, 180);
        if (!Sync(r))
            throw new Exception();
        r.transform.localScale = V(k, h, .56f);
        Physics.SyncTransforms();
        Collider c = r.GetComponentInChildren<MeshCollider>();
        log.WriteLine("root " + c.bounds);
        for (int x = -8; x <= 8; x++)
        {
            RaycastHit best = default;
            for (float z = 0; z < 6; z += .05f)
                if (c.Raycast(new Ray(V(x, 20, z), Vector3.down), out RaycastHit hit, 20) &&
                    hit.point.y > best.point.y)
                    best = hit;
            Vector3 p = best.point + Vector3.up * .08f;
            bool connected = Physics.OverlapSphere(p, .2f).Any(o => o.GetComponentInParent<ResourceRoot>());
            log.WriteLine(
                $"sap {best.point} slope {Vector3.Angle(best.normal,Vector3.up):F1} connected {connected}");
        }
    }
    static void Start()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        log = new StreamWriter(D + "check.txt", true) { AutoFlush = true };
    }
    public static void Study()
    {
        Start();
        bp = new GameObject("Study").transform;
        Bridge(.75f, .48f);
        foreach (string n in new[] { "TreasureChest_dvergrtower", "blackmarble_arch", "wood_floor",
                                     "wood_stair", "dvergrprops_lantern_standing", "YggaShoot2",
                                     "rock_mistlands1" })
        {
            GameObject g = P(n, 0, 0, 0);
            Physics.SyncTransforms();
            log.WriteLine(n + " " + B(g) + " " + Use(g));
            foreach (Collider c in g.GetComponentsInChildren<Collider>().Take(5))
                log.WriteLine("coll " + c.bounds.min + " " + c.bounds.max);
            if (n == "rock_mistlands1")
                foreach (Vector3 v in g.GetComponentInChildren<MeshCollider>()
                             .sharedMesh.vertices.Distinct()
                             .Take(80))
                    log.WriteLine("rock " + v);
            U.DestroyImmediate(g);
        }
        log.Close();
    }
    static void Stone(string name, float x, float y, float z, float w, float h, float d, float yaw = 0,
                      float lean = 0)
    {
        GameObject g = P(name, x, y, z);
        if (!Sync(g))
            throw new Exception();
        g.transform.localScale = V(w, h, d);
        g.transform.rotation = Quaternion.Euler(0, 0, lean) * Quaternion.Euler(0, yaw, 0);
    }
    static void Build(int version)
    {
        root = new GameObject(Id).transform;
        bp = new GameObject("Blueprint").transform;
        bp.SetParent(root, false);
        Component src =
            AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/MWL_MistHut1.prefab").GetComponent("Location");
        Location l = root.gameObject.AddComponent<Location>();
        EditorUtility.CopySerialized(src, l);
        l.m_exteriorRadius = 30;
        l.m_clearArea = true;
        l.m_hasInterior = false;
        l.m_noBuild = false;
        l.m_discoverLabel = "";
        l.m_enemyMinLevelOverride = -1;
        l.m_enemyMaxLevelOverride = -1;
        nt = 0;
        TerrainModifier valley = T(0, -1, 0, 1);
        valley.m_square = false;
        valley.m_smooth = true;
        valley.m_smoothRadius = 29;
        valley.m_smoothPower = 1.5f;
        TerrainModifier foot = T(-17, 0, 5, 2);
        foot.m_level = foot.m_smooth = true;
        foot.m_levelRadius = 2;
        foot.m_smoothRadius = 11;
        foot.m_smoothPower = 2;
        Bridge(version == 2 ? .88f : .75f, version == 3 ? .355f : .48f);
        const string ridge = "rock_mistlands1", peak = "rock_mistlands2", cliff = "cliff_mistlands2";
        if (version == 1)
        {
            Stone(cliff, -14, 7, 0, .55f, .48f, .58f);
            Stone(cliff, 12, 6, 2, .5f, .5f, .4f, 180);
        }
        else
        {
            Stone(ridge, -12, 8.2f, 1, 2.1f, 5, 1.6f, 180);
            Stone(peak, -15.6f, 3, -1.5f, 3.6f, 7, 3.6f, 35, -4);
            Stone(peak, -13, 1, -4, 3, 3.5f, 3, 80);
            if (version == 2)
                Stone(peak, 13, 1, 2, 6, 4, 6, 20, -9);
            else
            {
                Stone(cliff, 11.5f, 7.55f, 2, .52f, .48f, .58f);
                Stone(cliff, 12.5f, 7.55f, 2, .52f, .48f, .58f, 180);
            }
        }
        for (int x = -13; x <= -9; x += 2)
            for (int z = -1; z <= 3; z += 2)
                P("wood_floor", x, 12, z);
        for (int x = 9; x <= 15; x += 2)
            for (int z = -1; z <= 5; z += 2)
                P("blackmarble_floor", x, 11.5f, z);
    }
    public static void Blocks()
    {
        Study();
        Start();
        for (int i = 1; i <= 3; i++)
        {
            Build(i);
            Ground((x, z) => 0);
            Pictures("mass" + i);
            U.DestroyImmediate(root.gameObject);
        }
        log.Close();
    }
}
