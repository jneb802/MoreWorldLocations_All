using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
// High Watch (#255). Run in the linear preview clone with Ore47Game.cs.
// Set WATCH_OUT to a directory ending in /. Blocks renders the comparison.
// Run exports one outside prefab, reloads it for validation and makes six views.
public static partial class Watch255
{
    const string Id = "MWL_HighWatch1", Dir = "Assets/WarpProjects/More World Locations/Mistlands";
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
        D = Environment.GetEnvironmentVariable("WATCH_OUT");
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
    static void Rock(float x, float y, float z, float width, float height, float depth, float lean, float yaw = 0)
    {
        GameObject g = P("rock_mistlands2", x, y, z);
        if (!Sync(g))
            throw new Exception("unsaved rock scale");
        g.transform.rotation = Quaternion.Euler(0, 0, -lean) * Quaternion.Euler(0, yaw, 0);
        g.transform.localScale = V(width, height, depth);
    }
    // Place the top against the underside of the route. Test the vertices in world space.
    static void Shelf(float x, float z, float w, float h, float d, float lean, float cap, float yaw = 0)
    {
        GameObject g = P("rock_mistlands1", x, 0, z);
        if (!Sync(g))
            throw new Exception();
        g.transform.localScale = V(w, h, d);
        g.transform.rotation = Quaternion.Euler(0, 0, -lean) * Quaternion.Euler(0, yaw, 0);
        MeshCollider c = g.GetComponentInChildren<MeshCollider>();
        float y = cap + 20;
        foreach (Vector3 vertex in c.sharedMesh.vertices)
        {
            Vector3 v = c.transform.TransformPoint(vertex);
            float ceiling = cap;
            if (v.z < -5.72f)
                ceiling = Mathf.Min(ceiling, Mathf.Clamp((v.x + 14) * .5f, 0, 12) - .45f);
            if (v.z < -1.72f)
                ceiling = Mathf.Min(ceiling, Mathf.Clamp(17 - v.x * .5f, 12, 17) - .45f);
            if (v.x < 8)
                ceiling = Mathf.Min(ceiling, Mathf.Max(17, 17 + v.x * .5f) - .35f);
            y = Mathf.Min(y, ceiling - v.y);
        }
        g.transform.position += Vector3.up * y;
        log.WriteLine("shelf " + g.transform.position + " top " + B(g).max.y);
    }
    static void Mass(int version)
    {
        if (version == 1)
            P("cliff_mistlands2", 6, 10, 5, 0, 0, -23, .98f);
        if (version == 2)
        {
            Rock(6, 3, 3, 9, 6.6f, 7, 22);
            Rock(-2, 2, 2, 6, 5, 6, 29);
        }
        if (version == 4)
        {
            // A deep, continuous foot, with smaller blades on the exposed face.
            GameObject core = P("cliff_mistlands2", 9, 10.7f, 5, 0, 0, -13);
            if (!Sync(core))
                throw new Exception();
            core.transform.localScale = V(.62f, .91f, .44f);
            Shelf(13, 1, 2.8f, 5, 1.1f, 12, 20.65f, 180);
            Shelf(14, -.65f, 2.38f, 3, .67f, 9, 20.5f, 180);
            // A stone lip above the switchback. Its underside must clear the landing.
            GameObject lip = P("rock_mistlands1", 14, 19.1f, -.86f, 180, 0, -6);
            if (!Sync(lip))
                throw new Exception();
            lip.transform.localScale = V(2.28f, 1.34f, .89f);
            Shelf(11, -.57f, 1.6f, 2.5f, .68f, 8, 20.55f);
            Shelf(-2.6f, -2, 1.14f, 2, .72f, 7, 16.6f);
            Shelf(13, -4, 1.8f, 3.5f, .85f, 8, 11.8f, 180);
            Rock(11, 1, -4, 3.5f, 4, 2.6f, 19);
            Shelf(13, 4, 2.9f, 4, 1, 8, 20.45f);
            Shelf(-2, -1, 1.45f, 4, .91f, 10, 16.85f, 180);
            Shelf(-2, 0, 1.6f, 4, .91f, 10, 16.88f);
            Shelf(4, 1, 1.8f, 4, .8f, 22, 19.6f);
            Shelf(10, -5, 2.5f, 4, .95f, 18, 11.8f);
            Shelf(4, -5.6f, 2.3f, 3, .88f, 22, 9);
            Shelf(-3, -5, 2.2f, 2.6f, .9f, 23, 6);
            Shelf(-9, -5, 1.7f, 2, .74f, 22, 3);
            Rock(7, 3, 3, 6, 6.55f, 5, 22);
            Rock(10, 3, 2, 5, 6.45f, 4, 15, 180);
            Rock(-3, 2, 2, 5, 5.45f, 4.5f, 14);
            Rock(-6, 0, 0, 4, 4, 5, 29);
            // Close the cavities below the return stair without lifting its tread.
            Rock(3.7f, 7.55f, -2.14f, 7, 3.6f, 3.56f, 180);
            // No crawl space beneath the platform, or between the return and the upper ledge.
            Rock(11.5f, 8.3f, -4.12f, 4.6f, 2.84f, 2.12f, 180);
            Rock(12.25f, 8.25f, -5.95f, 3.1f, 2.72f, 2.05f, 180);
            Rock(6.2f, 7.95f, -4.48f, 2.9f, 2.99f, 1.64f, 180);
            Rock(1.56f, 13.18f, -.39f, 2.7f, 2.86f, 1.7f, 180);
            Rock(11.4f, 13, -.31f, 3.9f, 5.2f, 1.74f, 180);
            Rock(7.2f, 9.26f, -3.04f, 2.47f, 2.47f, 1.84f, 180);
            Rock(4.5f, 12.4f, 1.7f, 6.5f, 3.5f, 3.35f, 180);
            Rock(4.2f, 11, -1.05f, 5.2f, 2.5f, 1.45f, 180);
            Rock(-9, -1, -2, 3, 2.2f, 3.8f, 33);
            Rock(-4, 1, -2, 3, 3.4f, 3.8f, 29);
            Rock(8, 0, -3, 3.6f, 3.85f, 2.9f, 21);
            Rock(1.5f, 3, 3, 3.55f, 5.15f, 3.5f, 14);
            Rock(-2, 3, 0, 3, 5, 3, 4, 180);
        }
        if (version == 3)
        {
            Rock(6, 5, 4, 6.5f, 6, 5.5f, 24);
            Rock(10, 5, 3, 5, 5.9f, 4.5f, 18, 180);
            Rock(-1, 4, 2, 5, 5, 5.5f, 25);
            Rock(-6, 1, 0, 4, 4, 5, 29);
            Rock(4, 1, -2, 4, 3, 4, 26);
        }
    }
    static void Climb()
    {
        TerrainModifier m = T(-18, 0, -7, 0);
        m.m_square = false;
        m.m_level = true;
        m.m_levelRadius = 6;
        m.m_smooth = true;
        m.m_smoothRadius = 13;
        m.m_smoothPower = 2;
        for (int x = -21; x < -14; x += 2)
            P("wood_floor", x, 0, -7);
        for (int i = 0; i < 12; i++)
            Stair("wood_stair", -13 + i * 2, i, -7, 90);
        for (int z = -7; z <= -3; z += 2)
            foreach (int x in new[] { 11, 13 })
                P("wood_floor", x, 12, z);
        for (int i = 0; i < 5; i++)
            Stair("wood_stair", 9 - i * 2, 12 + i, -3, 270);
        for (int z = -3; z <= 1; z += 2)
            foreach (int x in new[] { -1, -3 })
                P("blackmarble_floor", x, 16.5f, z);
        for (int i = 0; i < 4; i++)
            Stair("blackmarble_stair", 1 + i * 2, 17 + i, 1, 90);
    }
    static void Tower()
    {
        foreach (int x in new[] { 11, 13, 15 })
            foreach (int z in new[] { -1, 1, 3 })
            {
                P("blackmarble_floor", x, 20.5f, z);
                P("blackmarble_floor", x, 27.5f, z);
            }
        for (int i = 0; i < 8; i++)
        {
            Quaternion q = Quaternion.Euler(0, i * 45, 0);
            void Wall(string n, float x, float y, float r)
            {
                Vector3 p = V(13, 21, 1) + q * V(-r, y, x);
                P(n, p.x, p.y, p.z, 90 + i * 45);
            }
            foreach (int s in new[] { -1, 1 })
            {
                for (int j = 1; j <= 3; j += 2)
                    Wall("blackmarble_2x2x1", s * (i == 0 ? 2 : 1), j, 4.5f);
                Wall("blackmarble_floor", s, 6.5f, 4);
                Wall("blackmarble_floor", s, -.5f, 4);
                Wall("blackmarble_2x2x2", s, -2, 4);
            }
            foreach (float y in new[] { 4.5f, 5.5f })
                Wall("blackmarble_1x1", 1.77f, y, 4.33f);
            if (i == 0)
                Wall("blackmarble_floor", 0, 3.5f, 4);
        }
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
        l.m_exteriorRadius = 28;
        l.m_clearArea = true;
        l.m_hasInterior = false;
        l.m_noBuild = false;
        l.m_discoverLabel = "";
        l.m_enemyMinLevelOverride = -1;
        l.m_enemyMaxLevelOverride = -1;
        nt = 0;
        Mass(version);
        Climb();
        Tower();
        if (version == 4)
            Details();
    }
    static void Details()
    {
        // Each bent carries the stair on a crosspiece. Stop at the first rock face.
        Physics.SyncTransforms();
        void Post(float x, float y, float z)
        {
            float foot = -Mathf.Sqrt(x * x + z * z) * .27f - .15f;
            foreach (RaycastHit h in Physics.RaycastAll(V(x, y, z), Vector3.down, 30, -1,
                                                        QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<Destructible>())
                    foot = Mathf.Max(foot, h.point.y - .15f);
            for (float top = y; top > foot; top -= 4)
                P("wood_pole_log_4", x, top - 2, z);
        }
        void Bent(float x, float y, float z)
        {
            P("wood_beam", x, y - .2f, z, 90);
            Post(x, y - .3f, z);
        }
        for (int i = 2; i <= 12; i += 2)
            Bent(-14 + 2 * i, i, -7);
        foreach (int z in new[] { -7, -3 })
        {
            Bent(13, 12, z);
            if (z == -7)
            {
                // The outside brace joins the front beam to the rock below the lantern.
                P("wood_beam", 13, 11.78f, -7.82f);
                P("wood_beam_45", 13, 10.78f, -7.82f);
            }
            else
                P("wood_beam_45", 12, 10.74f, z, 180);
        }
        foreach (int x in new[] { -6, -2, 2, 6 })
            P("wood_beam_45", x + 1, (x + 14) / 2f - .38f, -7);
        foreach (int x in new[] { 2, 6, 10 })
            Bent(x, 12 + (10 - x) / 2, -3);
        for (int i = 0; i < 4; i++)
        {
            float x = 1 + 2 * i;
            P("blackmarble_floor", x, 16.5f + i, 1);
            for (float y = 15 + i; y >= 14; y -= 2)
                P("blackmarble_2x2x2", x, y, 1);
        }
        for (int i = 0; i < 8; i++)
        {
            Quaternion q = Quaternion.Euler(0, i * 45, 0);
            Vector3 p = V(13, 21, 1) + q * V(-4.35f, 4.28f, -.55f);
            P("piece_groundtorch_mist", p.x, p.y, p.z);
            p = V(13, 21, 1) + q * V(-4, 7.35f, 1.65f);
            P("blackmarble_1x1", p.x, p.y, p.z, 45 * i);
        }
        foreach (int s in new[] { -1, 1 })
            P("dvergrprops_lantern", 8, 23.3f, 1 + s * 1.42f);
        void Lamp(float x, float y, float z)
        {
            P("wood_pole2", x, y + 1, z);
            P("wood_pole", x, y + 2.5f, z);
            P("dvergrprops_lantern", x, y + 2.6f, z, x < 0 ? 90 : 0);
        }
        Lamp(13.6f, 12, -7.55f);
        Lamp(-3.55f, 17, -1.28f);
        P("dvergrprops_lantern", -14, 2.68f, -6.03f);
        P("YggaShoot_small1", -3.24f, 17, .82f, 62, 0, -9, 1.54f);
        foreach (int s in new[] { -1, 1 })
        {
            P("blackmarble_2x2x2", -2 + s, 15, -3);
            P("blackmarble_2x2x2", -2 + s, 13, -3);
            P("piece_banner02", 8.84f, 24.85f, 1 + s * 3.21f, 45 * s);
        }
    }
    static void Garrison()
    {
        // Use one room and leave a clear lane through the centre.
        P("dverger_guardstone", 15.35f, 21, 2.65f);
        P("dvergrprops_crate", 16.05f, 21, -.15f, 6);
        P("dvergrprops_crate", 15.95f, 21, -1.31f, -5);
        P("Spawner_DvergerRandom", 10.7f, 21.05f, 2.55f, -90);
        P("Spawner_DvergerRandom", 12.5f, 21.05f, -1.3f, -90);
        P("Spawner_DvergerMage", 13.25f, 21.05f, 3.15f, -90);
        // Open shelter on the north edge of the walk.
        foreach (int x in new[] { -17, -15 })
        {
            P("wood_floor", x, 0, -5);
            P("wood_floor", x, 3, -5);
            P("dvergrprops_barrel", x, .095f, -5, 15 * x);
        }
        foreach (int x in new[] { -18, -14 })
        {
            foreach (float z in new[] { -5.85f, -4f })
            {
                P("wood_pole2", x, 1, z);
                P("wood_pole", x, 2.5f, z);
            }
            P("wood_beam", x, 2.85f, -5, 90);
        }
        foreach (int x in new[] { -17, -15 })
            P("wood_beam", x, 2.85f, -6);
    }
    static void CheckObjects()
    {
        Physics.SyncTransforms();
        int solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
        foreach (Transform t in Pieces())
        {
            if (t.GetComponent("StaticPhysics"))
            {
                float r = new SerializedObject(t.GetComponent("StaticPhysics"))
                              .FindProperty("m_fallCheckRadius")
                              .floatValue;
                Vector3 high = t.position + Vector3.up * 40;
                RaycastHit[] hits = r > 0 ? Physics.SphereCastAll(high, r, Vector3.down, 80, solidMask, ignore)
                                          : Physics.RaycastAll(high, Vector3.down, 80, solidMask, ignore);
                RaycastHit below =
                    hits.Where(h => !h.collider.attachedRigidbody && !h.collider.transform.IsChildOf(t))
                        .OrderByDescending(h => h.point.y)
                        .First();
                log.WriteLine(
                    $"FALL {t.name} {t.position} highest {below.point.y:F3} below pivot {t.position.y-below.point.y:F3}");
            }
            if (t.GetComponent("CreatureSpawner"))
            {
                Vector3 p = t.position;
                bool blocked =
                    Physics.OverlapCapsule(p + Vector3.up * .62f, p + Vector3.up * 1.55f, .58f, walkMask, ignore)
                        .Any(c => !c.transform.IsChildOf(t));
                log.WriteLine(
                    $"SPAWN {t.name} {p} blocked {blocked} floor {Physics.Raycast(p,Vector3.down,.2f,walkMask,ignore)}");
            }
        }
    }

    // The tower is a normal outside location. Validate the saved root and every mock reference.
    static void Audit()
    {
        Location location = root.GetComponent<Location>();
        if (location.m_hasInterior || !string.IsNullOrEmpty(location.m_discoverLabel))
            throw new Exception("incorrect location flags");
        foreach (string n in new[] { "cliff_mistlands1", "cliff_mistlands2", "rock_mistlands1", "rock_mistlands2" })
        {
            GameObject g = U.Instantiate(Asset(n), Vector3.zero, Quaternion.identity);
            MeshFilter mesh = g.GetComponentInChildren<MeshFilter>();
            Bounds bounds = new Bounds(mesh.transform.TransformPoint(mesh.sharedMesh.vertices[0]), Vector3.zero);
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
                (!Sync(source) || !(t.name.Contains("mistlands") || t.name.Contains("Ygga"))))
                throw new Exception("scale " + t.name);
            if (!t.GetComponent<ZNetView>())
                log.WriteLine("no ZNetView " + t.name);
            if (!t.GetComponent<WearNTear>() && !t.GetComponent<Destructible>() && !t.GetComponent<TreeBase>() &&
                !t.GetComponent<CreatureSpawner>())
                log.WriteLine("check damage " + t.name);
            count++;
        }
        int missing = root.GetComponentsInChildren<Transform>(true).Sum(
            t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        log.WriteLine($"AUDIT {count} mocks, missing scripts {missing}, direct children {bp.childCount}");
    }

    public static void PhysicsOnly()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "check.txt"))
        {
            log.AutoFlush = true;
            Build(4);
            Garrison();
            Ground((x, z) => 0);
            Support();
            InitWalk();
            foreach (float d in new[] { 0, .3f, -.3f })
                Line(d);
            Scan("flat", .12f);
        }
    }
    public static void Run()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "check.txt"))
        {
            log.AutoFlush = true;
            Build(4);
            Garrison();
            string path = Dir + "/" + Id + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            U.DestroyImmediate(root.gameObject);
            root = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)))
                       .transform;
            bp = root.Find("Blueprint");
            AssetDatabase.ExportPackage(path, D + Id + ".unitypackage", ExportPackageOptions.Default);
            Audit();
            Checks();
            InitWalk();
            Survey();
            CheckObjects();
            Scan("flat", .12f);
            Pictures("watch");
            log.WriteLine("DONE");
        }
    }
    public static void Blocks()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "check.txt"))
        {
            log.AutoFlush = true;
            foreach (string n in new[] { "cliff_mistlands1", "cliff_mistlands2", "rock_mistlands1", "rock_mistlands2",
                                         "piece_banner02", "wood_stair", "blackmarble_stair", "YggaShoot1",
                                         "dvergrprops_lantern", "piece_groundtorch_mist" })
            {
                GameObject g = U.Instantiate(Asset(n), Vector3.zero, Quaternion.identity);
                Physics.SyncTransforms();
                Bounds b = B(g);
                log.WriteLine(n + " " + b.min + " " + b.max + " sync " + Sync(g) + " " + Use(g));
                foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>().Take(3))
                    if (f.sharedMesh)
                        log.WriteLine("mesh " + f.name + " " + f.sharedMesh.bounds.size + " " +
                                      f.transform.lossyScale);
                foreach (Collider c in g.GetComponentsInChildren<Collider>().Take(4))
                    log.WriteLine("coll " + c.bounds.min + " " + c.bounds.max);
                U.DestroyImmediate(g);
            }
            for (int i = 1; i <= 3; i++)
            {
                Build(i);
                Ground((x, z) => 0);
                Pictures("mass" + i);
                U.DestroyImmediate(root.gameObject);
            }
        }
    }
}
