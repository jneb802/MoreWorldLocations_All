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

        Texture2D limestone =
            new Texture2D(128, 128, TextureFormat.RGBA32, true) { name = "AshStone", filterMode = FilterMode.Point };
        for (int x = 0; x < 128; x++)
            for (int y = 0; y < 128; y++)
            {
                float u = x * .1f, v = y * .11f;
                float t = Mathf.PerlinNoise(u, v) * .6f + Mathf.PerlinNoise(u * 3, v * 3) * .26f + Rand(-.11f, .14f);
                limestone.SetPixel(x, y, Color.Lerp(new Color(.218f, .31f, .35f), new Color(.565f, .73f, .763f), t));
            }
        limestone.Apply();
        limestone = Keep(limestone, Folder + "/AshStone.asset");
        Material pale = new Material(Shader.Find("Standard")) { name = "Weathered", mainTexture = limestone,
                                                                mainTextureScale = Vector2.one * 4 };
        pale.SetFloat("_Glossiness", .04f);
        pale = Keep(pale, Folder + "/Weathered.mat");
        Rock stonework = new Rock();
        Vector3[] Ring(float y, float w, float d) =>
            new[] { V(-w + .08f, y, -d), V(w - .08f, y, -d), V(w, y, -d + .08f), V(w, y, d - .08f),
                    V(w - .08f, y, d),   V(-w + .08f, y, d), V(-w, y, d - .08f), V(-w, y, -d + .08f) };
        stonework.Column(Ring(1.12f, .53f, .225f), Ring(-.07f, .59f, .26f));
        stonework.Column(Ring(1.4f, .3f, .185f), Ring(1.119f, .53f, .225f));
        stonework.Column(Ring(.22f, .63f, .32f), Ring(-.04f, .69f, .37f));
        Transform intact = stonework.Make(stone, "Intact", pale, false);
        BoxCollider c = intact.gameObject.AddComponent<BoxCollider>();
        c.center = V(0, .70f, 0);
        c.size = V(1.06f, 1.40f, .47f);
        float top = 1.4f;
        Child(stone, "CrackSocket", V(0, .86f, .255f));
        Rock fragments = new Rock();
        fragments.Column(Ring(.37f, .54f, .25f).Select(p => p + Vector3.up * Rand(-.12f, .16f)).ToArray(),
                         Ring(-.07f, .59f, .26f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 pos = RayAt(37 + 90 * i, .69f, -.04f);
            Vector3[] ring = Enumerable.Range(0, 5).Select(j => pos + RayAt(72 * j, Rand(.18f, .36f), 0)).ToArray();
            fragments.Column(ring.Select(p => p + V(.05f, Rand(.14f, .43f), 0)).ToArray(), ring);
        }
        fragments.Make(stone, "Broken", pale, false).gameObject.SetActive(false);
        Transform glow = Child(stone, "Violet", Vector3.up * (top + .05f));
        Light l = Child(glow, "GroundGlow", V(0, -1.23f, .53f)).gameObject.AddComponent<Light>();
        l.color = new Color(.68f, .12f, 1);
        l.intensity = .58f;
        l.range = 1.12f;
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
            m.startLifetime = i == 0 ? 1.78f : 1.12f;
            m.startSize = i == 0 ? .43f : .18f;
            m.startSpeed = 0;
            m.startColor = i == 0 ? new Color(.73f, .26f, 1, .34f) : new Color(1, .78f, 1, .85f);
            ParticleSystem.EmissionModule e = ps.emission;
            e.rateOverTime = i == 0 ? 15 : 17;
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = .065f;
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true;
            v.y = .92f;
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = i == 0 ? .36f : .23f;
            noise.frequency = 1.35f;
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
