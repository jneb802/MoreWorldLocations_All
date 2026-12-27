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

    static readonly Vector3[] Slabs = { V(3, 0, -22), V(4, 0, -23), V(6, 0, -22), V(5, 0, -21) };
    const float H = 13, First = 0, Last = 5;
    static readonly float[] Turns = { 5, 14.5f, 10.95f, 19, 16.9f, 19 };
    static Vector3 Route(float t, float offset = 0)
    {
        int i = Mathf.Min(4, (int)t);
        float u = t - i;
        return V(Mathf.Lerp(Turns[i], Turns[i + 1], u) + offset, 2.6f * t, -22 + 4.42f * t);
    }
    static Material basalt;
    static Vector3 Summit => Vector3.up * H;
    static Vector3 Grave(int i) => RayAt(new[] { -45, 51, 147 }[i], 9, H);
    static void Shaft(Rock part, Vector3 cap, Vector3 foot, float radius, float tilt)
    {
        int sides = UnityEngine.Random.Range(5, 7);
        float turn = Rand(0, 70), flare = Rand(.87f, 1.13f);
        Vector3 slope = RayAt(Rand(0, 360), Mathf.Tan(tilt * Mathf.Deg2Rad), 0);
        Vector3[] ring = Enumerable.Range(0, sides)
                             .Select(i => RayAt(turn + i * 360f / sides + Rand(-6, 6), radius * Rand(.92f, 1.05f), 0))
                             .ToArray();
        part.Column(ring.Select(v => cap + v + Vector3.up * Vector3.Dot(slope, v)).ToArray(),
                    ring.Select(v => foot + v * flare).ToArray());
    }
    static void Terrain()
    {
        basalt = Asset("cliff_ashlands5").GetComponentInChildren<MeshRenderer>().sharedMaterial;
        Rock table = new Rock(), wall = new Rock(), trail = new Rock(), low = new Rock(), horn = new Rock();
        Vector3[] rim = Enumerable.Range(0, 36).Select(i => RayAt(i * 10, 14.65f, H)).ToArray();
        table.Column(rim, rim.Select(v => v * 1.045f - Vector3.up * 15).ToArray());
        table.Make(bp, "Table", basalt);
        // Overlapping crowns cover the structural floor at its full perimeter.
        float a = 0;
        while (a < 360)
        {
            int cluster = UnityEngine.Random.Range(3, 8);
            float lean = Rand(2.1f, 3.45f), depth = Rand(15.1f, 16.65f), skew = Rand(-12, -4);
            for (int j = 0; j < cluster && a < 360; j++)
            {
                bool path = a >= 4 && a <= 123;
                float r = Rand(.91f, 1.46f), d = path ? 14.94f : Mathf.Max(14.33f + r, depth + Rand(-.29f, .29f));
                Vector3 p = RayAt(a, d, H + Rand(-.21f, .22f));
                Shaft(wall, p, RayAt(a + skew, d + (path ? .13f : lean), -1.6f), path ? .79f : r,
                      path ? 6 : Rand(6, 18));
                if (!path)
                {
                    Shaft(wall, RayAt(a + 1.3f, 15.1f, H - .08f), RayAt(a - 5, 16, -2), 1.06f, 8);
                    if (j == 1)
                        Shaft(wall, RayAt(a, d + .63f, H + Rand(.36f, .97f)), RayAt(a + skew, d + lean, -2), .91f, 17);
                }
                a += path ? 4.1f : Rand(4, 5.3f);
            }
        }
        foreach (float bearing in new[] { -12, -35, -61, -84, -113, 209, 175, 139 })
        {
            float reach = Rand(18.6f, 20.7f), height = Rand(6.2f, 11.75f);
            for (int j = -2; j <= 2; j++)
            {
                float az = bearing + j * 3.9f;
                float y = height - Rand(.86f, 1.74f) * Mathf.Abs(j);
                Shaft(wall, RayAt(az, reach - Rand(.32f, 1.7f), y), RayAt(az - 5, reach + 1.85f, -1.4f),
                      Rand(.81f, 1.44f), Rand(7, 20));
            }
        }
        for (int i = 0; i < 30; i++)
        {
            float az = 124 + i * 8;
            Shaft(wall, RayAt(az, 16.3f, Rand(7, 12.2f)), RayAt(az - 5, 19.6f, -2), Rand(.8f, 1.35f), Rand(9, 19));
        }
        // Interlock the buttresses with the back of the switchbacks.
        foreach (Vector3 p in new[] { V(-18.85f, 3, -5.25f), V(-17, 9, -5.55f) })
            Shaft(wall, p, p + V(-1.1f, -p.y - 1, -.3f), 1.28f, 14);
        for (int i = 0; i < 6; i++)
        {
            float x = i * 1.35f;
            float y = 12.63f - Rand(.1f, 1.1f);
            Shaft(wall, V(x, y, -15.2f + x * .33f), V(x - 1, -2, -18.3f + x * .29f), 1.29f, 14);
            Shaft(wall, V(x - .58f, y - Rand(2, 6), -17 + x * .29f), V(x - 1.5f, -2, -20 + x * .26f), 1.36f, 18);
        }
        for (int j = 0; j < 20; j++)
        {
            Vector3 p = Route(j * .25f), q = Route((j + 1) * .25f);
            float x = j < 9 ? 0 : 9;
            Vector3[] cap = { V(x, p.y, p.z), p, q, V(x, q.y, q.z) };
            wall.Column(cap.Select(v => v - Vector3.up * .07f).ToArray(), cap.Select(v => V(v.x, -2, v.z)).ToArray());
        }
        for (int i = 0; i < 9; i++)
        {
            Vector3 p = V(i * 1.12f, i < 3 ? Rand(.6f, 1.6f) : .14f, -20.2f + Mathf.Abs(i - 4) * .29f);
            Shaft(wall, p, p + V(-.5f, -3, -.93f), 1.18f, 12);
        }
        wall.Make(bp, "Basalt", basalt);
        for (int i = 0; i < 5; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                float t = i + j * .25f;
                Vector3 p = Route(t), q = Route(t + .25f);
                float w = i == 0 ? 3.15f : i == 2 ? 2.85f : 2.1f;
                float inside = i == 0 ? 3.05f : i == 2 ? 2.8f : 2.12f;
                Vector3[] cap = { p - Vector3.right * inside, p + Vector3.right * w,
                                  (q + p) * .5f + Vector3.right * (w + Rand(.21f, .69f)), q + Vector3.right * w,
                                  q - Vector3.right * inside };
                trail.Column(cap, cap.Select(v => V(v.x + .045f * v.y, -1.4f, v.z - .06f * v.y)).ToArray());
                // Outer broken column fronts below the walking strip.
                Vector3 c = p + V(w + .1f, -Rand(.45f, 1.45f), 0);
                if (i == 1 && j == 3)
                    c.y -= .68f;
                if (i >= 1)
                    Shaft(trail, c, V(c.x + 1, -1, c.z - .9f), .93f, 13);
            }
        }
        Vector3[] exit = { V(14, 13, .1f), V(21.1f, 13, .1f), V(21, 13, 2), V(18, 13, 3), V(14, 13, 2) };
        trail.Column(exit, exit.Select(v => v - Vector3.up * 14).ToArray());
        trail.Make(bp, "Ascent", basalt);
        for (int row = -1; row <= 1; row++)
            for (int i = -2; i <= 2; i++)
            {
                Vector3 p = V(4.8f + i * 1.36f + .45f * row, 0, -22.1f + row * 1.22f);
                Shaft(low, p, p - Vector3.up * 2, 1.21f, 0);
            }
        low.Make(bp, "Shore", basalt);
        for (int i = -3; i <= 3; i++)
        {
            Vector3 p = RayAt(243 + 5 * i, 16.5f, 0);
            Shaft(horn, p + V(3.65f, 18.45f - Mathf.Abs(i) * .82f, 0), p + V(-2, -2, .5f), 1.48f, Rand(6, 12));
        }
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = V(-9.4f + i * 1.13f, 18.42f - .09f * i, 7.1f + Rand(-.22f, .22f));
            Shaft(horn, p, p - V(2.1f, 4.75f - i * .93f, 0), 1.43f, 6);
        }
        horn.Make(bp, "WestSpur", basalt);
        Child(bp, "WestRoost", V(-6.5f, 18.2f, 7.1f));
        Child(bp, "PerchFlight", Summit + Vector3.up * 5);
        log.WriteLine("BODY triangles " +
                      bp.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3) +
                      " convex " + bp.GetComponentsInChildren<MeshCollider>().Count(m => m.convex));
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
            Material plain = new Material(Shader.Find("Standard")) { color = Color.gray };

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
            Shot("main", V(1, 29, -94), V(1, 6.65f, 0), 23.5f);
            Shot("left", V(-75, 26, -6), V(0, 8, 0), 30);
            Shot("far", V(0, 2, -60), V(0, 9, 0), 38);
            plain.color = Color.black;
            plain.SetFloat("_Glossiness", 0);
            sun.enabled = false;
            Shot("mask", V(1, 29, -94), V(1, 6.65f, 0), 23.5f);
            U.DestroyImmediate(plane);
            Checks();
        }
    }
}
