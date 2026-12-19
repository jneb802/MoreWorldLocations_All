using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace More_World_Locations_AIO;

/// <summary>
/// Optional soft-dependency integration with ProceduralRoads' <c>RoadLocationsApi</c> v1.
/// When <see cref="PortInit.PortsRequireRoads"/> is enabled and ProceduralRoads is installed,
/// registers MWL port location prefabs as required road destinations without taking a hard dependency.
/// </summary>
internal static class PortRoadIntegration
{
    internal const string RoadsGuid = "warpalicious.ProceduralRoads";
    private const int ExpectedApiVersion = 1;

    private static Func<string, bool>? _registerRequiredLocation;
    private static Func<string, bool>? _unregisterRequiredLocation;
    private static readonly HashSet<string> _registeredNames = new(StringComparer.Ordinal);
    private static bool _initialized;

    internal static bool Available { get; private set; }

    internal static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        if (!Chainloader.PluginInfos.ContainsKey(RoadsGuid)) return;

        try
        {
            Type? api = AccessTools.TypeByName("ProceduralRoads.RoadLocationsApi");
            if (api == null) return;

            FieldInfo? versionField = api.GetField("ApiVersion", BindingFlags.Public | BindingFlags.Static);
            if (versionField == null || !versionField.IsLiteral || Convert.ToInt32(versionField.GetRawConstantValue()) != ExpectedApiVersion)
            {
                More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning(
                    "ProceduralRoads RoadLocationsApi version mismatch; skipping port road registration.");
                return;
            }

            _registerRequiredLocation = Bind<Func<string, bool>>(api, "RegisterRequiredLocation");
            _unregisterRequiredLocation = Bind<Func<string, bool>>(api, "UnregisterRequiredLocation");
            Available = true;
            SyncRequiredLocations();
        }
        catch (Exception ex)
        {
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning(
                $"ProceduralRoads RoadLocationsApi integration unavailable: {ex.Message}");
        }
    }

    internal static void SyncRequiredLocations()
    {
        if (!Available || _registerRequiredLocation == null || _unregisterRequiredLocation == null) return;

        bool shouldRegister =
            PortInit.EnablePortLocations != null && PortInit.EnablePortLocations.Value == PortInit.Toggle.On &&
            PortInit.PortsRequireRoads != null && PortInit.PortsRequireRoads.Value == PortInit.Toggle.On;

        if (shouldRegister)
        {
            int added = 0;
            foreach (string name in PortApi.GetPortPrefabNames())
            {
                if (_registeredNames.Contains(name)) continue;
                if (_registerRequiredLocation(name))
                {
                    _registeredNames.Add(name);
                    added++;
                }
            }
            if (added > 0)
            {
                More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogInfo(
                    $"Registered {added} MWL port location(s) as required ProceduralRoads destinations.");
            }
        }
        else if (_registeredNames.Count > 0)
        {
            int removed = 0;
            foreach (string name in new List<string>(_registeredNames))
            {
                _unregisterRequiredLocation(name);
                _registeredNames.Remove(name);
                removed++;
            }
            if (removed > 0)
            {
                More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogInfo(
                    $"Unregistered {removed} MWL port location(s) from required ProceduralRoads destinations.");
            }
        }
    }

    private static T Bind<T>(Type type, string method) where T : Delegate =>
        (T)Delegate.CreateDelegate(
            typeof(T),
            type.GetMethod(method, BindingFlags.Public | BindingFlags.Static)
                ?? throw new MissingMethodException(type.FullName, method));
}
