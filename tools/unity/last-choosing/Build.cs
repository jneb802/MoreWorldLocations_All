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
    static void Dress()
    {

        P("AshlandsTree4", -14.4f, 16.55f, 7, 64, 0, 6, .43f);
        P("Ashlands_Pillar4_tip_broken1", -13.77f, H + .18f, 5.85f, 23);
        P("Ashlands_Pillar4_tip_broken2", -14.55f, H + .48f, 2.05f, 87, 0, 88);
        P("Skull1", -7, 18, 7.3f, 24);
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
        for (int i = 0; i < 7; i++)
            for (int j = 0; j < 9; j++)
            {
                float a = First + 17 * i + Rand(-1.95f, 1.95f);
                Vector3 p = RayAt(a, Lane(a) + Rand(1.98f, 2.54f), H * i / 6 - .15f);
                float r = Rand(.16f, .4f);
                Vector3[] ring = Enumerable.Range(0, 5).Select(k => p + RayAt(k * 72 + j * 33, r, 0)).ToArray();
                rubble.Column(ring.Select(v => Vector3.Lerp(v, p, .22f) + Vector3.up * Rand(.15f, .32f)).ToArray(),
                              ring);
            }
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
            for (int j = 0; j < 2; j++)
            {
                Vector3 q = p + t.right * (.4f + j * .24f) + t.forward * (.2f + .23f * Mathf.Sin(j * 4));
                P("Skull1", q.x, H - .04f, q.z, 112 * i + j * 90);
            }
            for (int j = 0; j < 6; j++)
            {
                Vector3 pos = p + t.right * Rand(.27f, 1.05f) + t.forward * Rand(.1f, .64f) + Vector3.up * .038f;
                Quaternion rot = Quaternion.Euler(0, Rand(0, 180), 90);
                Vector3[] ring = Enumerable.Range(0, 6).Select(k => rot * RayAt(60 * k, .035f, 0)).ToArray();
                Vector3 end = rot * Vector3.up * Rand(.16f, .33f);
                bones.Column(ring.Select(v => pos + end + v).ToArray(), ring.Select(v => pos - end + v).ToArray());
                foreach (int s in new[] { -1, 1 })
                    bones.Column(ring.Select(v => pos + s * end + v * 1.7f + end * .12f).ToArray(),
                                 ring.Select(v => pos + s * end + v * 1.7f - end * .12f).ToArray());
            }
        }
        for (int j = 0; j < 7; j++)
        {
            Vector3 pos = V(-7 + Rand(-.6f, .6f), 18.05f, 7.5f + Rand(-.35f, .35f));
            Quaternion rot = Quaternion.Euler(0, 53 * j, 90);
            Vector3[] ring = Enumerable.Range(0, 6).Select(k => rot * RayAt(60 * k, .05f, 0)).ToArray();
            bones.Column(ring.Select(v => pos + v + rot * Vector3.up * .31f).ToArray(),
                         ring.Select(v => pos + v - rot * Vector3.up * .31f).ToArray());
        }
        bones.Make(bp, "Remains", Asset("Skull1").GetComponentInChildren<MeshRenderer>().sharedMaterial, false);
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
