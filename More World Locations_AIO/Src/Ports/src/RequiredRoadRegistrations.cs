using System;
using System.Collections.Generic;

namespace More_World_Locations_AIO;

/// <summary>
/// The required road destination registrations MWL made itself. RoadLocationsApi v1 keeps one required set keyed by
/// location name, with no owner, so one unregister call removes a name whoever registered it. This ledger therefore
/// registers a name only when nothing else already makes it required, and unregisters only the names it registered.
/// A mod that registers a name after MWL did cannot be told apart from MWL's registration, so that name stops being
/// required when MWL unregisters it. It has no game or Unity dependencies, so it can be tested on its own.
/// </summary>
internal sealed class RequiredRoadRegistrations
{
    private readonly Func<string, bool> _register;
    private readonly Func<string, bool> _unregister;
    private readonly Func<string, bool> _isRequired;
    private readonly HashSet<string> _owned = new(StringComparer.Ordinal);

    /// <param name="register">RoadLocationsApi.RegisterRequiredLocation.</param>
    /// <param name="unregister">RoadLocationsApi.UnregisterRequiredLocation.</param>
    /// <param name="isRequired">RoadLocationsApi.IsRequiredLocation: true for a boss altar, a name in Procedural Roads'
    /// RequiredLocations config, or a name any mod registered as required.</param>
    internal RequiredRoadRegistrations(Func<string, bool> register, Func<string, bool> unregister, Func<string, bool> isRequired)
    {
        _register = register;
        _unregister = unregister;
        _isRequired = isRequired;
    }

    /// <summary>The names MWL registered and has not unregistered.</summary>
    internal IReadOnlyCollection<string> Owned => _owned;

    /// <summary>Registers each name that MWL does not hold yet and that is not already required. Returns how many it registered.</summary>
    internal int RegisterMissing(IEnumerable<string> names)
    {
        int added = 0;
        foreach (string raw in names)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string name = raw.Trim();
            if (_owned.Contains(name) || _isRequired(name)) continue;
            if (_register(name))
            {
                _owned.Add(name);
                added++;
            }
        }
        return added;
    }

    /// <summary>Unregisters every name MWL registered, and only those. Returns how many it held.</summary>
    internal int UnregisterOwned()
    {
        int removed = _owned.Count;
        foreach (string name in _owned)
            _unregister(name);
        _owned.Clear();
        return removed;
    }
}
