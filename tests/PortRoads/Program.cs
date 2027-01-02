using More_World_Locations_AIO;

static void Check(bool ok, string test)
{
    if (!ok) throw new Exception("FAIL " + test);
    Console.WriteLine("PASS " + test);
}

string[] ports = { "MWL_Port1", "MWL_Port2", "MWL_Port5" };

// Another mod registered MWL_Port2 as required before MWL turns its setting on. Turning MWL off keeps it.
{
    var roads = new FakeRoads();
    roads.Register("MWL_Port2");
    var mwl = roads.Ledger();
    mwl.RegisterMissing(ports);
    Check(ports.All(roads.IsRequired), "MWL on: every port is required");
    mwl.UnregisterOwned();
    Check(roads.IsRequired("MWL_Port2") && !roads.IsRequired("MWL_Port1") && !roads.IsRequired("MWL_Port5"),
        "MWL off keeps another mod's required registration of the same port");
}

// On, off, on, off gives the same state each time, and a repeated sync (config reload) never registers twice.
{
    var roads = new FakeRoads();
    roads.Register("Other_Location");
    var mwl = roads.Ledger();
    string baseline = roads.State();
    Check(mwl.RegisterMissing(ports) == 3 && mwl.RegisterMissing(ports) == 0, "a second sync while on registers nothing");
    string on = roads.State();
    mwl.UnregisterOwned();
    Check(roads.State() == baseline, "MWL off returns to the state before MWL turned on");
    roads.RegisterCalls = 0;
    mwl.RegisterMissing(ports);
    Check(roads.State() == on && roads.RegisterCalls == 3, "MWL on, off, on gives the same state with one register call per port per on");
    roads.UnregisterCalls = 0;
    mwl.UnregisterOwned();
    mwl.UnregisterOwned();
    Check(roads.State() == baseline && roads.UnregisterCalls == 3 && mwl.Owned.Count == 0,
        "MWL off twice unregisters once and leaks nothing");
}

// MWL never unregisters a name it did not register: not one Procedural Roads' RequiredLocations config lists,
// not one another mod registered, and not one whose registration Roads refused.
{
    var roads = new FakeRoads { Configured = { "MWL_Port1" }, Refused = { "MWL_Port5" } };
    roads.Register("MWL_Port2");
    var mwl = roads.Ledger();
    mwl.RegisterMissing(ports.Append("  ").Append(""));
    Check(mwl.Owned.Count == 0 && roads.RegisterCalls == 2, "MWL registers nothing already required and holds no refused name");
    mwl.UnregisterOwned();
    Check(roads.UnregisteredNames.Count == 0 && roads.IsRequired("MWL_Port2") && roads.IsRequired("MWL_Port1"),
        "MWL off never unregisters a name it did not register");
}

// A port another mod registers while MWL holds none of it is left alone; MWL picks up ports that appear later.
{
    var roads = new FakeRoads();
    var mwl = roads.Ledger();
    mwl.RegisterMissing(new[] { "MWL_Port1" });
    roads.Register("MWL_Port7");
    Check(mwl.RegisterMissing(new[] { "MWL_Port1", "MWL_Port7", "MWL_Port8" }) == 1 &&
          mwl.Owned.SequenceEqual(new[] { "MWL_Port1", "MWL_Port8" }), "a later sync registers only new, unrequired ports");
    mwl.UnregisterOwned();
    Check(roads.IsRequired("MWL_Port7") && !roads.IsRequired("MWL_Port1") && !roads.IsRequired("MWL_Port8"),
        "MWL off keeps a port another mod registered after MWL turned on");
}

Console.WriteLine("All port road registration tests passed.");

/// <summary>RoadLocationsApi v1's required registrations as Procedural Roads keeps them: one set keyed by name, no owner.
/// Register returns true for any non-empty name (also when already registered); Unregister removes the name whoever added it.</summary>
sealed class FakeRoads
{
    public readonly HashSet<string> Registered = new(StringComparer.Ordinal);
    public readonly HashSet<string> Configured = new(StringComparer.Ordinal);
    public readonly HashSet<string> Refused = new(StringComparer.Ordinal);
    public readonly List<string> UnregisteredNames = new();
    public int RegisterCalls;
    public int UnregisterCalls;

    public bool Register(string name)
    {
        RegisterCalls++;
        if (string.IsNullOrWhiteSpace(name) || Refused.Contains(name)) return false;
        Registered.Add(name.Trim());
        return true;
    }

    public bool Unregister(string name)
    {
        UnregisterCalls++;
        UnregisteredNames.Add(name);
        return Registered.Remove(name.Trim());
    }

    public bool IsRequired(string name) => Configured.Contains(name) || Registered.Contains(name);

    public RequiredRoadRegistrations Ledger() => new(Register, Unregister, IsRequired);

    public string State() => string.Join(",", Registered.OrderBy(n => n, StringComparer.Ordinal));
}
