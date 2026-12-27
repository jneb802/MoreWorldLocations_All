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
    static float H;
    static Material basalt;
    static Vector3 Summit => Vector3.up * H;
    static Vector3 Grave(int i) => RayAt(new[] { -45, 51, 147 }[i], 9, H);
    const float First = 12, Last = 104;
    static float Elevation(float a) => Mathf.Lerp(0, H, Mathf.InverseLerp(First, Last, a));
    static void Terrain(bool high)
    {
        H = high ? 13 : 8;
        basalt = Asset("cliff_ashlands5").GetComponentInChildren<MeshRenderer>().sharedMaterial;
        Rock shelf = new Rock(), mesa = new Rock(), trail = new Rock();
        List<Vector3> crown = new List<Vector3>(), foot = new List<Vector3>(), baseRim = new List<Vector3>();
        for (int i = 0; i < 90; i++)
        {
            float angle = 4 * i;
            bool path = angle >= 8 && angle <= 116;
            float r = path ? 15.45f : Rand(15.3f, 16.65f);
            crown.Add(RayAt(angle, r, H));
            foot.Add(RayAt(angle - (path ? 0 : 6), path ? 15.45f : Rand(16.3f, 17.35f), -.6f));
            baseRim.Add(RayAt(angle, Rand(22.9f, 23.65f), 0));
        }
        mesa.Column(crown.ToArray(), foot.ToArray());
        shelf.Column(baseRim.ToArray(), baseRim.Select(p => p * 1.02f - Vector3.up * 3).ToArray());
        shelf.Make(bp, "Shore", basalt);
        mesa.Make(bp, "Table", basalt);
        // Extend each tread into the cliff. The top four metres are a level landing.
        Vector3 Bottom(Vector3 v) => V(v.x, -.45f, v.z);
        Vector3 inner = Vector3.zero, outer = inner;
        for (int i = 0; i <= 26; i++)
        {
            float a = First + 4 * i, y = Elevation(a);
            float r = 18.85f + Rand(-.13f, .13f) + (high ? 1.95f * Mathf.Max(0, 1 - Mathf.Abs(i % 8 - 4) * .5f) : 0);
            Vector3 l = RayAt(a, 14.95f, y), p = RayAt(a, r, y);
            if (i > 0)
            {
                trail.Quad(inner, l, p, outer);
                trail.Quad(Bottom(outer), outer, p, Bottom(p));
                trail.Quad(inner, Bottom(inner), Bottom(l), l);
                trail.Quad(Bottom(inner), Bottom(outer), Bottom(p), Bottom(l));
            }
            else
                trail.Quad(l, p, Bottom(p), Bottom(l));
            inner = l;
            outer = p;
        }
        trail.Quad(outer, inner, Bottom(inner), Bottom(outer));
        trail.Make(bp, "Ascent", basalt);
        Rock peak = new Rock();
        for (int i = 0; i < 5; i++)
        {
            float a = 238 + 4 * i;
            Vector3 at = RayAt(a, 16, H);
            Vector3 lip = at + V(high ? 3.95f : 1, high ? 5.15f - i * .29f : 2.7f, .5f);
            Vector3[] ring = Enumerable.Range(0, 7).Select(j => RayAt(j * 360f / 7, 1.35f, 0)).ToArray();
            peak.Column(ring.Select(v => lip + v + Vector3.up * Rand(-.17f, .17f)).ToArray(),
                        ring.Select(v => at + v * 1.15f - Vector3.up * 2.7f).ToArray());
        }
        Vector3[] ledge = { V(-12, H + 5.3f, 7),   V(-9, H + 5.3f, 5.6f), V(-5.7f, H + 5.3f, 6.75f),
                            V(-5.2f, H + 5.3f, 8), V(-9, H + 5.3f, 9.4f), V(-11.5f, H + 5.3f, 9) };
        peak.Column(ledge, ledge.Select(v => v - V(.28f, Rand(.28f, .62f), 0)).ToArray());
        peak.Make(bp, "WestSpur", basalt);
        Child(bp, "WestRoost", V(-6.5f, H + 5.3f, 7.4f));
        Child(bp, "PerchFlight", Summit + Vector3.up * 5);
    }
    static void Begin()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        UnityEngine.Random.InitState(258);
        root = new GameObject(Id).transform;
        bp = Child(root, "Blueprint", Vector3.zero);
        Location loc = root.gameObject.AddComponent<Location>();
        loc.m_exteriorRadius = 25;
        loc.m_clearArea = true;
        loc.m_hasInterior = loc.m_noBuild = false;
        loc.m_discoverLabel = "";
        loc.m_enemyMinLevelOverride = loc.m_enemyMaxLevelOverride = -1;
    }
    public static void Blocks()
    {
        Load();
        using (log = new StreamWriter(D + "check.txt") { AutoFlush = true })
        {
            foreach (bool high in new[] { false, true })
            {
                Begin();
                Terrain(high);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = Grave(i);
                    P("GraveStone_CharredFaderLocation", v.x, H, v.z);
                }
                Pictures(high ? "high" : "low");
            }
            log.WriteLine("DONE");
        }
    }
}
