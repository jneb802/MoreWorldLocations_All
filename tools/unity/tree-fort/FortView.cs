using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Fort259
{
    static Camera cam;
    static void Shot(string n, Vector3 from, Vector3 to, float fov = 60, float ortho = 0)
    {
        cam.transform.position = V(from.x, from.y, from.z);
        cam.transform.rotation = ortho > 0 ? Quaternion.LookRotation(Vector3.down, Vector3.forward)
                                           : Quaternion.LookRotation(V(to.x, to.y, to.z) - cam.transform.position);
        cam.orthographic = ortho > 0;
        cam.orthographicSize = ortho > 0 ? ortho : 5;
        cam.fieldOfView = fov;
        if (n == "above")
            RenderSettings.ambientLight = Color.gray;
        RenderSettings.fog = ortho <= 0 && !n.EndsWith("plan");
        for (int i = 0; i < 3; i++)
            cam.Render();
        RenderTexture.active = cam.targetTexture;
        Texture2D t = new Texture2D(width, heightPx, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, width, heightPx), 0, 0);
        t.Apply();
        File.WriteAllBytes(D + n + ".jpg", t.EncodeToJPG(90));
        log.WriteLine("light in " + n + ": " + Ore47Game.Burn(t));
        U.DestroyImmediate(t);
        RenderTexture.active = null;
    }
    static void Man(Transform scene, float x, float y, float z, float yaw)
    {
        GameObject g = (GameObject)U.Instantiate(Asset("Player"), scene, false);
        g.name = "preview player";
        g.transform.position = V(x, y, z);
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        foreach (SkinnedMeshRenderer m in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            m.sharedMaterial =
                new Material(Shader.Find("Standard")) { name = "preview player", color = new Color(.43f, .31f, .2f) };
        foreach (Collider c in g.GetComponentsInChildren<Collider>())
            U.DestroyImmediate(c);
    }
    static int width = 1280, heightPx = 720;
    static void Grass(Transform scene, bool reeds = false)
    {
        GameObject a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/world/Props/ground_clutter/instanced_" +
                                                                 (reeds ? "vass" : "swamp_grass") + ".prefab");
        SerializedObject so = new SerializedObject(a.GetComponent("InstanceRenderer"));
        Mesh me = (Mesh)so.FindProperty("m_mesh").objectReferenceValue;
        Material mat = (Material)so.FindProperty("m_material").objectReferenceValue;
        List<CombineInstance> ci = new List<CombineInstance>();
        System.Random r = new System.Random(4);
        MeshCollider gc = ground.GetComponent<MeshCollider>();
        for (int i = 0; i < (reeds ? (Bone ? 2100 : 480) : 10500); i++)
        {
            float x = (float)r.NextDouble() * 68 - 34, z = (float)r.NextDouble() * 70 - 28;
            if (z > 32)
                z += (z - 32) * (float)r.NextDouble() * 3;
            RaycastHit h;
            if (!gc.Raycast(new Ray(V(x, 60, z), Vector3.down), out h, 200) || h.normal.y < .82f)
                continue;
            if (Bone ? (reeds ? h.point.y > Water - .01f || h.point.y < Water - .45f || x * x + z * z < 27 ||
                                    Mathf.PerlinNoise(x * .42f, z * .43f) < .52f
                              : h.point.y < Water || x * x + z * z < 29 || z < -8 && x < 6 && x > -6 ||
                                    x > -7 && x < 0 && z > -8 && z < 6 && i % 5 != 0 || x < -9 && z < -8)
                : reeds
                    ? (z > -7 || h.point.y > Water + .12f || h.point.y < Water - .45f || Mathf.Abs(x - 2) < 2)
                    : h.point.y < Water || V(x - 9.5f, 0, z - 12.5f).magnitude < 4 || Mathf.Abs(x - 7) < 1.2f && z < -5)
                continue;
            ci.Add(new CombineInstance {
                mesh = me,
                transform = Matrix4x4.TRS(h.point,
                                          Quaternion.FromToRotation(Vector3.up, h.normal) *
                                              Quaternion.Euler(0, 360 * (float)r.NextDouble(), 0),
                                          Vector3.one * (Mathf.PerlinNoise(x * .2f + 9, z * .2f) > .52f ? 1.32f : .83f))
            });
        }
        Mesh c = new Mesh { indexFormat = IndexFormat.UInt32 };
        c.CombineMeshes(ci.ToArray(), true, true);
        GameObject g = new GameObject("preview grass");
        g.transform.SetParent(scene, false);
        g.AddComponent<MeshFilter>().sharedMesh = c;
        MeshRenderer mr = g.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        log.WriteLine("grass tufts " + ci.Count + " shader " + mat.shader.name);
    }
    // Preview only. The extracted Fern01 mesh has no leaf texture in the project.
    static void Ferns(Transform scene)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(
            "Assets/3rd party/SkythianCat/Hand_Painted_Nature_Kit_LITE/Meshes/Fern01.asset");
        if (!mesh)
            return;
        Texture2D leaves = new Texture2D(128, 128, TextureFormat.RGBA32, true);
        for (int i = 0; i < 128; i++)
            for (int j = 0; j < 128; j++)
            {
                float x = Mathf.Abs(i - 64) / 64f, y = j / 128f;
                float u = y - .16f * x;
                bool green = x < .018f || u > .1f && u < 1 && x < .94f * Mathf.Sin(u * 3.14f) &&
                                              Mathf.Repeat(16 * u, 1) < .75f - .4f * x;
                leaves.SetPixel(i, j, new Color(.18f + .16f * y, .33f + .16f * y, .09f, green ? 1 : 0));
            }
        leaves.Apply();
        Material m = new Material(Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse")) { name = "preview fern",
                                                                                              mainTexture = leaves };
        foreach (Vector3 p in new[] { V(-13, 0, -15), V(-12, 0, -16), V(-11.5f, 0, -16), V(-10, 0, -17),
                                      V(-9.5f, 0, -17), V(-2, 0, -8), V(5, 0, -15), V(6, 0, -15), V(-8, 0, -7) })
        {
            GameObject g = new GameObject("preview fern");
            g.transform.SetParent(scene);
            g.transform.position = V(p.x, Mathf.Max(Water - .12f, Gy(p.x, p.z)), p.z);
            g.transform.rotation = Quaternion.Euler(0, 89 * p.x, 0);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
    }
    static void Pictures(string label)
    {
        if (!Ore47Game.On)
            throw new Exception("linear required");
        Transform scene = new GameObject("preview").transform;
        ground.transform.SetParent(scene);
        ground.GetComponent<MeshRenderer>().sharedMaterial = new Material(
            Shader.Find("Standard")) { color = Bone ? new Color(.26f, .22f, .18f) : new Color(.16f, .18f, .09f) };
        ground.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Glossiness", .03f);
        Grass(scene);
        Grass(scene, true);
        if (!Bone)
            Ferns(scene);

        if (Ships)
            Man(scene, 1, -.38f, -10, 0);
        else if (Hall)
            Man(scene, 0, .12f, -16, 0);
        else if (Bone)
            Man(scene, -4, 2, -13, 0);
        else
            Man(scene, 2.04f, 1f, -11.10f, -22.5f);
        GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.transform.SetParent(scene);
        water.transform.position = V(0, Water, 0);
        water.transform.localScale = Vector3.one * 16;
        water.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) {
            name = "preview water", color = Bone ? new Color(.19f, .27f, .30f) : new Color(.06f, .13f, .14f)
        };
        System.Random rng = new System.Random(259);
        for (int i = 0; i < 76; i++)
        {
            float a = i * 2.4f, d = 21 + 22 * (float)rng.NextDouble();
            Vector3 pos = V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            if (!Bone && pos.x < -8 && pos.z > -12)
                continue;
            if (!Bone && pos.z > 0 && Mathf.Abs(pos.x - 1 - .406f * (pos.z + 28)) < 2.4f)
                continue;
            if (Ships && pos.z < -12 && Mathf.Abs(pos.x) < 13)
                continue;
            if (Hall && pos.x < 0 && pos.z < 0)
                continue;
            if (Bone && pos.x > 17 && Mathf.Abs(pos.z + pos.x * .21f) < 4 || pos.z < -14 && pos.x < 14 && pos.x > -32)
                continue;
            if (Bone)
                pos.y = Gy(pos.x, pos.z);
            U.Instantiate(Asset("SwampTree1"), pos, Quaternion.Euler(0, i * 89, 0), scene);
        }
        Color fog = new Color(.28f, .36f, .40f), amb = new Color(.46f, .50f, .55f);
        if (Bone)
            amb = new Color(.29f, .32f, .36f);
        if (Bone)
            fog = new Color(.39f, .41f, .44f);
        cam = Ore47Game.Setup(root, amb, fog, Ships ? .015f : Hall ? .018f : Bone ? .031f : .012f, log);
        Ore47Game.Shaders(scene, log);
        cam.backgroundColor = fog;
        cam.nearClipPlane = .2f;
        UnityEngine.PostProcessing.PostProcessingProfile fx =
            cam.GetComponent<UnityEngine.PostProcessing.PostProcessingBehaviour>().profile;
        fx.depthOfField.enabled = false;
        fx.chromaticAberration.enabled = false;
        cam.farClipPlane = 600;
        Light sun = new GameObject("sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1, .81f, .62f);
        sun.intensity = Hall ? .86f : Bone ? .62f : .94f;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .05f;
        sun.transform.rotation = Quaternion.Euler(32, Ships ? 20 : Hall ? 62 : Bone ? -39 : 14, 0);
        Vector3 dir = -sun.transform.forward;
        Shader.SetGlobalVector("_SunDir", dir);
        Shader.SetGlobalVector("_SkyboxSunDir", dir);
        Shader.SetGlobalColor("_SunColor", sun.color * sun.intensity);
        Shader.SetGlobalColor("_SunFogColor", new Color(.75f, .5f, .45f));
        SphericalHarmonicsL2 pr = new SphericalHarmonicsL2();
        pr.AddAmbientLight(amb.linear);
        RenderSettings.ambientProbe = pr;
        ShaderUtil.allowAsyncCompilation = false;
        foreach (LODGroup g in scene.GetComponentsInChildren<LODGroup>())
            g.ForceLOD(0);

        foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>())
            ps.Simulate(4, false, true);
        width = 1500;
        heightPx = 1000;
        cam.targetTexture =
            new RenderTexture(width, heightPx, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (Bone)
            BoneShots(scene, sun);
        else
            Shot(label, V(-13.4f, 2.45f, -27.5f), V(-2.6f, 6.9f, 0), 37);
        scene.Find("preview player").gameObject.SetActive(false);
        if (label == "fort")
        {
            Shot("far", V(-17, 1.65f, -36), V(-2.6f, 6.9f, 0), 30);
            Shot("entry", V(4.5f, 1.65f, -16.7f), V(-3, 5, 1), 68);
            Shot("side", V(19, 8, -8), V(-4, 6, 3), 49);
            Shot("above", V(0, 39, -3), Vector3.zero, 54);
            Shot("lookout", V(-10.45f, 14.76f, 7), V(1, 0, -9), 78);
        }
        U.DestroyImmediate(scene.gameObject);
        U.DestroyImmediate(cam.gameObject);
        U.DestroyImmediate(sun.gameObject);
    }
}
