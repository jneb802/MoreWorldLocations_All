using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO.Utils;

public partial class LocationCustomPrefabs
{
    private const string Grave = "GraveStone_CharredTwitcherNest";
    private static readonly string[] RidgeCopies = { "cliff_ashlands5", "cliff_ashlands2", "cliff_ashlands6", Grave };

    public static void AddLastChoosingPrefabs()
    {
        PrefabManager manager = PrefabManager.Instance;
        ChoosingFight.PrepareMist(manager);
        GameObject brazier = manager.GetPrefab("MountainKit_brazier_purple");
        if (!brazier)
        {
            Debug.LogError("Last Choosing requires MountainKit_brazier_purple");
            return;
        }
        Transform flame = brazier.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == "fx_Brazier_flames")!;
        if (!flame)
        {
            Debug.LogError("Last Choosing requires the purple brazier flame");
            return;
        }

        foreach (string source in RidgeCopies)
        {
            string name = "MWL_258_" + source;
            if (manager.GetPrefab(name)) continue;
            GameObject copy = manager.CreateClonedPrefab(name, source);
            if (!copy || !copy.TryGetComponent(out StaticPhysics physics))
            {
                Debug.LogError("Last Choosing cannot prepare " + source);
                continue;
            }

            // Anchor the perch, cover and return path.
            physics.m_fall = false;
            physics.m_pushUp = false;
            // Preserve colliders and network identity. Neither the perch nor a grave
            // may turn into fragments from a stray hit.
            foreach (DropOnDestroyed drops in copy.GetComponentsInChildren<DropOnDestroyed>(true))
                Object.DestroyImmediate(drops);
            foreach (Destructible damage in copy.GetComponentsInChildren<Destructible>(true))
                Object.DestroyImmediate(damage);

            if (source == Grave)
            {
                // The flame follows the grave's lifetime. Exclude the brazier's gameplay areas.
                Transform effect = Object.Instantiate(flame, copy.transform, false);
                effect.name = "fx_Brazier_flames";
                effect.localPosition = Vector3.up * 1.52f;
                effect.gameObject.SetActive(true);
                copy.AddComponent<ChoosingGrave>();
            }
            manager.AddPrefab(new CustomPrefab(copy, false));
        }
    }
}
