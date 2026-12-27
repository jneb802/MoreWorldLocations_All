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
    static readonly Vector3[] Turns = { V(5, 0, -22),    V(16, 2.6f, -18),     V(12.3f, 5.2f, -12.3f),
                                        V(21, 7.8f, -9), V(17.65f, 10.4f, -3), V(21, 13, 3.4f) };
    const float Flat = 1.56f;
    static Vector3 Route(float t, float offset = 0)
    {
        int i = Mathf.Min(4, (int)t);
        Vector3 delta = Turns[i + 1] - Turns[i];
        delta.y = 0;
        float length = delta.magnitude;
        float u = (t - i) * length;
        return Turns[i] + delta.normalized * u + Vector3.Cross(Vector3.up, delta.normalized) * offset +
               Vector3.up * (2.6f * Mathf.InverseLerp(Flat, length - Flat, u));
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
        // Recess the backing rock beneath the exposed column faces.
        for (int i = 0; i < 5; i++)
        {
            Vector3 a0 = Turns[i], b0 = Turns[i + 1];
            for (int j = 0; j < 6; j++)
            {
                Vector3 p = Vector3.Lerp(a0, b0, j / 6f), q = Vector3.Lerp(a0, b0, (j + 1) / 6f);
                float start = i == 0 ? 0 : i == 1 ? 4 : 9;
                float h = Mathf.Max(-.22f, p.y - 1.85f), end = Mathf.Max(-.22f, q.y - 1.85f);
                Vector3[] slab = { V(start, h, p.z), V(p.x, h, p.z), V(q.x, end, q.z), V(start, end, q.z) };
                wall.Column(slab, slab.Select(v => V(v.x, -2, v.z)).ToArray());
            }
        }
        // Coarse slanted fractures separated by recessed stone.
        UnityEngine.Random.State prior = UnityEngine.Random.state;
        // Long skewed faces on a broken hexagonal footprint.
        float[] widths = { 3.45f, 4.05f, 3.15f, 4.65f, 3.7f, 4.25f, 3.5f };
        float[] levels = { 9.1f, 11.2f, 7.7f, 10.8f, 8.7f, 11.1f, 9.9f };
        for (int i = 0; i < 7; i++)
        {
            float az = -69 + 13.8f * i;
            float w = widths[i] * .5f;
            Vector3 radial = RayAt(az, 1, 0), tangent = RayAt(az + 90, 1, 0);
            Vector3 p = RayAt(az, i == 6 ? 17.2f : 18.9f + Rand(-.4f, .8f), levels[i]);
            float tilt = Rand(.29f, .64f);
            Vector3 Cut(float u, float depth) =>
                p + tangent * (w * u) + radial * depth + Vector3.up * (u * w * tilt - depth * .51f);
            Vector3[] top = { Cut(-1, .53f),     Cut(.65f, 1.27f),  Cut(1, .78f),
                              Cut(.95f, -1.24f), Cut(-.4f, -1.61f), Cut(-.95f, -.9f) };
            Vector3 foot = radial * Rand(1.25f, 2.65f) - tangent * Rand(1.5f, 3.28f);
            wall.Column(top, top.Select(v => V(v.x, -1.6f, v.z) + foot).ToArray());
        }
        UnityEngine.Random.state = prior;
        // Fill the backs of the two fractured seams below their lips.
        Shaft(wall, V(-15.92f, 12.98f, -8.4f), V(-17.65f, -1.5f, -8.25f), 1.55f, 5);
        Shaft(wall, V(-19.28f, 4.28f, -8.3f), V(-20, -1.5f, -8.7f), 1.03f, 13);
        Shaft(wall, V(1.33f, 12.75f, -16.61f), V(.1f, 7, -17), 1.08f, 8);
        UnityEngine.Random.state = prior;
        // Flush interlocking crowns obscure the floor seam. Keep the fight surface level.
        for (int i = 0; i < 38; i++)
        {
            float bearing = 3 + i * 9.45f;
            float radius = Rand(.91f, 1.55f);
            Vector3 p = RayAt(bearing, 14.05f + Rand(-.35f, .47f), H + .001f);
            Shaft(wall, p, p - Vector3.up * 1.25f, radius, 0);
        }
        UnityEngine.Random.state = prior;
        wall.Make(bp, "Basalt", basalt);
        void Block(Vector3[] cap)
        {
            Vector3 center = cap.Aggregate(Vector3.zero, (p, q) => p + q) / cap.Length;
            Vector3 lean = V(.105f * center.y, 0, -.04f * center.y);
            trail.Column(cap, cap.Select(v => V(v.x, -1.45f, v.z) + lean).ToArray());
        }
        for (int i = 0; i <= 5; i++)
        {
            Vector3 center = Turns[i];
            for (int j = 0; j < 3; j++)
            {
                float l = -1.92f + j * 1.28f, r = l + 1.278f;
                List<Vector3> cap =
                    new List<Vector3> { center + V(l, 0, -1.86f), center + V((l + r) / 2, 0, -Rand(1.9f, 2.12f)),
                                        center + V(r, 0, -1.86f), center + V(r, 0, 1.88f), center + V(l, 0, 1.88f) };
                foreach (int next in new[] { i - 1, i + 1 })
                {
                    if (next < 0 || next > 5)
                        continue;
                    Vector3 outward = Turns[next] - center;
                    outward.y = 0;
                    outward.Normalize();
                    List<Vector3> cut = new List<Vector3>();
                    for (int k = 0; k < cap.Count; k++)
                    {
                        Vector3 v = cap[k], u = cap[(k + 1) % cap.Count];
                        float dv = Vector3.Dot(v - center, outward) - Flat,
                              du = Vector3.Dot(u - center, outward) - Flat;
                        if (dv <= 0)
                            cut.Add(v);
                        if (dv * du < 0)
                            cut.Add(Vector3.Lerp(v, u, dv / (dv - du)));
                    }
                    cap = cut;
                }
                if (cap.Count >= 3)
                    Block(cap.ToArray());
            }
            if (i == 5)
                break;
            Vector3 dir = Turns[i + 1] - center;
            dir.y = 0;
            float length = dir.magnitude;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (int j = 0; j < 6; j++)
            {
                Vector3 p = center + dir * (Flat + j * (length - 2 * Flat) / 6) + Vector3.up * (j * 2.6f / 6);
                Vector3 q = p + dir * ((length - 2 * Flat) / 6) + Vector3.up * (2.6f / 6);
                float r = j == 0 || j == 5 ? 1.09f : Rand(1.22f, 1.45f);
                Block(new[] { p - side * r, p + side * r, (p + q) * .5f + side * (r + .095f), q + side * r,
                              q - side * r, (p + q) * .5f - side * (r + .08f) });
            }
        }
        for (int j = 0; j < 6; j++)
        {
            float x = 12 + j * 1.52f;
            Block(new[] { V(x, H, 2.75f), V(x + 1.52f, H, 2.75f), V(x + 1.52f, H, 4.9f), V(x, H, 4.9f) });
        }
        // Continue the last flight inwards to close the pocket under the summit.
        Vector3 along = Turns[5] - Turns[4];
        along.y = 0;
        along.Normalize();
        Vector3 inner = Vector3.Cross(along, Vector3.up);
        Vector3 lo = Turns[4] + along * Flat, hi = Turns[5] - along * Flat;
        Block(new[] { lo + inner * 5, lo, hi, hi + inner * 5 });
        Block(new[] { V(14, 10.4f, -2.4f), V(17.6f, 10.4f, -2.4f), V(17.6f, 10.4f, 1), V(14, 10.4f, 1) });
        prior = UnityEngine.Random.state;
        for (int turn = 1; turn <= 5; turn++)
        {
            Vector3 center = Turns[turn];
            float outward = turn % 2 == 1 ? 90 : -90;
            for (int k = -3; k <= 3; k++)
            {
                float az = outward + k * 27 + Rand(-4, 4);
                float radius = Rand(.61f, 1.02f);
                float drop = Rand(.42f, 1.68f);
                Vector3 top = center + RayAt(az, 1.91f, -drop);
                Vector3 bottom = center + RayAt(az, 2.18f + .102f * center.y, -center.y - 1.6f);
                Shaft(trail, top, bottom, radius, 16);
            }
        }
        UnityEngine.Random.state = prior;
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
        Shaft(horn, V(-14.05f, 16.35f, 6.9f), V(-14.65f, 12, 6.9f), 1.37f, 6);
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
            Shot("far", V(0, 2, -60), V(0, 9, 0), 43);
            plain.color = Color.black;
            plain.SetFloat("_Glossiness", 0);
            sun.enabled = false;
            Shot("mask", V(1, 29, -94), V(1, 6.65f, 0), 23.5f);
            U.DestroyImmediate(plane);
            Checks();
        }
    }
}
