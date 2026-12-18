using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace More_World_Locations_AIO;

/// <summary>
/// Names a new port after its island through PraetorisClient's island API (<c>PraetorisClient.Islands.IslandApi</c>),
/// when that mod is installed. There is no BepInDependency: PraetorisClient soft-depends on this mod, and a
/// dependency cycle can stop BepInEx from loading plugins. The API is found at the first call and kept.
/// </summary>
internal static class IslandPortNames
{
    private const string PraetorisClientGuid = "warpalicious.PraetorisClient";
    private const string ApiTypeName = "PraetorisClient.Islands.IslandApi";

    /// <summary>The smallest distance between two ports (MinDistanceFromSimilar of the MWL_Ports group).</summary>
    internal const float PortSpacing = 1024f;

    private static bool s_resolved;
    private static MethodInfo? s_tryGetPlaceName;

    /// <summary>The island-based name for a port at <paramref name="position"/>. False without PraetorisClient or
    /// when the position is not on or near an island; the caller then uses its default name.</summary>
    internal static bool TryGetName(Vector3 position, out string name)
    {
        name = "";
        MethodInfo? method = Resolve();
        if (method == null) return false;
        try
        {
            object[] args = { position, PortSpacing, "" };
            if (!(bool)method.Invoke(null, args)) return false;
            name = args[2] as string ?? "";
            return name.Length > 0;
        }
        catch (Exception error)
        {
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning(
                $"PraetorisClient island name failed, using the default port name: {error.GetBaseException().Message}");
            return false;
        }
    }

    private static MethodInfo? Resolve()
    {
        if (s_resolved) return s_tryGetPlaceName;
        s_resolved = true;
        if (!Chainloader.PluginInfos.TryGetValue(PraetorisClientGuid, out PluginInfo info) || info.Instance == null) return null;
        Type? api = info.Instance.GetType().Assembly.GetType(ApiTypeName);
        s_tryGetPlaceName = api?.GetMethod("TryGetPlaceName", BindingFlags.Public | BindingFlags.Static, null,
            new[] { typeof(Vector3), typeof(float), typeof(string).MakeByRefType() }, null);
        if (s_tryGetPlaceName == null)
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogInfo(
                "PraetorisClient has no island API; ports keep their default names.");
        return s_tryGetPlaceName;
    }
}
