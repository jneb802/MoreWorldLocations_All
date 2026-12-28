using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class InteriorWear
{
    // Awake reads the saved mark. Sleep can set it again.
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(WearNTear), nameof(WearNTear.Awake));
        yield return AccessTools.Method(typeof(WearNTear), nameof(WearNTear.AddPreSnow));
    }

    private static void Postfix(WearNTear __instance)
    {
        // Keep the normal support delay while the room floor loads.
        if (__instance.m_addPreSnow && Character.InInterior(__instance.transform))
            __instance.m_addPreSnow = false;
    }
}
