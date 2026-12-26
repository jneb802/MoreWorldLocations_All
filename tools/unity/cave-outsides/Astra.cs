using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static partial class Astra
{
    public static string D;
    public static StreamWriter log;
    public static Dictionary<string, string> reg;
    public static Transform ex, root;
    static readonly Dictionary<string, string[]> caves = new Dictionary<string, string[]> {
        { "iron",
          new[] { "Assets/WarpProjects/More World Locations/Swamp/MWL_IronmouthCrypt1/MWL_IronmouthCrypt1.prefab",
                  "ironmouth-2", "swamp" } },
        { "cores", new[] { "Assets/MWL_CoreChamber1/MWL_CoreChamber1.prefab", "threecores-1", "forest" } },
        { "wraith", new[] { "Assets/MWL_WraithCrossing1/MWL_WraithCrossing1.prefab", "wraith-2", "swamp" } },
        { "spring", new[] { "Assets/MWL_StagSpring1/MWL_StagSpring1.prefab", "stagspring-2", "meadows" } }
    };
    public static string Variant(string id)
    {
        return "Assets/Astra229/" + Path.GetFileNameWithoutExtension(caves[id][0]) + "__" + caves[id][1] +
               ".prefab";
    }
    public static GameObject Mock(string n, float x, float y, float z, float yaw = 0, float pitch = 0,
                                  float roll = 0, float k = 1)
    {
        GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(reg[n]);
        if (!src)
            throw new Exception("prefab " + n);
        bool net = src.GetComponent("ZNetView");
        if (net && k != 1)
            throw new Exception("network piece must keep its size: " + n);
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(src, ex);
        g.name = "JVLmock_" + n;
        g.transform.localPosition = new Vector3(x, y, z);
        g.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        g.transform.localScale = src.transform.localScale * k;
        return g;
    }
    // vanilla rocks that keep a changed size in the save (ZNetView.m_syncInitialScale on, as the vanilla dolmens
    // use them); size in absolute scale
    public static GameObject Sized(string n, float x, float y, float z, float yaw, float pitch, float roll,
                                   float sx, float sy, float sz)
    {
        GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(reg[n]);
        Component nv = src.GetComponent("ZNetView");
        if (!nv || !new SerializedObject(nv).FindProperty("m_syncInitialScale").boolValue)
            throw new Exception("this piece does not keep a changed size: " + n);
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(src, ex);
        g.name = "JVLmock_" + n;
        g.transform.localPosition = new Vector3(x, y, z);
        g.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        g.transform.localScale = new Vector3(sx, sy, sz);
        return g;
    }
    public static Vector3 Gate()
    {
        Transform g = ex.Find("Gateway");
        log.WriteLine("gateway at " + g.localPosition.ToString("F2") + " scale " + g.localScale.ToString("F2") +
                      " rot " + g.localEulerAngles.ToString("F0"));
        return g.localPosition;
    }
    public static Transform Terrain(string name, float x, float y, float z, bool level, float levelRadius,
                                    bool smooth, float smoothRadius, float power, float offset, bool paint,
                                    int paintType, float paintRadius, int order, bool square = false)
    {
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/world/LevelTerrain.prefab"), ex);
        g.name = name;
        g.transform.localPosition = new Vector3(x, y, z);
        SerializedObject so = new SerializedObject(g.GetComponent("TerrainModifier"));
        so.FindProperty("m_level").boolValue = level;
        so.FindProperty("m_levelRadius").floatValue = levelRadius;
        so.FindProperty("m_smooth").boolValue = smooth;
        so.FindProperty("m_smoothRadius").floatValue = smoothRadius;
        so.FindProperty("m_smoothPower").floatValue = power;
        so.FindProperty("m_levelOffset").floatValue = offset;
        so.FindProperty("m_paintCleared").boolValue = paint;
        so.FindProperty("m_paintType").enumValueIndex = paintType;
        so.FindProperty("m_paintRadius").floatValue = paintRadius;
        so.FindProperty("m_sortOrder").intValue = order;
        so.FindProperty("m_square").boolValue = square;
        so.ApplyModifiedPropertiesWithoutUndo();
        return g.transform;
    }
    // ---------- preview terrain: the game's own rules for level and smooth (Heightmap.LevelTerrain,
    // SmoothTerrain2), 1 m grid
    public static GameObject Ground(Transform loc, Func<float, float, float> baseH, Color color, string biome)
    {
        int N = 80;
        float[,] h = new float[N + 1, N + 1];
        for (int i = 0; i <= N; i++)
            for (int j = 0; j <= N; j++)
                h[i, j] = baseH(i - N / 2, j - N / 2);
        List<SerializedObject> mods = loc.GetComponentsInChildren<Component>(true)
                                          .Where(c => c && c.GetType().Name == "TerrainModifier")
                                          .Select(c => new SerializedObject(c))
                                          .OrderBy(s => s.FindProperty("m_sortOrder").intValue)
                                          .ToList();
        foreach (SerializedObject so in mods)
        {
            Transform t = ((Component)so.targetObject).transform;
            Vector3 p = loc.InverseTransformPoint(t.position);
            float off = so.FindProperty("m_levelOffset").floatValue;
            if (so.FindProperty("m_level").boolValue)
            {
                float r = so.FindProperty("m_levelRadius").floatValue;
                bool sq = so.FindProperty("m_square").boolValue;
                for (int i = 0; i <= N; i++)
                    for (int j = 0; j <= N; j++)
                    {
                        float dx = i - N / 2 - p.x, dz = j - N / 2 - p.z;
                        if (sq ? (Mathf.Abs(dx) <= r && Mathf.Abs(dz) <= r) : (dx * dx + dz * dz <= r * r))
                            h[i, j] = p.y + off;
                    }
            }
            if (so.FindProperty("m_smooth").boolValue)
            {
                float r = so.FindProperty("m_smoothRadius").floatValue,
                      pw = so.FindProperty("m_smoothPower").floatValue;
                for (int i = 0; i <= N; i++)
                    for (int j = 0; j <= N; j++)
                    {
                        float dd = Mathf.Sqrt((i - N / 2 - p.x) * (i - N / 2 - p.x) +
                                              (j - N / 2 - p.z) * (j - N / 2 - p.z));
                        if (dd <= r)
                        {
                            float f = dd / r;
                            h[i, j] = Mathf.Lerp(h[i, j], p.y + off, 1 - Mathf.Pow(f, pw));
                        }
                    }
            }
        }
        Mesh m = new Mesh();
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        Vector3[] v = new Vector3[(N + 1) * (N + 1)];
        int[] tr = new int[N * N * 6];
        for (int i = 0; i <= N; i++)
            for (int j = 0; j <= N; j++)
                v[i * (N + 1) + j] = new Vector3(i - N / 2, h[i, j], j - N / 2);
        int q = 0;
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                int a = i * (N + 1) + j, b = a + 1, c = a + N + 1, e = c + 1;
                tr[q++] = a;
                tr[q++] = b;
                tr[q++] = c;
                tr[q++] = b;
                tr[q++] = e;
                tr[q++] = c;
            }
        m.vertices = v;
        m.triangles = tr;
        m.RecalculateNormals();
        GameObject g = new GameObject("PreviewGround");
        g.transform.SetPositionAndRotation(loc.position, loc.rotation);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        g.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = color };
        g.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Glossiness", 0.05f);
        g.AddComponent<MeshCollider>().sharedMesh = m;
        if (biome == "swamp")
        {
            GameObject wtr = GameObject.CreatePrimitive(PrimitiveType.Plane);
            wtr.name = "PreviewWater";
            wtr.transform.SetParent(g.transform, false);
            wtr.transform.localPosition = new Vector3(0, -.16f, 0);
            wtr.transform.localScale = Vector3.one * 8;
            UnityEngine.Object.DestroyImmediate(wtr.GetComponent<Collider>());
            Material wm = new Material(Shader.Find("Standard"));
            wm.color = new Color(.10f, .16f, .15f);
            wm.SetFloat("_Glossiness", .85f);
            wtr.GetComponent<Renderer>().sharedMaterial = wm;
        }
        return g;
    }
    public static float GroundY(GameObject ground, float x, float z)
    {
        RaycastHit hh;
        Vector3 o = ground.transform.TransformPoint(new Vector3(x, 60, z));
        return ground.GetComponent<MeshCollider>().Raycast(new Ray(o, Vector3.down), out hh, 200)
                   ? ground.transform.InverseTransformPoint(hh.point).y
                   : 0;
    }
    // ---------- checks on one ground shape
    static void Checks(Transform loc, GameObject ground, string tag)
    {
        Physics.SyncTransforms();
        Transform e = loc.Find("Exterior");
        Collider gc = ground.GetComponent<Collider>();
        // entrance: a player with a cape, capsule radius 0.45 m, 2.3 m high, walks from 7.5 m in front to the
        // gateway
        float gz = e.Find("Gateway").localPosition.z;
        int blocked = 0;
        string first = "";
        for (float z = gz - 7.5f; z <= gz + .01f; z += .15f)
        {
            float gy = WalkHeight(loc, ground, z);
            Vector3 a = loc.TransformPoint(new Vector3(0, gy + .48f, z)),
                    b = loc.TransformPoint(new Vector3(0, gy + 2.3f - .45f, z));
            foreach (Collider c in Physics.OverlapCapsule(a, b, .45f, -1, QueryTriggerInteraction.Ignore))
            {
                if (c == gc || c.transform.IsChildOf(e.Find("Gateway")))
                    continue;
                blocked++;
                if (first == "")
                    first = c.transform.root.name + "/" + c.transform.parent.name + "/" + c.transform.name +
                            " at z " + z.ToString("F2");
            }
        }
        log.WriteLine(tag + " entrance lane blocked samples " + blocked + (first != "" ? " first " + first : ""));
        // each piece must touch the ground or another piece; live pieces by the WearNTear rule (collider box +
        // 0.15 m)
        int floating = 0, unsupported = 0, pieces = 0;
        foreach (Transform t in e.Cast<Transform>().Where(t => t.name.StartsWith("JVLmock_")))
        {
            pieces++;
            Collider[] cs = t.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();
            if (cs.Length == 0)
            {
                Renderer[] rr = t.GetComponentsInChildren<Renderer>();
                if (rr.Length == 0)
                    continue;
                Bounds rb = rr[0].bounds;
                foreach (Renderer r in rr)
                    rb.Encapsulate(r.bounds);
                if (!Physics.CheckBox(rb.center, rb.extents + Vector3.one * .05f, Quaternion.identity, -1,
                                      QueryTriggerInteraction.Ignore))
                {
                    floating++;
                    log.WriteLine(tag + " floating (no collider) " + t.name + " " +
                                  t.localPosition.ToString("F2"));
                }
                continue;
            }
            bool touch = false, support = false;
            foreach (Collider c in cs)
            {
                Bounds b = c.bounds;
                if (Physics
                        .OverlapBox(b.center, b.extents + Vector3.one * .03f, Quaternion.identity, -1,
                                    QueryTriggerInteraction.Ignore)
                        .Any(h => !h.transform.IsChildOf(t)))
                    touch = true;
                if (Physics
                        .OverlapBox(b.center, b.extents + Vector3.one * .15f, Quaternion.identity, -1,
                                    QueryTriggerInteraction.Ignore)
                        .Any(h => !h.transform.IsChildOf(t)))
                    support = true;
            }
            if (!touch)
            {
                Renderer[] rr = t.GetComponentsInChildren<Renderer>();
                if (rr.Length > 0)
                {
                    Bounds rb = rr[0].bounds;
                    foreach (Renderer r in rr)
                        rb.Encapsulate(r.bounds);
                    if (Physics
                            .OverlapBox(rb.center, rb.extents + Vector3.one * .2f, Quaternion.identity, -1,
                                        QueryTriggerInteraction.Ignore)
                            .Any(h => !h.transform.IsChildOf(t)))
                        touch = true;
                }
            }
            if (!touch)
            {
                floating++;
                log.WriteLine(tag + " floating " + t.name + " " + t.localPosition.ToString("F2"));
            }
            if (t.GetComponent("WearNTear") && !support)
            {
                unsupported++;
                log.WriteLine(tag + " live piece without support " + t.name + " " +
                              t.localPosition.ToString("F2"));
            }
        }
        // the game's support rule for live building pieces (WearNTear.UpdateSupport): ground or fixed scenery
        // gives full support, a neighbour passes on its support with a loss per metre
        {
            List<Transform> live = e.Cast<Transform>().Where(t => t.GetComponent("WearNTear")).ToList();
            if (live.Count > 0)
            {
                Dictionary<Transform, float[]> prop = new Dictionary<Transform, float[]>();
                Dictionary<Transform, float> sup = new Dictionary<Transform, float>();
                HashSet<Transform> grounded = new HashSet<Transform>();
                Dictionary<Transform, List<(Transform, Collider)>> near =
                    new Dictionary<Transform, List<(Transform, Collider)>>();
                Transform gate = e.Find("Gateway");
                foreach (Transform t in live)
                {
                    SerializedObject so = new SerializedObject(t.GetComponent("WearNTear"));
                    string m = so.FindProperty("m_materialType")
                                   .enumNames[so.FindProperty("m_materialType").enumValueIndex];
                    float[] p = m == "Wood"       ? new[] { 100f, 10f, .2f, .125f }
                                : m == "HardWood" ? new[] { 140f, 10f, 1 / 6f, .1f }
                                : m == "Stone"    ? new[] { 1000f, 100f, 1f, .125f }
                                : m == "Iron"     ? new[] { 1500f, 20f, 1 / 13f, 1 / 13f }
                                                  : new[] { 1000f, 100f, 1f, .125f };
                    prop[t] = p;
                    sup[t] = 0;
                    near[t] = new List<(Transform, Collider)>();
                    foreach (Collider c in t.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger))
                    {
                        Collider[] hits;
                        BoxCollider bc = c as BoxCollider;
                        if (bc)
                            hits = Physics.OverlapBox(bc.transform.TransformPoint(bc.center),
                                                      Vector3.Scale(bc.transform.lossyScale, bc.size) * .5f +
                                                          Vector3.one * .15f,
                                                      bc.transform.rotation, -1, QueryTriggerInteraction.Ignore);
                        else
                            hits = Physics.OverlapBox(c.bounds.center, c.bounds.extents + Vector3.one * .15f,
                                                      Quaternion.identity, -1, QueryTriggerInteraction.Ignore);
                        foreach (Collider h in hits)
                        {
                            if (h.transform.IsChildOf(t) || h.transform.IsChildOf(gate))
                                continue;
                            Transform o = live.FirstOrDefault(x => h.transform.IsChildOf(x));
                            if (o == null)
                                grounded.Add(t);
                            else if (new SerializedObject(o.GetComponent("WearNTear"))
                                         .FindProperty("m_supports")
                                         .boolValue)
                                near[t].Add((o, h));
                        }
                    }
                }
                Func<Transform, Vector3> com = t =>
                    t.position +
                    t.rotation *
                        new SerializedObject(t.GetComponent("WearNTear")).FindProperty("m_comOffset").vector3Value;
                Dictionary<Transform, Vector3> comOf = live.ToDictionary(t => t, t => com(t));
                for (int it = 0; it < 60; it++)
                    foreach (Transform t in live)
                    {
                        float[] p = prop[t];
                        if (grounded.Contains(t))
                        {
                            sup[t] = p[0];
                            continue;
                        }
                        float a = 0;
                        foreach ((Transform, Collider)nb in near[t])
                        {
                            float s0 = sup[nb.Item1];
                            float dist = Mathf.Min(Vector3.Distance(comOf[t], comOf[nb.Item1]),
                                                   Vector3.Distance(comOf[t], nb.Item1.position)) +
                                         .1f;
                            a = Mathf.Max(a, s0 - p[2] * dist * s0);
                            Vector3 sp = nb.Item2.ClosestPoint(comOf[t]);
                            if (sp.y < comOf[t].y + .05f)
                            {
                                Vector3 n = (sp - comOf[t]).normalized;
                                if (n.y < 0)
                                {
                                    float tt = Mathf.Acos(1 - Mathf.Abs(n.y)) / 1.5707964f;
                                    a = Mathf.Max(a, s0 - Mathf.Lerp(p[2], p[3], tt) * dist * s0);
                                }
                            }
                        }
                        sup[t] = Mathf.Min(a, p[0]);
                    }
                int weak = 0;
                foreach (Transform t in live.OrderBy(t => sup[t] / prop[t][1]))
                {
                    float ratio = sup[t] / prop[t][1];
                    if (ratio < 2)
                    {
                        weak++;
                        log.WriteLine(tag + " SUPPORT LOW " + t.name + " " + t.localPosition.ToString("F2") +
                                      " support " + sup[t].ToString("F0") + " needs " + prop[t][1]);
                    }
                }
                Transform lowest = live.OrderBy(t => sup[t] / prop[t][1]).First();
                log.WriteLine(tag + " live pieces " + live.Count + " on the ground or on scenery " +
                              grounded.Count + " below twice the needed support " + weak + " lowest " +
                              lowest.name + " " + lowest.localPosition.ToString("F2") + " support " +
                              sup[lowest].ToString("F0") + " of needed " + prop[lowest][1]);
            }
        }
        // lowest point of each piece against the ground under it: an edge above the ground on the outline
        int hanging = 0;
        foreach (Transform t in e.Cast<Transform>().Where(t => t.name.StartsWith("JVLmock_")))
        {
            Renderer[] rr =
                t.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rr.Length == 0)
                continue;
            Bounds rb = rr[0].bounds;
            foreach (Renderer r in rr)
                rb.Encapsulate(r.bounds);
            Vector3 lp = loc.InverseTransformPoint(rb.center);
            float gy = GroundY(ground, lp.x, lp.z);
            float low = loc.InverseTransformPoint(rb.min).y;
            if (low > gy + .05f && !Physics.CheckBox(rb.center + Vector3.down * (rb.extents.y + .1f),
                                                     new Vector3(rb.extents.x * .6f, .1f, rb.extents.z * .6f),
                                                     Quaternion.identity, -1, QueryTriggerInteraction.Ignore))
            {
                hanging++;
                log.WriteLine("clear below centre " + t.name + " " + t.localPosition);
            }
        }
        log.WriteLine(tag + " pieces " + pieces + " floating " + floating + " live pieces without support " +
                      unsupported + " with nothing below " + hanging);
        // daylight through the doorway: rays from four eye points in front through the gateway opening must hit
        // something
        int open = 0, rays = 0;
        foreach (Vector3 eye in new[] { new Vector3(0, 1.7f, -9), new Vector3(-5, 1.7f, -8),
                                        new Vector3(5, 1.7f, -8), new Vector3(0, 1.7f, -4) })
            for (float x = -1.1f; x <= 1.1f; x += .2f)
                for (float y = .5f; y <= 2.6f; y += .2f)
                {
                    rays++;
                    Vector3 a = loc.TransformPoint(eye + Vector3.up * GroundY(ground, eye.x, eye.z)),
                            b = loc.TransformPoint(new Vector3(x, y, gz + .2f));
                    RaycastHit hh;
                    if (!Physics.Raycast(a, (b - a).normalized, out hh, 60, -1, QueryTriggerInteraction.Ignore) ||
                        hh.collider == gc && hh.distance > (b - a).magnitude + 1.5f)
                        open++;
                }
        log.WriteLine(tag + " doorway rays " + rays + " that reach open air or far ground " + open);
    }
    static void Clear(Transform c)
    {
        ex = c.Find("Exterior");
        foreach (Transform t in ex.Cast<Transform>().ToArray())
            if (t.name != "Gateway")
                UnityEngine.Object.DestroyImmediate(t.gameObject);
    }
}
