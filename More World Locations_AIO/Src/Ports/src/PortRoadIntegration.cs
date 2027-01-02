using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using Jotunn.Managers;

namespace More_World_Locations_AIO;

/// <summary>
/// Optional soft-dependency integration with ProceduralRoads' <c>RoadLocationsApi</c> v1.
/// When <see cref="PortInit.PortsRequireRoads"/> is On and ProceduralRoads is installed,
/// registers MWL port location prefabs as required road destinations without taking a hard dependency.
/// Runs on the main thread: at plugin start, on config changes, and each time ZoneSystem's locations are registered.
/// </summary>
internal static class PortRoadIntegration
{
    internal const string RoadsGuid = "warpalicious.ProceduralRoads";
    private const int ExpectedApiVersion = 1;

    private static RequiredRoadRegistrations? _registrations;
    private static bool _initialized;
    private static string _unavailableReason = "";
    private static bool _unavailableLogged;

    internal static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        ZoneManager.OnLocationsRegistered += SyncRequiredLocations;

        if (!Chainloader.PluginInfos.ContainsKey(RoadsGuid))
        {
            _unavailableReason = "ProceduralRoads is not installed";
        }
        else
        {
            try
            {
                Type? api = AccessTools.TypeByName("ProceduralRoads.RoadLocationsApi");
                FieldInfo? versionField = api?.GetField("ApiVersion", BindingFlags.Public | BindingFlags.Static);
                if (api == null || versionField == null)
                {
                    _unavailableReason = "the installed ProceduralRoads has no RoadLocationsApi";
                }
                else if (!versionField.IsLiteral || Convert.ToInt32(versionField.GetRawConstantValue()) != ExpectedApiVersion)
                {
                    _unavailableReason = $"the installed ProceduralRoads RoadLocationsApi is not version {ExpectedApiVersion}";
                }
                else
                {
                    _registrations = new RequiredRoadRegistrations(
                        Bind<Func<string, bool>>(api, "RegisterRequiredLocation"),
                        Bind<Func<string, bool>>(api, "UnregisterRequiredLocation"),
                        Bind<Func<string, bool>>(api, "IsRequiredLocation"));
                }
            }
            catch (Exception ex)
            {
                _registrations = null;
                _unavailableReason = $"binding ProceduralRoads RoadLocationsApi failed: {ex.Message}";
            }
        }

        SyncRequiredLocations();
    }

    /// <summary>
    /// Registers every known port location name that is not already required while both <see cref="PortInit.EnablePortLocations"/>
    /// and <see cref="PortInit.PortsRequireRoads"/> are On, and otherwise unregisters only the names MWL registered itself, so a
    /// port another mod or Procedural Roads' config already made required stays required.
    /// </summary>
    internal static void SyncRequiredLocations()
    {
        if (!_initialized) return;

        bool shouldRegister =
            PortInit.EnablePortLocations != null && PortInit.EnablePortLocations.Value == PortInit.Toggle.On &&
            PortInit.PortsRequireRoads != null && PortInit.PortsRequireRoads.Value == PortInit.Toggle.On;

        if (_registrations == null)
        {
            if (shouldRegister && !_unavailableLogged)
            {
                _unavailableLogged = true;
                More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogWarning(
                    $"Ports Require Roads is On, but {_unavailableReason}; port locations are not registered as road destinations.");
            }
            return;
        }

        if (shouldRegister)
        {
            int added = _registrations.RegisterMissing(PortLocationNames());
            if (added > 0)
            {
                More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogInfo(
                    $"Registered {added} MWL port location(s) as required ProceduralRoads destinations.");
            }
        }
        else if (_registrations.Owned.Count > 0)
        {
            int removed = _registrations.UnregisterOwned();
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogInfo(
                $"Unregistered {removed} MWL port location(s) from required ProceduralRoads destinations.");
        }
    }

    /// <summary>
    /// The built-in port location names, plus every location ZoneSystem has registered that
    /// <see cref="PortApi.IsPortLocation"/> classifies as a port.
    /// </summary>
    private static IEnumerable<string> PortLocationNames()
    {
        foreach (MWLLocation port in LocationDefinitions.Ports)
            if (!string.IsNullOrWhiteSpace(port.Name)) yield return port.Name;

        if (ZoneSystem.instance == null || ZoneSystem.instance.m_locations == null) yield break;
        foreach (ZoneSystem.ZoneLocation location in ZoneSystem.instance.m_locations)
            if (location != null && !string.IsNullOrWhiteSpace(location.m_prefabName) && PortApi.IsPortLocation(location))
                yield return location.m_prefabName;
    }

    private static T Bind<T>(Type type, string method) where T : Delegate =>
        (T)Delegate.CreateDelegate(
            typeof(T),
            type.GetMethod(method, BindingFlags.Public | BindingFlags.Static)
                ?? throw new MissingMethodException(type.FullName, method));
}
