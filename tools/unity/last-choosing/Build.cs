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
    static void Edges()
    {
        Rock ribs = new Rock();
        for (int i = 0; i < 120; i++)
        {
            float a = i * 3;
            if (a > 110 && a < 134)
                continue;
            bool route = a > 5 && a < 121;
            float y = route ? Elevation(a - 6) - .38f : H - Rand(.3f, 6f);
            if (y < .4f)
                continue;
            float r = route ? 18.57f : 15.7f;
            float lean = route ? 0 : Rand(3, 13);
            Vector3 top = RayAt(a, r, y), bottom = RayAt(a - lean, route ? 19.3f : 18, -1);
            Vector3[] ring =
                Enumerable.Range(0, 6).Select(j => RayAt(j * 60 + Rand(0, 26), Rand(.72f, 1.44f), 0)).ToArray();
            ribs.Column(ring.Select(v => top + v + Vector3.up * Rand(-.65f, .16f)).ToArray(),
                        ring.Select(v => bottom + v * 1.23f).ToArray());
        }
        for (int i = 0; i < 68; i++)
        {
            float a = 140 + i * 3.25f;
            Vector3 tip = RayAt(a, 16.85f, Rand(3, 10.5f)), toe = RayAt(a - Rand(3, 8), 18.6f, -.6f);
            // Sink the rear fins into the wall to close the gap behind their tips.
            if (a >= 210 && a <= 234)
                tip = RayAt(a, 15.3f, tip.y);
            Vector3[] ring =
                Enumerable.Range(0, 5).Select(j => RayAt(72 * j + Rand(0, 22), Rand(.55f, 1.28f), 0)).ToArray();
            ribs.Column(ring.Select(v => tip + v * .76f + Vector3.up * Rand(-1.7f, .4f)).ToArray(),
                        ring.Select(v => toe + v).ToArray());
        }
        ribs.Make(bp, "Flutes", basalt);
        // Shallow broken faces on the inside of the trail. Leave the walking strip clear.
        Rock seams = new Rock();
        for (int i = 0; i < 23; i++)
        {
            float a = 8 + i * 3.8f;
            Vector3 crest = RayAt(a, 15.39f, H - .05f - .33f * Mathf.Sin(i * 13) * Mathf.Sin(i * 13));
            Vector3 basePoint = RayAt(a - 5, 15.37f, Elevation(a - 8) - .6f);
            Vector3 side = RayAt(a + 90, 1, 0);
            Vector3 outwards = RayAt(a, .36f, 0);
            Vector3[] offsets = { -side * .87f, outwards, side * .72f, -outwards * 2 };
            seams.Column(offsets.Select(v => crest + v).ToArray(), offsets.Select(v => basePoint + v).ToArray());
        }
        seams.Make(bp, "Scarp", basalt);
        for (int i = 0; i < 32; i++)
        {
            float a = 124 + 7.5f * i;
            Vector3 p = RayAt(a, 15.8f, Rand(11.4f, 12.55f));
            if (a < 136 || a > 228 && a < 283)
                continue;
            P("cliff_ashlands6", p.x, p.y, p.z, a, 0, 0, Rand(.48f, .76f));
        }
    }
    static void Dress()
    {
        Edges();
        P("AshlandsTree4", -14.65f, H - .26f, 5, 76, 0, 7, .48f);
        P("Ashlands_Pillar4_tip_broken2", -14.45f, H + .17f, 3.12f, 10);
        P("Ashlands_Ruins_twist_PillarBaseSmall", -14.65f, H + .45f, .42f, 87, 0, 88);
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
            Terrain(true);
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
            AssetDatabase.ExportPackage(new[] { path, Folder }, D + Id + ".unitypackage", ExportPackageOptions.Recurse);
            Checks();
            Pictures("hero");
            log.WriteLine("DONE");
        }
    }
}
