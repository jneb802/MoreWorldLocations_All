using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Watch255
{
    const int N = 160;
    static GameObject ground;
    // the rules of Heightmap (LevelTerrain and SmoothTerrain2) on a 1 m grid that is shifted by ox oz against the
    // location
    static void Ground(Func<float, float, float> baseH, float ox = 0, float oz = 0)
    {
        if (ground)
            U.DestroyImmediate(ground);
        float[,] h = new float[N + 1, N + 1];
        Func<int, float> X = i => i - N / 2 + ox, Z = j => j - N / 2 + oz;
        for (int i = 0; i <= N; i++)
            for (int j = 0; j <= N; j++)
            {
                h[i, j] = baseH(X(i), Z(j));
            }
        foreach (TerrainModifier m in root.GetComponentsInChildren<TerrainModifier>().OrderBy(m => m.m_sortOrder))
        {
            Vector3 p = m.transform.localPosition;
            float y = p.y + m.m_levelOffset;
            int cx = Mathf.FloorToInt(p.x - ox + .5f) + N / 2, cz = Mathf.FloorToInt(p.z - oz + .5f) + N / 2;
            if (m.m_level)
            {
                int r = Mathf.CeilToInt(m.m_levelRadius);
                for (int i = Mathf.Max(0, cx - r); i <= Mathf.Min(N, cx + r); i++)
                    for (int j = Mathf.Max(0, cz - r); j <= Mathf.Min(N, cz + r); j++)
                        if (m.m_square || new Vector2(i - cx, j - cz).magnitude <= m.m_levelRadius)
                            h[i, j] = y;
            }
            if (m.m_smooth)
                for (int i = 0; i <= N; i++)
                    for (int j = 0; j <= N; j++)
                    {
                        float d = new Vector2(i - cx, j - cz).magnitude / m.m_smoothRadius;
                        if (d <= 1)
                            h[i, j] = Mathf.Lerp(h[i, j], y, 1 - Mathf.Pow(d, m.m_smoothPower));
                    }
        }
        Mesh me = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        Vector3[] v = new Vector3[(N + 1) * (N + 1)];
        Vector2[] uv = new Vector2[v.Length];
        Color32[] col = new Color32[v.Length];
        int[] tr = new int[N * N * 6];
        int q = 0;
        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                int k = j * (N + 1) + i;
                v[k] = V(X(i), h[i, j], Z(j));
                uv[k] = new Vector2(i / (float)N, j / (float)N);
                col[k] = new Color32(0, 0, 255, 255);
                if (i < N && j < N)
                {
                    tr[q++] = k;
                    tr[q++] = k + N + 1;
                    tr[q++] = k + 1;
                    tr[q++] = k + 1;
                    tr[q++] = k + N + 1;
                    tr[q++] = k + N + 2;
                }
            }
        me.vertices = v;
        me.uv = uv;
        me.colors32 = col;
        me.triangles = tr;
        me.RecalculateNormals();
        me.RecalculateTangents();
        ground = new GameObject("preview ground");
        ground.layer = LayerMask.NameToLayer("terrain");
        ground.AddComponent<MeshFilter>().sharedMesh = me;
        ground.AddComponent<MeshRenderer>();
        ground.AddComponent<MeshCollider>().sharedMesh = me;
        Physics.SyncTransforms();
    }
    static float Gy(float x, float z)
    {
        RaycastHit h;
        return ground.GetComponent<MeshCollider>().Raycast(new Ray(V(x, 90, z), Vector3.down), out h, 200) ? h.point.y
                                                                                                           : -99;
    }
    static Transform[] Pieces() =>
        root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("JVLmock_")).ToArray();
    // what a player can do with each kind of piece, read from the vanilla prefab
    static string Use(GameObject a)
    {
        string s = "";
        foreach (string n in new[] { "Piece", "WearNTear", "Destructible", "MineRock5", "Pickable", "Container",
                                     "StaticPhysics" })
        {
            Component c = a.GetComponent(n);
            if (!c)
                continue;
            s += " " + n + "(";
            SerializedObject o = new SerializedObject(c);
            foreach (string f in new[] { "m_canBeRemoved", "m_health", "m_minToolTier", "m_spawnWhenDestroyed",
                                         "m_itemPrefab" })
            {
                SerializedProperty p = o.FindProperty(f);
                if (p != null)
                    s += f + "=" +
                         (p.propertyType == SerializedPropertyType.Boolean   ? p.boolValue.ToString()
                          : p.propertyType == SerializedPropertyType.Integer ? p.intValue.ToString()
                          : p.propertyType == SerializedPropertyType.Float   ? p.floatValue.ToString()
                          : p.objectReferenceValue                           ? p.objectReferenceValue.name
                                                                             : "none") +
                         " ";
            }
            SerializedProperty d = o.FindProperty("m_damages");
            if (d != null)
                foreach (string f in new[] { "m_blunt", "m_slash", "m_chop", "m_pickaxe", "m_fire" })
                {
                    SerializedProperty p = d.FindPropertyRelative(f);
                    if (p != null && p.propertyType == SerializedPropertyType.Enum)
                        s += f + ":" + p.enumNames[p.enumValueIndex] + " ";
                }
            s += ")";
        }
        return s;
    }
    static void Checks()
    {
        Transform[] all = Pieces();
        foreach (string n in all.Select(t => t.name.Substring(8)).Distinct().OrderBy(n => n))
            log.WriteLine("use " + n + Use(Asset(n)));
        foreach (IGrouping<string, Transform> g in all.GroupBy(t => t.name.Substring(8)).OrderBy(g => g.Key))
            log.WriteLine("mock " + g.Key + " x" + g.Count() + (reg.ContainsKey(g.Key) ? "" : " MISSING"));
        foreach (Transform t in all)
        {
            GameObject a = Asset(t.name.Substring(8));
            if ((t.localScale - a.transform.localScale).magnitude > 1e-4f)
                log.WriteLine((Sync(a) ? "sized, the game saves it: " : "SIZE FAULT ") + t.name + " " +
                              t.localScale.x.ToString("F2"));
            if (new Vector2(t.localPosition.x, t.localPosition.z).magnitude > 28)
                log.WriteLine("OUTSIDE THE RADIUS " + t.name + " " + t.localPosition);
        }
        for (int i = 0; i < all.Length; i++)
            for (int j = i + 1; j < all.Length; j++)
                if (all[i].name == all[j].name && (all[i].position - all[j].position).magnitude < .1f)
                    log.WriteLine("DOUBLE " + all[i].name + " " + all[i].localPosition);
        Ground((x, z) => 0);
        Support();
    }
    // ---------- WearNTear.UpdateSupport with the values of the game
    static float[] Mat(WearNTear w)
    {
        switch ((int)w.m_materialType)
        {
        case 0:
            return new[] { 100f, 10, .2f, .125f };
        case 1:
            return new[] { 1000f, 100, 1, .125f };
        case 2:
            return new[] { 1500f, 20, .07692308f, .07692308f };
        case 3:
            return new[] { 140f, 10, .16666667f, .1f };
        case 4:
            return new[] { 1500f, 100, .5f, .125f };
        default:
            throw new Exception("material " + w.name);
        }
    }
    static void Support()
    {
        WearNTear[] ws = root.GetComponentsInChildren<WearNTear>();
        Dictionary<WearNTear, int> idx = ws.Select((w, i) => (w, i)).ToDictionary(q => q.w, q => q.i);
        float[] s = new float[ws.Length];
        bool[] solid = new bool[ws.Length];
        Vector3[] com = ws.Select(w => w.transform.position + w.transform.rotation * w.m_comOffset).ToArray();
        List<(int, Vector3)>[] near = new List<(int, Vector3)>[ws.Length];
        int mask = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
        for (int i = 0; i < ws.Length; i++)
        {
            near[i] = new List<(int, Vector3)>();
            Collider[] own = ws[i]
                                 .GetComponentsInChildren<Collider>(true)
                                 .Where(c => !c.isTrigger && !c.attachedRigidbody)
                                 .ToArray();
            foreach (Collider c in own)
            {
                BoxCollider b = c as BoxCollider;
                Collider[] hit = b ? Physics.OverlapBox(b.transform.TransformPoint(b.center),
                                                        Abs(Vector3.Scale(b.transform.lossyScale, b.size)) * .5f +
                                                            Vector3.one * .15f,
                                                        b.transform.rotation, mask, QueryTriggerInteraction.Ignore)
                                   : Physics.OverlapBox(c.bounds.center, c.bounds.extents + Vector3.one * .15f,
                                                        Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
                foreach (Collider h in hit)
                {
                    if (own.Contains(h) || h.attachedRigidbody)
                        continue;
                    WearNTear o = h.GetComponentInParent<WearNTear>();
                    if (!o)
                        solid[i] = true;
                    else if (o != ws[i] && o.m_supports)
                    {
                        MeshCollider mc = h as MeshCollider;
                        near[i].Add((idx[o], mc && !mc.convex ? (mc.Raycast(new Ray(com[i], Vector3.down),
                                                                            out RaycastHit contact, 10)
                                                                     ? contact.point
                                                                     : (com[i] + com[idx[o]]) * .5f)
                                                              : h.ClosestPoint(com[i])));
                    }
                }
            }
        }
        for (int it = 0; it < 200; it++)
            for (int i = 0; i < ws.Length; i++)
            {
                float[] m = Mat(ws[i]);
                if (solid[i])
                {
                    s[i] = m[0];
                    continue;
                }
                float a = 0;
                List<(Vector3, float)> pts = new List<(Vector3, float)>();
                foreach ((int, Vector3)n in near[i])
                {
                    float d = Mathf.Min(Vector3.Distance(com[i], com[n.Item1]),
                                        Vector3.Distance(com[i], ws[n.Item1].transform.position)) +
                              .1f,
                          u = s[n.Item1];
                    a = Mathf.Max(a, u - m[2] * d * u);
                    Vector3 p = n.Item2;
                    if (p.y < com[i].y + .05f)
                    {
                        Vector3 k = (p - com[i]).normalized;
                        if (k.y < 0)
                            a = Mathf.Max(a, u - Mathf.Lerp(m[2], m[3], Mathf.Acos(1 - Mathf.Abs(k.y)) / 1.5707964f) *
                                                     d * u);
                        pts.Add((p, u - m[3] * d * u));
                    }
                }
                for (int x = 0; x < pts.Count - 1; x++)
                    for (int y = x + 1; y < pts.Count; y++)
                    {
                        float v = (pts[x].Item2 + pts[y].Item2) * .5f;
                        if (v > a)
                        {
                            Vector3 f = pts[x].Item1 - com[i], t = pts[y].Item1 - com[i];
                            f.y = t.y = 0;
                            if (Vector3.Angle(f, t) >= 100)
                                a = v;
                        }
                    }
                s[i] = Mathf.Min(a, m[0]);
            }
        int bad = 0;
        for (int i = 0; i < ws.Length; i++)
        {
            float min = Mat(ws[i])[1];
            if (s[i] < min)
            {
                bad++;
                log.WriteLine("  NO SUPPORT " + ws[i].name + " " + (ws[i].transform.localPosition).ToString("F1") +
                              " " + s[i].ToString("F0") + " of " + min);
            }
        }
        int w0 = Enumerable.Range(0, ws.Length).OrderBy(i => s[i] / Mat(ws[i])[1]).First();
        log.WriteLine("support: " + ws.Length + " pieces, on the ground or on rock " + solid.Count(x => x) +
                      ", without support " + bad + ", weakest " + ws[w0].name + " " + s[w0].ToString("F0") +
                      " of needed " + Mat(ws[w0])[1]);
    }
    static Vector3 Abs(Vector3 v) => V(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
}
