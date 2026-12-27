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
                float shade = i < 32 ? .09f : i < 64 ? .26f : i < 96 ? .48f : .72f;
                float strength =
                    Mathf.Pow(1 - h, 2.1f) * Mathf.Clamp01(.14f + fissure * fissure * 1.47f) * (1.15f - shade * .71f);
                tint.SetPixel(i, j,
                              Color.Lerp(new Color(.078f, .027f, .052f, shade), new Color(1, .53f, .025f, 1),
                                         Mathf.Sqrt(strength)));
            }
        tint.Apply();
        Material reflected = new Material(Shader.Find(
            "Unlit/Transparent")) { name = "LavaLight", mainTexture = Keep(tint, Folder + "/ReflectedHeat.asset") };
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
                if (Mathf.Abs(n.y) > .73f)
                    continue;
                Vector3 lift = n * .012f;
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
        P("AshlandsTree4", -14.4f, 15.95f, 7, 63, 0, 6, .43f);
        P("Ashlands_Pillar4_tip_broken1", -14.77f, H + .18f, 2.83f, 23);
        P("Ashlands_Pillar4_tip_broken2", -14.71f, H + .48f, .24f, 87, 0, 88);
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
        seams = Keep(seams, Folder + "/Fissures.mat");
        scuff.Make(bp, "Fractures", seams, false);
        Rock rubble = new Rock();
        for (int i = 0; i < 90; i++)
        {
            float a = Rand(122, 358);
            Vector3 p = RayAt(a, Rand(13.1f, 15.05f), H - .13f);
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
            Vector3 p = RayAt(a, Rand(9.4f, 14.22f), H + .004f);
            Vector3[] rim = Enumerable.Range(0, 8)
                                .Select(j => p + Quaternion.Euler(0, -a, 0) *
                                                     Vector3.Scale(RayAt(j * 45, Rand(.22f, 1), 0), V(1, 0, .32f)))
                                .ToArray();
            for (int j = 0; j < 8; j++)
                ash.Tri(p, rim[(j + 1) % 8], rim[j]);
        }
        Material dust = new Material(Shader.Find("Standard")) { name = "Ash", color = new Color(.115f, .102f, .12f) };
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
                Vector3 pos = p + V(0, .039f + .056f * j, -.66f);
                Quaternion rot = Quaternion.Euler(0, j == 0 ? 26 : -26, 90);
                Vector3[] ring = Enumerable.Range(0, 6).Select(k => rot * RayAt(60 * k, .029f, 0)).ToArray();
                Vector3 end = rot * Vector3.up * .365f;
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
            Vector3[] ring = Enumerable.Range(0, 6).Select(k => rot * RayAt(60 * k, .028f, 0)).ToArray();
            bones.Column(ring.Select(v => pos + v + rot * Vector3.up * .22f).ToArray(),
                         ring.Select(v => pos + v - rot * Vector3.up * .22f).ToArray());
        }
        Material ivory = new Material(Shader.Find("Standard")) { name = "Ivory", color = new Color(.83f, .77f, .65f) };
        ivory.SetFloat("_Glossiness", .08f);
        bones.Make(bp, "Remains", Keep(ivory, Folder + "/Ivory.mat"), false);
        Rock edge = new Rock();
        Rock joints = new Rock();
        for (int i = 0; i < 5; i++)
        {
            Vector3 start = Turns[i], dir = Turns[i + 1] - start;
            dir.y = 0;
            float length = dir.magnitude;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            // Broken lips outside the tested two-metre strip.
            for (int j = 0; j < 18; j++)
            {
                float u = (j + .5f) / 18;
                float distance = (length - 2 * Flat) * u;
                float drift = j < 3 || j > 14 ? 1.14f : 1.34f;
                Vector3 c =
                    start + dir * (Flat + distance) + Vector3.up * (2.6f * u) + side * drift * (dir.x > 0 ? 1 : -1);
                float size = Rand(.11f, .28f);
                Vector3[] crown =
                    Enumerable.Range(0, 5)
                        .Select(k =>
                                {
                                    Vector3 v = RayAt(k * 72 + j * 23, size * Rand(.7f, 1.08f), Rand(-.055f, .095f));
                                    v.y += Vector3.Dot(dir, v) * 2.6f / (length - 2 * Flat);
                                    return c + v;
                                })
                        .ToArray();
                edge.Column(crown,
                            crown.Select(v => Vector3.Lerp(v, c, .33f) - Vector3.up * Rand(.36f, .91f)).ToArray());
            }
            for (int j = 0; j < 7; j++)
            {
                Vector3 c = start + dir * (Flat + j * (length - 2 * Flat) / 6) + Vector3.up * (.015f + j * 2.6f / 6);
                Vector3 span = side * (j == 0 || j == 6 ? 1.05f : 1.18f);
                joints.Tri(c - span, c + dir * .045f + Vector3.up * .028f, c + span);
            }
            for (int j = -1; j <= 1; j += 2)
            {
                Vector3 c = Turns[i + 1] + V(j * .64f, .014f, 0);
                joints.Quad(c + V(-.026f, 0, -1.22f), c + V(-.04f, 0, 1.28f), c + V(.018f, 0, 1.32f),
                            c + V(.042f, 0, -1.22f));
            }
        }
        edge.Make(bp, "EdgeChips", basalt, false);
        joints.Make(bp, "Joints", seams, false);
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
