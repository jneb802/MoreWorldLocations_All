using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO;

internal static class SizedPieces
{
    private const string Prefix = "MWL_kit_";
    private static readonly Dictionary<string, Vector3> Defaults = new();

    // Register the same names on both peers before any soft location or room is needed.
    internal static void Register()
    {
        PrefabManager manager = PrefabManager.Instance;
        foreach (string name in SizedPieceNames.All)
        {
            GameObject source = manager.GetPrefab(name);
            if (!source || !source.GetComponent<ZNetView>()) continue;

            GameObject copy = manager.CreateClonedPrefab(Prefix + name, source);
            if (!copy) continue;

            // ZNetView.SyncScale skips the initial write for exactly Vector3.one.
            copy.transform.localScale = Vector3.one;
            copy.GetComponent<ZNetView>().m_syncInitialScale = true;
            manager.AddPrefab(new CustomPrefab(copy, false));
            Defaults.Add(name, source.transform.localScale);
        }

        More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogInfo(
            $"Registered {Defaults.Count}/{SizedPieceNames.All.Length} size-preserving prefabs");
    }

    internal static void Apply(GameObject root)
    {
        if (!root) return;

        // Match SpawnLocation and PlaceRoom before RandomSpawn makes its selection.
        foreach (ZNetView view in global::Utils.GetEnabledComponentsInChildren<ZNetView>(root))
        {
            if (!view.m_persistent || !Defaults.TryGetValue(view.name, out Vector3 original)) continue;
            Vector3 scale = view.transform.localScale;
            if (scale == original || (view.m_syncInitialScale && !scale.Equals(Vector3.one))) continue;

            // Keep the configured object, including loot, spawners and child references.
            view.gameObject.name = Prefix + view.name;
            view.m_syncInitialScale = true;
        }
    }
}
