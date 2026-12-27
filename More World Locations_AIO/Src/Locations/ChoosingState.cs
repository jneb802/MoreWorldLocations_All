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
