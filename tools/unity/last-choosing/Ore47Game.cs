using UnityEngine;
using UnityEditor;
using UnityEngine.PostProcessing;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
// Ashlands preview adapted from the calibrated #247 camera and shader loader.
public static class Ore47Game
{
    public static bool On => PlayerSettings.colorSpace == ColorSpace.Linear;
    static Dictionary<string, Shader> sh;
    static readonly HashSet<string> lost = new HashSet<string>();
    static void Load()
    {
        if (sh != null)
            return;
        sh = new Dictionary<string, Shader>();
        string b = Environment.GetFolderPath(Environment.SpecialFolder.Personal) +
                   ("/Library/Application " +
                    "Support/Steam/steamapps/common/Valheim/valheim.app/Contents/Resources/Data/StreamingAssets/" +
                    "SoftRef/Bundles/");
        foreach (string f in new[] { "2c2cce25", "c4210710", "f126269", "eb7a4308", "b7b69eaf" })
        {
            AssetBundle a = AssetBundle.LoadFromFile(b + f);
            if (!a)
            {
                Debug.Log("no bundle " + f);
                continue;
            }
            foreach (Shader s in a.LoadAllAssets<Shader>())
                if (s.isSupported)
                    sh[s.name] = s;
                else
                    Debug.Log("not supported " + s.name);
        }
    }
    public static void Shaders(Transform top, StreamWriter log)
    {
        Load();
        Dictionary<Material, Material> map = new Dictionary<Material, Material>();
        foreach (Renderer r in top.GetComponentsInChildren<Renderer>(true))
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                Material m = ms[i], n;
                if (!m || !m.shader)
                    continue;
                if (!map.TryGetValue(m, out n))
                {
                    Shader s;
                    string k = m.shader.name.Replace("JVLmock_", "");
                    if (!sh.TryGetValue(k, out s))
                    {
                        n = m;
                        if (!EditorUtility.IsPersistent(m) && m.name.StartsWith("preview"))
                        {
                        }
                        else if (lost.Add(k) && log != null)
                            log.WriteLine("no game shader for " + k + " (" + m.name + ")");
                    }
                    else
                    {
                        n = new Material(m);
                        int q = new SerializedObject(m).FindProperty("m_CustomRenderQueue").intValue;
                        string[] key = m.shaderKeywords;
                        n.shader = s;
                        n.shaderKeywords = key;
                        n.renderQueue = q;
                    }
                    map[m] = n;
                }
                ms[i] = n;
            }
            r.sharedMaterials = ms;
        }
    }
    public static Camera Setup(Transform top, Color amb, Color fog, float density, StreamWriter log)
    {
        Shaders(top, log);
        QualitySettings.pixelLightCount = 8;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 150;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = amb;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = density;
        RenderSettings.reflectionIntensity = 1;
        RenderSettings.skybox = null;
        QualitySettings.realtimeReflectionProbes = true;
        Shader.SetGlobalVector("_SunDir", new Vector3(.3f, .86f, .4f));
        Shader.SetGlobalVector("_SkyboxSunDir", new Vector3(.3f, .86f, .4f));
        Shader.SetGlobalColor("_SunFogColor", fog);
        Shader.SetGlobalColor("_SunColor", Color.black);
        Shader.SetGlobalColor("_AmbientColor", amb);
        Shader.SetGlobalFloat("_Wet", 0);
        Shader.SetGlobalVector("_GlobalWindForce", Vector4.zero);
        Shader.SetGlobalVector("_GlobalWind1", new Vector4(1, 0, 0, .05f));
        Shader.SetGlobalVector("_GlobalWind2", new Vector4(1, 0, 0, .05f));
        Shader.SetGlobalFloat("_GlobalWindAlpha", 0);
        Shader.SetGlobalVector("_PlayerPosition", Vector3.one * 999999);
        Shader.SetGlobalVector("_PlayerOldPosition", Vector3.one * 999999);
        Shader.SetGlobalTexture("_SkyAlphaTexture", Texture2D.blackTexture);
        Camera cam = new GameObject("cam").AddComponent<Camera>();
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 400;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.renderingPath = RenderingPath.DeferredShading;
        cam.allowHDR = true;
        cam.allowMSAA = false;
        PostProcessingProfile p = U.Instantiate(
            AssetDatabase.LoadAssetAtPath<PostProcessingProfile>("Assets/Misc/posteffect_presets/ingame.asset"));
        p.motionBlur.enabled = false;
        PostProcessingBehaviour b = cam.gameObject.AddComponent<PostProcessingBehaviour>();
        b.profile = p;
        b.runInEditMode = true;
        foreach (ParticleSystem ps in top.GetComponentsInChildren<ParticleSystem>())
            if (!ps.transform.parent || !ps.transform.parent.GetComponentInParent<ParticleSystem>())
                ps.Simulate(12, true, true);
        foreach (LODGroup g in top.GetComponentsInChildren<LODGroup>())
            g.ForceLOD(0);
        return cam;
    }
    // share of the picture that is burnt out to white, and the mean brightness
    public static string Burn(Texture2D t)
    {
        Color32[] c = t.GetPixels32();
        return "white " + (100f * c.Count(q => q.r > 245 && q.g > 240 && q.b > 200) / c.Length).ToString("F1") +
               " % very bright " + (100f * c.Count(q => q.r + q.g + q.b > 630) / c.Length).ToString("F1") +
               " % mean " + (c.Average(q => (q.r + q.g + q.b) / 3f)).ToString("F0") + " darkest tenth " +
               c.Select(q => (q.r + q.g + q.b) / 3).OrderBy(q => q).ElementAt(c.Length / 10);
    }
    class U : UnityEngine.Object
    {
    }
}
