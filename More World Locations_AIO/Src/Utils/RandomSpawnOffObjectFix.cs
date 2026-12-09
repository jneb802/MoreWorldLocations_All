using System.Collections.Generic;
using HarmonyLib;
using JetBrains.Annotations;
using Jotunn;
using UnityEngine;

namespace More_World_Locations_AIO.Utils;

// A RandomSpawn can switch an "off object" on when its own object does not spawn.
// When that off object is a JVLmock_ child, Jotunn's mock fix points the field at the
// registered prefab before it replaces the child with a copy. Vanilla RandomSpawn then
// calls SetActive on the registered prefab during every location or room spawn, and
// Reset() leaves it inactive. An inactive network prefab never takes its ZDO, so clients
// re-create the object every frame, and location spawning that instantiates the
// registered prefab fails and repeats. Point the field at the replacement copy instead.
[HarmonyPatch(typeof(PrefabExtension), nameof(PrefabExtension.FixReferences), typeof(GameObject), typeof(bool))]
public static class RandomSpawnOffObjectFix
{
    private const string MockPrefix = "JVLmock_";

    private readonly struct OffObjectSlot
    {
        public readonly RandomSpawn RandomSpawn;
        public readonly Transform Parent;
        public readonly int SiblingIndex;

        public OffObjectSlot(RandomSpawn randomSpawn, Transform parent, int siblingIndex)
        {
            RandomSpawn = randomSpawn;
            Parent = parent;
            SiblingIndex = siblingIndex;
        }
    }

    [UsedImplicitly]
    private static void Prefix(GameObject gameObject, bool recursive, out List<OffObjectSlot>? __state)
    {
        __state = null;
        if (!recursive || gameObject == null)
        {
            return;
        }

        foreach (RandomSpawn randomSpawn in gameObject.GetComponentsInChildren<RandomSpawn>(true))
        {
            GameObject offObject = randomSpawn.m_OffObject;
            if (offObject == null ||
                !offObject.name.StartsWith(MockPrefix, System.StringComparison.Ordinal) ||
                offObject.transform.parent == null ||
                !offObject.transform.IsChildOf(gameObject.transform))
            {
                continue;
            }

            __state ??= new List<OffObjectSlot>();
            __state.Add(new OffObjectSlot(randomSpawn, offObject.transform.parent, offObject.transform.GetSiblingIndex()));
        }
    }

    [UsedImplicitly]
    private static void Postfix(GameObject gameObject, List<OffObjectSlot>? __state)
    {
        if (__state == null)
        {
            return;
        }

        foreach (OffObjectSlot slot in __state)
        {
            if (slot.RandomSpawn == null)
            {
                continue;
            }

            GameObject? resolved = slot.RandomSpawn.m_OffObject;
            GameObject? replacement = slot.Parent != null && slot.SiblingIndex < slot.Parent.childCount
                ? slot.Parent.GetChild(slot.SiblingIndex).gameObject
                : null;

            if (replacement != null && resolved != null && replacement.name == resolved.name)
            {
                slot.RandomSpawn.m_OffObject = replacement;
                continue;
            }

            slot.RandomSpawn.m_OffObject = null;
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning(
                $"Cleared off object of RandomSpawn {slot.RandomSpawn.name} in {gameObject.name}: its mock was not replaced in place.");
        }
    }
}
