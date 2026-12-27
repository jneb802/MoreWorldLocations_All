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
    static int width = 1500, heightPx = 1200;
    // Preview only. A broken crust on a plane indicates the intended lava level.
    static void Backdrop(Transform scene)
    {
        GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lava.transform.SetParent(scene);
        lava.transform.localScale = Vector3.one * 35;
        lava.transform.position = Vector3.down * .15f;
        Texture2D tex = new Texture2D(512, 512, TextureFormat.RGBA32, true);
        for (int x = 0; x < 512; x++)
            for (int y = 0; y < 512; y++)
            {
                float u = x * .023f, v = y * .023f;
                float f = Mathf.Abs(Mathf.PerlinNoise(u, v) - .5f) + .18f * Mathf.PerlinNoise(u * 5, v * 5) +
                          .09f * Mathf.PerlinNoise(u * 17, v * 17);
                tex.SetPixel(x, y,
                             Color.Lerp(new Color(1, .67f, .12f), new Color(.049f, .009f, .014f),
                                        Mathf.SmoothStep(0, 1, (f - .019f) * 5.7f)));
            }
        tex.Apply();
        Material mat = new Material(Shader.Find("Standard")) { name = "preview lava", mainTexture = tex,
                                                               mainTextureScale = Vector2.one * 10 };
        mat.EnableKeyword("_EMISSION");
        mat.SetTexture("_EmissionMap", tex);
        mat.SetColor("_EmissionColor", new Color(2.6f, 1.44f, .45f));
        lava.GetComponent<Renderer>().sharedMaterial = mat;
        for (int i = 0; i < 34; i++)
        {
            GameObject rock = U.Instantiate(Asset("cliff_ashlands5"), V(-126 + i * 8, Rand(-18, -10), Rand(68, 124)),
                                            Quaternion.Euler(0, i * 43, 0), scene);
            Material haze = new Material(Shader.Find(
                "Unlit/Color")) { color = Color.Lerp(new Color(.37f, .16f, .19f), new Color(.6f, .23f, .18f),
                                                     Mathf.InverseLerp(68, 124, rock.transform.position.z)) };
            foreach (MeshRenderer r in rock.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterial = haze;
        }
    }
    static void Pictures(string label)
    {
        if (!Ore47Game.On || QualitySettings.activeColorSpace != ColorSpace.Linear)
            throw new Exception("Linear required");
        Transform scene = new GameObject("Preview").transform;
        Backdrop(scene);
        Color fog = new Color(.502f, .1843f, .1294f), amb = new Color(.6706f, .4549f, .42745f);
        cam = Ore47Game.Setup(root, amb, fog, .02f, log);
        Ore47Game.Shaders(scene, log);
        cam.backgroundColor = fog;
        cam.nearClipPlane = .16f;
        UnityEngine.PostProcessing.PostProcessingProfile fx =
            cam.GetComponent<UnityEngine.PostProcessing.PostProcessingBehaviour>().profile;
        fx.depthOfField.enabled = false;
        fx.chromaticAberration.enabled = false;
        Light sun = Child(scene, "sun", Vector3.zero).gameObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(.51765f, .38431f, .30588f);
        sun.intensity = 2.2f;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .05f;
        sun.transform.rotation = Quaternion.Euler(35, 42, 0);
        Shader.SetGlobalVector("_SunDir", -sun.transform.forward);
        Shader.SetGlobalVector("_SkyboxSunDir", -sun.transform.forward);
        Shader.SetGlobalColor("_SunColor", sun.color * sun.intensity);
        Shader.SetGlobalColor("_SunFogColor", new Color(.706f, .4f, .208f));
        SphericalHarmonicsL2 pr = new SphericalHarmonicsL2();
        pr.AddAmbientLight(amb.linear);
        RenderSettings.ambientProbe = pr;
        ShaderUtil.allowAsyncCompilation = false;
        foreach (LODGroup g in scene.GetComponentsInChildren<LODGroup>())
            g.ForceLOD(0);
        cam.targetTexture =
            new RenderTexture(width, heightPx, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (save)
        {
            Shot("far", V(0, 2, -60), V(0, 9, 0), 40);
            Shot("path", V(19, 7, -29), Route(1.55f), 65);
            Shot("eye", V(13, H + 1.65f, 1), V(-5, H + 1.5f, 1), 102);
        }
        // Telephoto study needs less foreground haze than the day preset.
        RenderSettings.fogDensity = .0078f;
        cam.backgroundColor = new Color(.75f, .33f, .21f);
        GameObject sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sky.transform.SetParent(scene);
        sky.transform.position = V(0, 32, 147);
        sky.transform.localScale = V(192, 75, 1);
        Texture2D clouds = new Texture2D(768, 256);
        for (int x = 0; x < 768; x++)
            for (int y = 0; y < 256; y++)
            {
                float value = 0;
                for (int k = 1; k <= 32; k *= 2)
                    value += (Mathf.PerlinNoise(x * k * .012f, y * k * .019f) - .5f) / Mathf.Pow(k, .72f);
                float t = .51f - .0023f * y + value * .58f +
                          .72f * Mathf.Exp(-((x - 311) * (x - 311) + (y - 115) * (y - 115)) * .00045f);
                clouds.SetPixel(x, y, Color.Lerp(new Color(.27f, .14f, .21f), new Color(1, .51f, .3f), t));
            }
        clouds.Apply();
        sky.GetComponent<Renderer>().sharedMaterial =
            new Material(Shader.Find("Unlit/Texture")) { mainTexture = clouds };
        Light rim = Child(scene, "sky fill", Vector3.zero).gameObject.AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.color = new Color(.82f, .75f, 1);
        rim.intensity = 1.36f;
        rim.transform.rotation = Quaternion.Euler(57, -56, 0);
        Shot(label, V(1, 29, -94), V(1, 6.65f, 0), 23.5f);
        rim.enabled = false;
        sky.SetActive(false);
        if (save)
        {
            Shot("above", V(0, 60, 0), Vector3.zero, 50, 26);
            Transform t = bp.Find("Soul1");
            Vector3 eye = t.position + V(1, 0, -3.8f) + Vector3.up * 1.62f;
            Shot("whole", eye, t.position + Vector3.up * 1.35f, 49);
            t.Find("Violet").gameObject.SetActive(false);
            t.Find("Intact").gameObject.SetActive(false);
            t.Find("Broken").gameObject.SetActive(true);
            Shot("broken", eye, t.position + Vector3.up * 1.35f, 49);
        }
        U.DestroyImmediate(scene.gameObject);
        U.DestroyImmediate(cam.gameObject);
    }
}
