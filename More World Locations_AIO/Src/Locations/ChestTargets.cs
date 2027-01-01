using HarmonyLib;

namespace More_World_Locations_AIO;

// Creatures look for player chests and attack them. The game's own treasure chests have both
// target values off. Give the player chests that our locations create the same values.
// The game saves these fields with each chest and reads them again when the chest loads.
// The chest keeps its vanilla prefab, so it also stays in the world without this mod.
[HarmonyPatch]
internal static class ChestTargets
{
    private static bool creatingOurLocation;

    // In Client mode the game creates no networked objects.
    [HarmonyPrefix, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    private static void Begin(ZoneSystem.ZoneLocation location, ZoneSystem.SpawnMode mode) =>
        creatingOurLocation = mode != ZoneSystem.SpawnMode.Client &&
            LocationDB.GetLocation(location.m_prefabName) != null;

    // A finalizer also runs after an exception. Later player chests must stay unchanged.
    [HarmonyFinalizer, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    private static void End() => creatingOurLocation = false;

    [HarmonyPostfix, HarmonyPatch(typeof(Container), "Awake")]
    private static void ClearTargets(Container __instance)
    {
        if (!creatingOurLocation) return;

        Piece piece = __instance.m_piece;
        if (piece == null || (!piece.m_primaryTarget && !piece.m_randomTarget)) return;

        ZDO zdo = __instance.m_nview.GetZDO();
        zdo.Set(ZNetView.CustomFieldsStr, true);
        zdo.Set(ZNetView.CustomFieldsStr + nameof(Piece), true);
        zdo.Set(nameof(Piece) + "." + nameof(Piece.m_primaryTarget), false);
        zdo.Set(nameof(Piece) + "." + nameof(Piece.m_randomTarget), false);
        __instance.m_nview.LoadFields();
    }
}
