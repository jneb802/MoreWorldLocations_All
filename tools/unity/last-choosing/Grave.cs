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
    const string GravePath = Folder + "/MWL_ChoosingGrave.prefab";
    // The grave owns its visual states. No destructible, network rules or creature behaviour.
    static GameObject BuildGrave()
    {
        Transform stone = new GameObject("MWL_ChoosingGrave").transform;
        GameObject model = Asset("GraveStone_CharredFaderLocation");
        MeshFilter source = model.GetComponentInChildren<MeshFilter>();
        Transform intact = Child(stone, "Intact", Vector3.zero);
        intact.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        intact.gameObject.AddComponent<MeshRenderer>().sharedMaterials =
            source.GetComponent<MeshRenderer>().sharedMaterials;
        float top = source.sharedMesh.bounds.max.y;
        CapsuleCollider shape = model.GetComponentInChildren<CapsuleCollider>();
        CapsuleCollider c = intact.gameObject.AddComponent<CapsuleCollider>();
        c.radius = shape.radius;
        c.height = shape.height;
        c.center = shape.center + shape.transform.localPosition;
        Child(stone, "CrackSocket", V(0, .64f, .26f));
        Rock fragments = new Rock();
        for (int i = 0; i < 9; i++)
        {
            Vector3 pos = i == 0 ? Vector3.zero : RayAt(i * 137, .33f + .043f * i, 0);
            float r = i == 0 ? .31f : Rand(.11f, .225f);
            Vector3[] ring =
                Enumerable.Range(0, 6).Select(j => pos + RayAt(j * 60 + 17 * i, r * Rand(.7f, 1.15f), -.07f)).ToArray();
            fragments.Column(ring.Select(p => p + V(.05f, Rand(.13f, .32f) + (i == 0 ? .24f : 0), 0)).ToArray(), ring);
        }
        fragments.Make(stone, "Broken", basalt, false).gameObject.SetActive(false);
        Transform glow = Child(stone, "Violet", Vector3.up * (top + .05f));
        Light l = glow.gameObject.AddComponent<Light>();
        l.color = new Color(.68f, .12f, 1);
        l.intensity = 2.45f;
        l.range = 3.6f;
        Texture2D texture = new Texture2D(64, 64, TextureFormat.RGBA32, true) { name = "Vapour" };
        for (int i = 0; i < 64; i++)
            for (int j = 0; j < 64; j++)
            {
                float d = Vector2.Distance(new Vector2(i, j), new Vector2(31.5f, 31.5f)) / 32;
                texture.SetPixel(i, j, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d * d), 3)));
            }
        texture.Apply();
        texture = Keep(texture, Folder + "/Vapour.asset");
        Material mat =
            new Material(Shader.Find("Legacy Shaders/Particles/Additive")) { name = "Violet", mainTexture = texture };
        mat.SetColor("_TintColor", new Color(.86f, .66f, 1, .37f));
        mat = Keep(mat, Folder + "/Violet.mat");
        for (int i = 0; i < 2; i++)
        {
            ParticleSystem ps =
                Child(glow, i == 0 ? "Smoke" : "Core", Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main;
            m.loop = true;
            m.prewarm = true;
            m.startLifetime = i == 0 ? 1.85f : .87f;
            m.startSize = i == 0 ? .53f : .22f;
            m.startSpeed = 0;
            m.startColor = i == 0 ? new Color(.73f, .26f, 1, .34f) : new Color(1, .78f, 1, .85f);
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = i == 0 ? 20 : 32;
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.enabled = false;
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true;
            v.y = .92f;
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = i == 0 ? .44f : .21f;
            noise.frequency = .65f;
            noise.scrollSpeed = .7f;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .08f));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }
        GameObject g = PrefabUtility.SaveAsPrefabAsset(stone.gameObject, GravePath);
        U.DestroyImmediate(stone.gameObject);
        return g;
    }
}
