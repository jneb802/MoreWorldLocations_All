using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Sap256
{
    static Camera cam;
    static void Shot(string n, Vector3 from, Vector3 to, float fov = 60, float ortho = 0)
    {
        cam.transform.position = V(from.x, from.y, from.z);
        cam.transform.rotation = ortho > 0
                                     ? Quaternion.LookRotation(Vector3.down, Vector3.forward)
                                     : Quaternion.LookRotation(V(to.x, to.y, to.z) - cam.transform.position);
        cam.orthographic = ortho > 0;
        cam.orthographicSize = ortho > 0 ? ortho : 5;
        cam.fieldOfView = fov;
        RenderSettings.fog = ortho <= 0;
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
            m.sharedMaterial = new Material(Shader.Find("Standard")) { name = "preview player",
                                                                       color = new Color(.22f, .15f, .1f) };
        foreach (Collider c in g.GetComponentsInChildren<Collider>())
            U.DestroyImmediate(c);
    }
    static int width = 1280, heightPx = 720;
    static void Pictures(string label)
    {
        if (!Ore47Game.On)
            throw new Exception("linear required");
        Transform scene = new GameObject("preview").transform;
        ground.transform.SetParent(scene);
        ground.GetComponent<MeshRenderer>().receiveShadows = false;
        Mesh horizon = ground.GetComponent<MeshFilter>().mesh;
        Vector3[] vertices = horizon.vertices;
        for (int i = 0; i < vertices.Length; i++)
            if (Mathf.Max(Mathf.Abs(vertices[i].x), Mathf.Abs(vertices[i].z)) >= 79)
                vertices[i] = Vector3.Scale(vertices[i], V(3, 1, 3));
        horizon.vertices = vertices;
        horizon.RecalculateBounds();
        ground.GetComponent<MeshRenderer>().sharedMaterial =
            new Material(Shader.Find("Standard")) { color = new Color(.29f, .36f, .50f) };
        ground.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Glossiness", .03f);
        Man(scene, -9, 12, 1, 90);
        foreach ((float, float, float, float)s in new[] { (-45f, 95f, .75f, 20f), (-22f, 120f, .9f, 100f),
                                                          (18f, 88f, .8f, 60f), (34f, 110f, 1.05f, 150f),
                                                          (58f, 92f, 1f, 10f), (75f, 70f, .85f, 80f),
                                                          (-75f, 70f, .8f, 130f) })
        {
            GameObject g = (GameObject)U.Instantiate(Asset("cliff_mistlands1"), scene, false);
            g.name = "preview spire";
            g.transform.position = V(s.Item1, -9, s.Item2);
            g.transform.rotation = Quaternion.Euler(0, s.Item4, 0);
            g.transform.localScale = V(.4f, .52f, .29f) * s.Item3;
        }
        Color fog = new Color(.55f, .55f, .69f), amb = new Color(.54f, .50f, .60f);
        cam = Ore47Game.Setup(root, amb, fog, .008f, log);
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
        sun.color = new Color(1, .70f, .45f);
        sun.intensity = 1.48f;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .05f;
        sun.transform.rotation = Quaternion.Euler(39, -74, 0);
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
        width = 1600;
        heightPx = 900;
        cam.targetTexture =
            new RenderTexture(width, heightPx, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Shot(label, V(-22, 27, -49), V(1, 9.9f, -1), 23);
        scene.Find("preview player").gameObject.SetActive(false);
        Shot(label + "-entry", V(-9.6f, 13.8f, 2), V(9, 14.6f, 3), 65);
        Shot(label + "-back", V(10, 13.7f, 2), V(-9, 14.6f, 3), 65);
        Shot(label + "-below", V(-1, 1.7f, -11), V(0, 10, 2), 80);
        Shot(label + "-above", V(0, 55, 4), Vector3.zero, 60, 19);
        U.DestroyImmediate(scene.gameObject);
        U.DestroyImmediate(cam.gameObject);
        U.DestroyImmediate(sun.gameObject);
    }
}
