using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO;

// One local visual per bird. Only the simulator emits the vanilla one-shot effects.
internal sealed class ChoosingWard : MonoBehaviour
{
    // Start colour of the purple brazier's flare, with each effect's own alpha.
    private static readonly Color Violet = new(1f, .212f, .883f);
    private readonly Transform[] flames = new Transform[3], lines = new Transform[3];
    private Character bird = null!;
    private ZDO anchor = null!;
    private Transform bubble = null!;

    internal static SE_Shield Protect
    {
        get
        {
            GameObject[] items = PrefabManager.Instance.GetPrefab("GoblinShaman").GetComponent<Humanoid>().m_defaultItems;
            GameObject spell = System.Array.Find(items, item => item && item.name == "GoblinShaman_attack_protect");
            return (SE_Shield)spell.GetComponent<ItemDrop>().m_itemData.m_shared.m_attackStatusEffect;
        }
    }

    internal static ChoosingWard Link(Character bird, ZDO rock, int index, Transform flame)
    {
        if (!bird.TryGetComponent(out ChoosingWard ward))
        {
            ward = bird.gameObject.AddComponent<ChoosingWard>();
            ward.bird = bird;
            ward.anchor = rock;
            // Copy the visible children only. The prefab root has its own network view.
            Transform shell = ward.bubble = new GameObject("Choosing shield").transform;
            shell.SetParent(bird.transform, false);
            shell.localPosition = bird.transform.InverseTransformPoint(bird.GetCenterPoint());
            shell.localScale = Vector3.one * bird.GetRadius() * 2;
            foreach (Transform child in Protect.m_startEffects.m_effectPrefabs[0].m_prefab.transform)
                Instantiate(child, shell, false);
            Tint(shell, true);
        }
        ward.flames[index] = flame;
        if (!ward.lines[index])
        {
            GameObject source = PrefabManager.Instance.GetPrefab("piece_workbench_ext1")
                .GetComponent<StationExtension>().m_connectionPrefab;
            Transform line = ward.lines[index] = Instantiate(source, flame.position, Quaternion.identity).transform;
            Tint(line, false);
        }
        return ward;
    }

    private static void Tint(Transform root, bool shield)
    {
        foreach (Light light in root.GetComponentsInChildren<Light>(true))
        {
            light.color = Violet;
            light.intensity *= .25f;
        }
        foreach (ParticleSystem particles in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = particles.main;
            ParticleSystem.EmissionModule emission = particles.emission;
            if (shield)
            {
                emission.rateOverTimeMultiplier *= .12f;
                continue;
            }
            // A workbench normally spans only a few metres. Keep the dots on the
            // moving segment instead of leaving a trail behind the bird.
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSizeMultiplier *= 4;
            main.startColor = new Color(1, 1, 1, .75f);
            emission.rateOverTimeMultiplier *= 4;
        }
        MaterialPropertyBlock colors = new();
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material material = renderer.sharedMaterial;
            if (!material) continue;
            renderer.GetPropertyBlock(colors);
            colors.SetColor("_EmissionColor", Violet * (shield ? .65f : 5));
            if (material.HasProperty("_Color"))
            {
                Color original = material.GetColor("_Color");
                Color tint = Violet * original.maxColorComponent * (shield ? .38f : 1);
                tint.a = original.a * (shield ? .4f : 1);
                colors.SetColor("_Color", tint);
            }
            renderer.SetPropertyBlock(colors);
        }
    }

    private void LateUpdate()
    {
        if (!anchor.IsValid() || anchor.GetPrefab() != ChoosingServer.Anchor || !bird.m_nview.IsValid())
        {
            Destroy(this);
            return;
        }
        ChoosingState state = ChoosingServer.Read(anchor);
        Vector3 end = bird.GetCenterPoint();
        if (!state.Shielded)
        {
            if (state.Vulnerable) Break(end);
            Destroy(this);
            return;
        }
        for (int i = 0; i < lines.Length; ++i)
        {
            Transform line = lines[i];
            if (!line) continue;
            if (state.Open(i) || !flames[i])
            {
                Destroy(line.gameObject);
                continue;
            }
            Vector3 start = flames[i].position + Vector3.up * .45f;
            Vector3 delta = end - start;
            line.SetPositionAndRotation(start, delta == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(delta));
            line.localScale = new Vector3(1, 1, delta.magnitude);
        }
    }

    private void Break(Vector3 point)
    {
        // Each viewer sees the transition locally. Do not broadcast a second,
        // untinted copy of the shaman effect.
        bool disabled = ZNetView.m_forceDisableInit;
        try
        {
            ZNetView.m_forceDisableInit = true;
            foreach (GameObject effect in Protect.m_breakEffects.Create(point, transform.rotation, transform, bird.GetRadius() * 2))
            {
                foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = particles.main;
                    main.startColor = Violet;
                    ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
                    if (fade.enabled && fade.color.gradient is Gradient gradient)
                    {
                        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, gradient.alphaKeys);
                        fade.color = gradient;
                    }
                }
                foreach (Renderer renderer in effect.GetComponentsInChildren<Renderer>(true))
                {
                    MaterialPropertyBlock colors = new();
                    colors.SetColor("_Color", Violet);
                    colors.SetColor("_EmissionColor", Violet);
                    renderer.SetPropertyBlock(colors);
                }
                foreach (Light light in effect.GetComponentsInChildren<Light>(true)) light.color = Violet;
                Destroy(effect, 6);
            }
        }
        finally { ZNetView.m_forceDisableInit = disabled; }
    }

    private void OnDestroy()
    {
        if (bubble) Destroy(bubble.gameObject);
        foreach (Transform line in lines)
            if (line) Destroy(line.gameObject);
    }
}
