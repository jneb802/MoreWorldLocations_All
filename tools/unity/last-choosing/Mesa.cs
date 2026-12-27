using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Choosing258
{
    static readonly Vector3[] Slabs =
        new[] { V(-6, 0, -22.1f), V(-2, 0, -22.35f), V(.8f, 0, -21), V(3, 0, -18), V(8, 0, -21), V(13, 0, -19.7f) };
    static float H;
    static Material basalt;
    static Vector3 Summit => Vector3.up * H;
    static Vector3 Grave(int i) => RayAt(new[] { -45, 51, 147 }[i], 9, H);

    const float First = 10, Last = 112;
    static float Elevation(float a)
    {
        float t = Mathf.Clamp((a - First) / 17, 0, 6);
        return H / 6 * (Mathf.Floor(t) + Mathf.Clamp01((t % 1 * 17 - 2) / 13));
    }
    static float Lane(float a)
    {
        float t = Mathf.Clamp((a - First) / 17, 0, 6);
        return 18.7f - 1.45f * Mathf.Cos(Mathf.PI * t);
    }
    static void Cliff(string n, float angle, float r, float height, float yaw, float pitch, float roll, float k)
    {
        GameObject g = P(n, 0, 0, 0, yaw, pitch, roll, k);
        MeshFilter f = g.GetComponentsInChildren<MeshFilter>().OrderByDescending(q => q.sharedMesh.vertexCount).First();
        Vector3[] pts = f.sharedMesh.vertices.Select(q => f.transform.TransformPoint(q)).ToArray();
        Vector3 dir = RayAt(angle, 1, 0);
        float dy = height - pts.Max(q => q.y);
        Vector3 tangent = RayAt(angle + 90, 1, 0);
        Vector3 mid = (pts.Min(q => Vector3.Dot(q, tangent)) + pts.Max(q => Vector3.Dot(q, tangent))) * .5f * tangent;
        float offset = r - pts.Max(q => Vector3.Dot(q, dir));
        // Keep the inner face clear at the player's height, including the shoulder.
        foreach (Vector3 q in pts)
            if (height > 13 && q.y + dy > 12.25f && q.y + dy < 15.7f)
                offset = Mathf.Max(offset, 14.43f - Vector3.Dot(q, dir));
        g.transform.position = dir * offset + Vector3.up * dy - mid;
    }
    static void Terrain()
    {
        H = 13;
        basalt = Asset("cliff_ashlands5").GetComponentInChildren<MeshRenderer>().sharedMaterial;
        Rock table = new Rock(), trail = new Rock(), low = new Rock();
        List<Vector3> edge = new List<Vector3>();
        for (int i = 0; i < 72; i++)
        {
            float a = i * 5;
            float r = a >= 5 && a <= 115 ? 14.75f : 15.25f + .68f * Mathf.Sin(a * .12f) + Rand(-.24f, .24f);
            edge.Add(RayAt(a, r, H));
        }
        table.Column(edge.ToArray(), edge.Select(v => v * .66f - Vector3.up * 15).ToArray());
        table.Make(bp, "Table", basalt);
        // Each level landing spans four degrees. Each ramp has the same rise.
        Vector3[] prev = null;
        for (int i = 0; i <= 6; i++)
            foreach (float offset in new[] { -2, 0, 2 })
            {
                float a = First + 17 * i + offset, y = H * i / 6;
                float outer = Lane(a) + 2.55f + Rand(-.18f, .3f) + (offset == 0 ? .56f : 0);
                Vector3[] row = { RayAt(a, 13.65f, y), RayAt(a, outer, y) };
                if (prev != null)
                {
                    Vector3[] quad = { prev[0], prev[1], row[1], row[0] };
                    trail.Column(quad, quad.Select(v => V(v.x * .84f, -1, v.z * .84f)).ToArray());
                }
                prev = row;
            }
        trail.Make(bp, "Ascent", basalt);
        // Recovery slabs on the approach side only.
        foreach (Vector3 pos in Slabs)
        {
            Vector3[] ring =
                Enumerable.Range(0, 9)
                    .Select(j => pos + Vector3.Scale(RayAt(j * 40 + Rand(-8, 8), Rand(3.3f, 4), 0), V(1, 1, .71f)))
                    .ToArray();
            low.Column(ring, ring.Select(v => v - Vector3.up * 2).ToArray());
        }
        low.Make(bp, "Shore", basalt);
        const string lava = "lavarock_ashlands1", spire = "cliff_ashlands4";
        const string flow = "cliff_ashlands5";
        for (int i = 0; i < 34; i++)
        {
            float a = 360f * i / 34 + Rand(-1, 1);
            bool path = a > 4 && a < 119;
            Cliff(flow, a, path ? 15.34f : Rand(17.6f, 19.2f), Rand(12.55f, 12.94f), -a + Rand(-32, 18), Rand(-12, 13),
                  Rand(-78, -65), Rand(.32f, .38f));
            if (i % 2 == 0 || a > 275)
                Cliff(spire, a + 2, path ? 15.22f : Rand(16.7f, 18.6f), Rand(12.72f, 12.99f), -a + Rand(-25, 40),
                      Rand(-25, 10), Rand(136, 169), Rand(.29f, .33f));
        }
        int b = 0;
        foreach (float a in new[] { -15, -38, -63, -89, -119, 193, 157, 132 })
        {
            float h = new[] { 6.8f, 10.8f, 4.9f, 9.7f, 11.5f, 6.5f, 8.4f, 5.6f }[b];
            Cliff(flow, a, Rand(19.25f, 21.3f), h, -a + 17 * b, 14, -63 + b * 3, .23f + .008f * b++);
            Cliff("cliff_ashlands8", a - 4, 19.6f, h * .61f, -a + 37, 9, -19, .59f);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = First + 17 * i + 10;
            Cliff(flow, a, Lane(a) + 2.3f, Elevation(a - 7) - .9f, -a + 21 * i, 9, -69, .14f + i * .03f);
        }
        for (int i = 0; i < 5; i++)
            Cliff(flow, 225 + i * 7, 18.3f, 18.15f - Mathf.Abs(i - 2) * 1.28f, 71 + 9 * i, 6, -48 - i * 5, .246f);
        Cliff("cliff_ashlands7_HalfArch", 242, 17.2f, 18.1f, 0, 8, -24, .55f);
        // Broad talus fans continue the leaning buttresses down to the lava.
        for (int i = 0; i < 16; i++)
        {
            float a = 119 + 15 * i;
            Cliff(flow, a, Rand(20.35f, 22.2f), Rand(2.8f, 5.25f), -a + Rand(-15, 16), Rand(-12, 16), Rand(-22, 12),
                  Rand(.25f, .32f));
        }
        for (int i = 0; i < 14; i++)
        {
            float a = 129 + 16 * i;
            Cliff(flow, i == 3 ? 173 : a, i == 3 ? 16.72f : 17.75f, 13.32f + .85f * Mathf.Abs(Mathf.Sin(i * 1.83f)),
                  -a + Rand(-28, 29), 8, -66 + i % 3 * 12, .19f);
        }
        for (int i = 0; i < 12; i++)
        {
            float a = First + 8.5f * i + 4;
            Cliff(flow, a, Lane(a) + 3.42f, Elevation(a - 7) - .83f, -a + Rand(-23, 32), Rand(-8, 13), Rand(-81, -55),
                  .13f + .012f * i);
        }
        for (int i = 0; i < 10; i++)
            Cliff(spire, 8 + i * 9, 15.4f, 12.96f, -57 - i * 8, -8 + i, 149 + i * 3, .18f + i * .009f);
        // Split the skyline with inclined rock blades. Stay clear of the approach and arena.
        for (int i = 0; i < 7; i++)
        {
            float a = 282 + i * 12;
            Cliff(flow, a, 18.65f, 13.28f + .64f * Mathf.Abs(Mathf.Cos(i * 1.7f)), -a + 21 + i * 6, 5 + i, -69 + i * 3,
                  .23f);
        }
        for (int i = 0; i < 5; i++)
            Cliff(flow, 9 + i * 11, 15.39f, 12.985f, 52 - 13 * i, -8, -54 - i * 6, .185f);
        Rock ledge = new Rock();
        Vector3[] lip = { V(-15, 18, 6),      V(-9, 18, 5.7f),  V(-5.2f, 18, 6.8f),
                          V(-5.5f, 18, 8.4f), V(-11, 18, 9.6f), V(-15.2f, 18, 8) };
        ledge.Column(lip, lip.Select(v => v - V(.4f, Rand(.35f, .79f), 0)).ToArray());
        ledge.Make(bp, "WestSpur", basalt);
        Child(bp, "WestRoost", V(-6.5f, 18, 7.4f));
        Child(bp, "PerchFlight", Summit + Vector3.up * 5);
    }
    static void Begin()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        UnityEngine.Random.InitState(258);
        root = new GameObject(Id).transform;
        bp = Child(root, "Blueprint", Vector3.zero);
        Location loc = root.gameObject.AddComponent<Location>();
        loc.m_exteriorRadius = 26;
        loc.m_clearArea = true;
        loc.m_hasInterior = loc.m_noBuild = false;
        loc.m_discoverLabel = "";
        loc.m_enemyMinLevelOverride = loc.m_enemyMaxLevelOverride = -1;
    }

    public static void Outline()
    {
        Load();
        using (log = new StreamWriter(D + "check.txt") { AutoFlush = true })
        {
            Begin();
            Terrain();
            foreach (string n in reg.Keys.Where(n => n.StartsWith("GraveStone") || n == "MountainGraveStone01"))
            {
                GameObject g = U.Instantiate(Asset(n));
                log.WriteLine(n + " " + B(g) + " " + g.GetComponentInChildren<MeshRenderer>()?.sharedMaterial?.name);
                U.DestroyImmediate(g);
            }
            Material plain = new Material(Shader.Find("Standard")) { color = Color.gray };
            Checks();
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => plain).ToArray();
            foreach (LODGroup l in root.GetComponentsInChildren<LODGroup>())
                l.ForceLOD(0);
            cam = new GameObject().AddComponent<Camera>();
            width = 1200;
            heightPx = 960;
            cam.targetTexture = new RenderTexture(width, heightPx, 24);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            RenderSettings.fogDensity = 0;
            RenderSettings.fogColor = Color.white;
            Light sun = new GameObject().AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(39, 45, 0);
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.transform.position = Vector3.down * .05f;
            plane.transform.localScale = Vector3.one * 18;
            plane.GetComponent<Renderer>().sharedMaterial =
                new Material(Shader.Find("Unlit/Color")) { color = Color.white };
            Shot("main", V(1, 30, -94), V(1, 7.25f, 0), 24);
            Shot("left", V(-75, 26, -6), V(0, 8, 0), 30);
            Shot("far", V(0, 2, -60), V(0, 9, 0), 38);
            plain.color = Color.black;
            plain.SetFloat("_Glossiness", 0);
            sun.enabled = false;
            Shot("mask", V(1, 30, -94), V(1, 7.25f, 0), 24);
        }
    }
}
