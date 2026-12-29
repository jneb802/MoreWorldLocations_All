using System.Collections.Generic;

namespace More_World_Locations_AIO;

// The low three bits identify the graves. A sleeping fight can still have
// all three graves open. Death is terminal.
internal readonly struct ChoosingState
{
    internal const float Radius = 9, Summit = 13, Height = 6.5f, Boundary = 35;
    internal const int SleepSeconds = 30, SpitSeconds = 7, CloudSeconds = 5, VolleySeconds = 2;
    internal const float CloudSize = .55f, CloudDensity = .45f;
    internal const int FlightSeconds = 10, Approach = 80;
    internal const float SummitTolerance = 1.6f, HitTolerance = 3;
    private const int All = 7, Active = 8, Dead = 16;
    internal readonly int Bits;
    internal ChoosingState(int bits) => Bits = bits;
    internal bool Awake => (Bits & Active) != 0;
    internal bool Defeated => (Bits & Dead) != 0;
    internal bool Open(int index) => (Bits & (1 << index)) != 0;
    internal bool Shielded => (Bits & All) != All;
    internal bool Vulnerable => Awake && !Shielded;

    internal ChoosingState Visit(bool summit, double absent) =>
        Defeated ? this : summit ? new(Bits | Active) :
        absent >= SleepSeconds ? new(Bits & All) : this;

    internal ChoosingState Hit(int index) =>
        Awake && index >= 0 && index < 3 ? new(Bits | (1 << index)) : this;

    internal ChoosingState Win() => Vulnerable ? new(All | Dead) : this;

    internal bool TryReward(out ChoosingState next)
    {
        next = Win();
        return !Defeated && next.Defeated;
    }
}

// The previous owner may already have sent OnDeath when the server
// transfers the simulation. Removal of this same bird still has to follow.
internal sealed class ChoosingDeath<T>
{
    private long current, previous;
    internal bool Reported { get; private set; }
    internal T Position { get; private set; } = default!;

    internal void Observe(long owner)
    {
        if (owner == 0 || current == owner) return;
        previous = current;
        current = owner;
    }

    internal void Report(long sender, long owner, T point)
    {
        Observe(owner);
        if (Reported || sender == 0 || (sender != current && sender != previous)) return;
        Position = point;
        Reported = true;
    }
}

// Keep spent shots until expiry so a repeated launch cannot rearm one.
internal sealed class ChoosingShots<T> where T : notnull
{
    private readonly Dictionary<T, (long Owner, T Bird, float Time, bool Used)> flights = new();
    private readonly Queue<T> order = new();

    internal void Launch(long owner, T bird, T id, float now)
    {
        while (order.Count > 0 && now - flights[order.Peek()].Time > ChoosingState.FlightSeconds)
            flights.Remove(order.Dequeue());
        if (flights.ContainsKey(id)) return;
        flights.Add(id, (owner, bird, now, false));
        order.Enqueue(id);
    }

    internal bool Consume(long owner, T id, float now, out T bird)
    {
        bird = default!;
        if (!flights.TryGetValue(id, out (long Owner, T Bird, float Time, bool Used) shot) ||
            shot.Owner != owner || shot.Used || now - shot.Time > ChoosingState.FlightSeconds) return false;
        bird = shot.Bird;
        flights[id] = (owner, bird, shot.Time, true);
        return true;
    }
}
