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
    // Bake the short falloff from the lava into a transparent pass on the lower faces.
    // Keep the game's rock texture and its metre projection intact underneath.
    static void LavaReflect()
    {
        Texture2D tint = new Texture2D(128, 128, TextureFormat.RGBA32, false) { name = "ReflectedHeat",
                                                                                wrapModeV = TextureWrapMode.Clamp };
        for (int i = 0; i < 128; i++)
            for (int j = 0; j < 128; j++)
            {
                float h = j / 127f;
                float fissure = Mathf.PerlinNoise(i * .12f, j * .032f) + .29f * Mathf.PerlinNoise(i * .47f, j * .19f);
                float strength = Mathf.Pow(1 - h, 3.5f) * Mathf.Clamp01(.08f + fissure * fissure);
                tint.SetPixel(i, j, new Color(1, .39f + .23f * strength, .055f, strength));
            }
        tint.Apply();
        Material reflected = new Material(Shader.Find("Legacy Shaders/Particles/Additive")) {
            name = "LavaLight", mainTexture = Keep(tint, Folder + "/ReflectedHeat.asset")
        };
        reflected.SetColor("_TintColor", new Color(1, 1, 1, .83f));
        Rock bounce = new Rock();
        foreach (MeshFilter f in bp.GetComponentsInChildren<MeshFilter>())
        {
            if (f.name == "Table")
                continue;
            Vector3[] vs = f.sharedMesh.vertices;
            for (int i = 0; i < vs.Length; i += 3)
            {
                Vector3 a = vs[i], b = vs[i + 1], c = vs[i + 2];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (Mathf.Abs(n.y) > .73f || Mathf.Min(a.y, b.y, c.y) > 3.65f)
                    continue;
                Vector3 lift = n * .009f;
                bounce.Tri(a + lift, b + lift, c + lift);
            }
        }
        bounce.HeatUV();
        Transform glow = bounce.Make(bp, "LavaLight", Keep(reflected, Folder + "/LavaLight.mat"), false);
        glow.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        log.WriteLine($"Reflected light triangles {glow.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3}");
    }
    static void Dress()
    {

        LavaReflect();
        foreach (Vector3 point in new[] { V(-21, .4f, -10), V(-15, .45f, -17), V(-7, .2f, -22), V(1, .3f, -21),
                                          V(14, .25f, -20), V(22, .22f, -10) })
        {
            Light l = Child(bp, "LavaBounce", point).gameObject.AddComponent<Light>();
            l.color = new Color(1, .36f, .06f);
            l.intensity = 2.45f;
            l.range = 7.2f;
            l.renderMode = LightRenderMode.Auto;
        }
        P("AshlandsTree4", -14.4f, 15.95f, 7, 108, 0, 6, .43f);
        P("Ashlands_Pillar4_tip_broken1", -13.77f, H + .18f, 5.85f, 23);
        P("Ashlands_Pillar4_tip_broken2", -14.55f, H + .48f, 2.05f, 87, 0, 88);
        P("Skull1", -7, 18.18f, 7.3f, 24);
        Rock scuff = new Rock();
        for (int i = 0; i < 46; i++)
        {
            float a = Rand(0, 360);
            Vector3 p = RayAt(a, Rand(10.9f, 14.16f), H + .008f);
            for (int j = 0; j < 5; j++)
            {
                Vector3 q = p + RayAt(a + Rand(82, 146), Rand(.17f, .43f), 0);
                scuff.Tri(p, q, p + RayAt(a, Rand(.02f, .075f), 0));
                p = q;
            }
        }
        Material seams =
            new Material(Shader.Find("Standard")) { name = "Fissures", color = new Color(.082f, .065f, .078f) };
        scuff.Make(bp, "Fractures", Keep(seams, Folder + "/Fissures.mat"), false);
        Rock rubble = new Rock();
        for (int i = 0; i < 90; i++)
        {
            float a = Rand(122, 358);
            Vector3 p = RayAt(a, Rand(14.32f, 15.05f), H - .13f);
            float r = i < 3 ? .63f : Rand(.08f, .33f);
            if (i < 3)
                p = RayAt(231 + i * 5, 14.6f, H - .2f);
            Vector3[] ring = Enumerable.Range(0, 5).Select(j => p + RayAt(72 * j + i, r, 0)).ToArray();
            rubble.Column(
                ring.Select(v => Vector3.Lerp(v, p, .32f) + Vector3.up * (.15f + r * Rand(.27f, .81f))).ToArray(),
                ring);
        }
        // Broken edges and thin ash deposits follow the walking surfaces.
        Rock ash = new Rock();
        for (int i = 0; i < 98; i++)
        {
            float a = Rand(0, 360);
            Vector3 p = RayAt(a, Rand(11.4f, 14.05f), H + .004f);
            Vector3[] rim = Enumerable.Range(0, 8)
                                .Select(j => p + Quaternion.Euler(0, -a, 0) *
                                                     Vector3.Scale(RayAt(j * 45, Rand(.22f, 1), 0), V(1, 0, .32f)))
                                .ToArray();
            for (int j = 0; j < 8; j++)
                ash.Tri(p, rim[(j + 1) % 8], rim[j]);
        }
        Material dust = new Material(Shader.Find("Standard")) { name = "Ash", color = new Color(.31f, .265f, .27f) };
        dust.SetFloat("_Glossiness", 0);
        ash.Make(bp, "AshDrifts", Keep(dust, Folder + "/Ash.mat"), false);
        rubble.Make(bp, "Scree", basalt, false);
        GameObject stone = BuildGrave();
        Rock bones = new Rock();
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = Grave(i);
            Transform t = ((GameObject)PrefabUtility.InstantiatePrefab(stone, bp)).transform;
            t.position = p;
            t.rotation = Quaternion.LookRotation(Summit - p);
            t.name = "Soul" + (i + 1);
            Vector3 q = p + V(i == 1 ? -.69f : .66f, 0, -.37f);
            P("Skull1", q.x, H - .04f, q.z, 112 * i);
            for (int j = 0; j < 2; j++)
            {
                Vector3 pos = p + V(0, .079f + .108f * j, -.79f);
                Quaternion rot = Quaternion.Euler(0, j == 0 ? 26 : -26, 90);
                Vector3[] ring = Enumerable.Range(0, 6).Select(k => rot * RayAt(60 * k, .058f, 0)).ToArray();
                Vector3 end = rot * Vector3.up * .55f;
                bones.Column(ring.Select(v => pos + end + v).ToArray(), ring.Select(v => pos - end + v).ToArray());
                foreach (int s in new[] { -1, 1 })
                    bones.Column(ring.Select(v => pos + s * end + v * 1.7f + end * .12f).ToArray(),
                                 ring.Select(v => pos + s * end + v * 1.7f - end * .12f).ToArray());
            }
        }
        for (int j = 0; j < 7; j++)
        {
            Vector3 pos = V(-7 + Rand(-.6f, .6f), 18.30f, 7.5f + Rand(-.35f, .35f));
            Quaternion rot = Quaternion.Euler(0, 53 * j, 90);
            Vector3[] ring = Enumerable.Range(0, 6).Select(k => rot * RayAt(60 * k, .05f, 0)).ToArray();
            bones.Column(ring.Select(v => pos + v + rot * Vector3.up * .31f).ToArray(),
                         ring.Select(v => pos + v - rot * Vector3.up * .31f).ToArray());
        }
        Material ivory = new Material(Shader.Find("Standard")) { name = "Ivory", color = new Color(.83f, .77f, .65f) };
        ivory.SetFloat("_Glossiness", .08f);
        bones.Make(bp, "Remains", Keep(ivory, Folder + "/Ivory.mat"), false);
        Rock chips = new Rock();
        for (int j = 0; j < 75; j++)
        {
            float t = (j + .35f) / 15;
            int run = (int)t;
            float w = run == 0 ? 3.15f : run == 2 ? 2.85f : 2.1f;
            float x = j % 3 == 0 ? -.84f * w : w;
            Vector3 p = Route(t, x + Rand(-.15f, .18f));
            float r = Rand(.18f, .53f);
            Vector3[] cap = Enumerable.Range(0, 5)
                                .Select(k =>
                                        {
                                            Vector3 offset =
                                                RayAt(72 * k + j * 31, r * Rand(.76f, 1.07f), Rand(-.09f, .16f));
                                            offset.y += offset.z * 2.6f / 4.42f;
                                            return p + offset;
                                        })
                                .ToArray();
            chips.Column(cap, cap.Select(v => v - Vector3.up * .67f).ToArray());
        }
        chips.Make(bp, "LedgeChips", basalt, false);
    }
    public static void Build()
    {
        Load();
        save = true;
        using (log = new StreamWriter(D + "check.txt") { AutoFlush = true })
        {
            Begin();
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(Dir, Id + "_Parts");
            Terrain();
            Dress();
            string path = Dir + "/" + Id + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            AssetDatabase.SaveAssets();
            U.DestroyImmediate(root.gameObject);
            root = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)))
                       .transform;
            bp = root.Find("Blueprint");
            for (int i = 1; i <= 3; i++)
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(bp.Find("Soul" + i)) != GravePath)
                    throw new Exception("grave link");
            AssetDatabase.ExportPackage(
                AssetDatabase.GetDependencies(path, true).Where(p => p == path || p.StartsWith(Folder + "/")).ToArray(),
                D + Id + ".unitypackage", ExportPackageOptions.Default);
            Checks();
            Pictures("hero");
            log.WriteLine("DONE");
        }
    }
}
