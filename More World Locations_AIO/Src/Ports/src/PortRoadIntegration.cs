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

    private static Func<string, bool>? _registerRequiredLocation;
    private static Func<string, bool>? _unregisterRequiredLocation;
    private static readonly HashSet<string> _registeredNames = new(StringComparer.Ordinal);
    private static bool _initialized;
    private static string _unavailableReason = "";
    private static bool _unavailableLogged;

    private static bool Available => _registerRequiredLocation != null && _unregisterRequiredLocation != null;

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
                    _registerRequiredLocation = Bind<Func<string, bool>>(api, "RegisterRequiredLocation");
                    _unregisterRequiredLocation = Bind<Func<string, bool>>(api, "UnregisterRequiredLocation");
                }
            }
            catch (Exception ex)
            {
                _registerRequiredLocation = null;
                _unregisterRequiredLocation = null;
                _unavailableReason = $"binding ProceduralRoads RoadLocationsApi failed: {ex.Message}";
            }
        }

        SyncRequiredLocations();
    }

    /// <summary>
    /// Registers every known port location name while both <see cref="PortInit.EnablePortLocations"/> and
    /// <see cref="PortInit.PortsRequireRoads"/> are On, and unregisters the names it registered otherwise.
    /// </summary>
    internal static void SyncRequiredLocations()
    {
        if (!_initialized) return;

        bool shouldRegister =
            PortInit.EnablePortLocations != null && PortInit.EnablePortLocations.Value == PortInit.Toggle.On &&
            PortInit.PortsRequireRoads != null && PortInit.PortsRequireRoads.Value == PortInit.Toggle.On;

        if (!Available)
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
            int added = 0;
            foreach (string name in PortLocationNames())
            {
                if (_registeredNames.Contains(name)) continue;
                if (_registerRequiredLocation!(name))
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
            int removed = _registeredNames.Count;
            foreach (string name in _registeredNames)
                _unregisterRequiredLocation!(name);
            _registeredNames.Clear();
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
