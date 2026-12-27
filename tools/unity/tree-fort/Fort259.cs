using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Fort259
{
    static string Id = "MWL_TreeFort1";
    static bool Bone => Ships || Hall || Id == "MWL_BonePit1";
    const string Dir = "Assets/WarpProjects/More World Locations/Swamp";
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
        D = Environment.GetEnvironmentVariable("FORT_OUT");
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
}
