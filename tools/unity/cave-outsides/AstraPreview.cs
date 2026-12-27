using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using U = UnityEngine.Object;

public static partial class Astra
{
    static Material Surface(string tex, Color tint)
    {
        Material m = new Material(Shader.Find("Standard")) { color = tint };
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/world/terrain/old/" + tex + ".png");
        m.SetFloat("_Glossiness", swamp ? .24f : .04f);
        return m;
    }
    static void Preview(GameObject ground, bool fall)
    {
        bool meadow = id == "spring";
        Color fog = swamp    ? new Color(.29f, .39f, .42f)
                    : meadow ? new Color(.65f, .82f, .94f)
                             : new Color(.21f, .48f, .67f);
        Color amb = swamp ? new Color(.19f, .25f, .26f) : new Color(.36f, .43f, .5f);
        if (id != "wraith")
            CavePreviewMoss.Apply(ex);
        Camera cam = Ore47Game.Setup(ex, amb, fog, swamp ? .024f : .018f, log);
        cam.backgroundColor = fog;
        cam.renderingPath = RenderingPath.Forward;
        ex.Find("Gateway/Cube").GetComponent<Renderer>().sharedMaterial =
            new Material(Shader.Find("Unlit/Color")) { color = new Color(.012f, .024f, .03f) };
        Shader.SetGlobalFloat("_Wet", swamp ? 1 : 0);
        Light sun = new GameObject("Noon").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(swamp ? 52 : 37, 32, 0);
        sun.shadows = LightShadows.Soft;
        sun.intensity = swamp ? .42f : 1.18f;
        // Keep the preview camera in the shadow range of the entrance.
        QualitySettings.shadowDistance = meadow ? 28 : 35;
        sun.color = swamp ? new Color(.72f, .86f, .92f) : new Color(1, .92f, .76f);
        Mesh mesh = ground.GetComponent<MeshFilter>().sharedMesh;
        V[] vs = mesh.vertices, ns = mesh.normals;
        mesh.uv = vs.Select(v => new Vector2(v.x, v.z) / 5).ToArray();
        TerrainModifier[] mods = ex.GetComponentsInChildren<TerrainModifier>();
        bool ClearAt(V v) =>
            mods.Any(m => m.m_paintCleared &&
                          Vector2.Distance(new Vector2(v.x, v.z),
                                           new Vector2(m.transform.localPosition.x, m.transform.localPosition.z)) <
                              m.m_paintRadius);
        List<int>[] indices = { new List<int>(), new List<int>(), new List<int>() };
        int[] tr = mesh.triangles;
        for (int i = 0; i < tr.Length; i += 3)
        {
            int a = tr[i], b = tr[i + 1], c = tr[i + 2];
            int k = (ns[a] + ns[b] + ns[c]).y < 2.56f ? 2 : ClearAt((vs[a] + vs[b] + vs[c]) / 3) ? 1 : 0;
            indices[k].AddRange(new[] { a, b, c });
        }
        mesh.subMeshCount = 3;
        for (int j = 0; j < 3; j++)
            mesh.SetTriangles(indices[j], j);
        ground.GetComponent<Renderer>().sharedMaterials =
            new[] { Surface(meadow ? "grass" : "forest_d", swamp    ? new Color(.48f, .64f, .52f)
                                                           : meadow ? new Color(.61f, .77f, .42f)
                                                                    : new Color(.37f, .54f, .28f)),
                    Surface("dirt_d", swamp ? Color.gray : new Color(.58f, .48f, .39f)),
                    Surface("gouacherock", Color.gray) };
        System.Random rand = new System.Random(229);
        float R() => (float)rand.NextDouble();
        GameObject grove = new GameObject("Preview trees");
        for (int i = 0; i < (swamp ? 38 : meadow ? 30 : 112); i++)
        {
            float a = R() * 6.283f, d = 22 + R() * 18;
            if (!meadow && !swamp)
                d = 25 + R() * 14;
            string tree = swamp ? "SwampTree2" : meadow ? "Beech1" : i % 2 == 0 ? "Pinetree_01" : "FirTree";
            GameObject t = U.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(reg[tree]), grove.transform);
            t.transform.position = root.TransformPoint(new V(Mathf.Sin(a) * d, -1, Mathf.Cos(a) * d));
            t.transform.rotation = Quaternion.Euler(0, R() * 360, 0);
        }
        Ore47Game.Shaders(grove.transform, log);
        List<V> grass = new List<V>();
        for (int i = 0; i < 6500; i++)
        {
            float x = R() * 32 - 16, z = R() * 32 - 16;
            V p = new V(x, GroundY(ground, x, z), z);
            if (ClearAt(p) || swamp && p.y < -.18f || Mathf.Abs(GroundY(ground, x + .4f, z) - p.y) > .25f)
                continue;
            float height = (meadow ? .68f : .44f) * (.5f + R());
            for (int j = 0; j < 9; j++)
            {
                V v = p + new V(R() - .5f, -.09f, R() - .5f) * .48f;
                V u = new V(.035f, 0, .02f * (j % 3 - 1));
                V tip = v + new V(.14f * (R() - .5f), height * (.4f + .6f * R()), .08f);
                grass.AddRange(new[] { v - u, tip, v + u, v + u, tip, v - u });
            }
        }
        Mesh blades = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        blades.SetVertices(grass);
        blades.triangles = Enumerable.Range(0, grass.Count).ToArray();
        blades.normals = Enumerable.Repeat(V.up, grass.Count).ToArray();
        GameObject patch = new GameObject("Preview grass");
        patch.transform.SetParent(ground.transform, false);
        patch.AddComponent<MeshFilter>().sharedMesh = blades;
        patch.AddComponent<MeshRenderer>().sharedMaterial =
            new Material(Shader.Find("Legacy Shaders/Diffuse")) { color = meadow  ? new Color(.32f, .48f, .095f)
                                                                          : swamp ? new Color(.14f, .26f, .13f)
                                                                                  : new Color(.16f, .31f, .12f) };
        void Shot(string name, V from, V to, float fov, int w)
        {
            cam.transform.position = root.TransformPoint(from);
            cam.transform.LookAt(root.TransformPoint(to));
            cam.fieldOfView = fov;
            int h = w * 2 / 3;
            RenderTexture rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.aspect = 1.5f;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            File.WriteAllBytes(D + name + ".jpg", t.EncodeToJPG(94));
            RenderTexture.active = null;
            cam.targetTexture = null;
            U.DestroyImmediate(rt);
            U.DestroyImmediate(t);
        }
        Shot(fall ? "fall" : "front", camera + (fall ? V.up * (-.1f * camera.z) : V.zero), aim, angle, 864);
        if (fall)
            return;
        V center = new V(0, 2, z0 + 1);
        Shot("left", new V(-15, 3, z0 - 6), center, 54, 540);
        Shot("right", new V(15, 3, z0 - 6), center, 54, 540);
        Shot("back", new V(1, 4, z0 + 18), center, 52, 540);
        Shot("above", new V(meadow ? -7 : 0, 20, z0 - 5), center, 55, 540);
        Shot("near", new V(.38f, 1.6f, z0 - 6), new V(0, 1.65f, z0), 60, 648);
    }
}
