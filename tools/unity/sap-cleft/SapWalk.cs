using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
// Adapted from #247. Include open sky and all landing surfaces.
public static partial class Sap256
{
    class Foot
    {
        public int i, j;
        public Vector3 p;
        public string surface;
        public bool safe, down, inside, stable, strict;
        public Foot next;
        public float floor;
    }
    static float radius, height;
    static int walkMask;
    const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
    static void InitWalk()
    {
        CapsuleCollider body =
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Player/Player.prefab")
                .GetComponent<CapsuleCollider>();
        radius = body.radius;
        height = body.height;
        walkMask = 0;
        for (int i = 0; i < 32; i++)
            if (!Physics.GetIgnoreLayerCollision(body.gameObject.layer, i))
                walkMask |= 1 << i;
        log.WriteLine($"PLAYER {radius} {height} {walkMask:X}");
    }
    static bool Block(Vector3 p, Vector3 delta)
    {
        Vector3 a = p + Vector3.up * (radius + .006f), b = p + Vector3.up * (height - radius + .006f);
        return Physics.CapsuleCast(a, b, radius, delta.normalized, delta.magnitude, walkMask, ignore);
    }
    static bool Pass(Vector3 low, Vector3 high)
    {
        // A ramp admits a continuous sweep in both directions. Retain the
        // vertical and horizontal sweeps for the edges of steps.
        if ((high - low).sqrMagnitude < .15f && !Block(low, high - low) && !Block(high, low - high))
            return true;
        Vector3 lift = Vector3.up * (high.y - low.y);
        return !Block(high, low + lift - high) &&
               !(lift.y > .001f && (Block(low + lift, -lift) || Block(low, lift) ||
                                    Physics.CheckCapsule(low + lift + Vector3.up * (radius + .006f),
                                                         low + lift + Vector3.up * (height - radius + .006f),
                                                         radius, walkMask, ignore))) &&
               !Block(low + lift, high - low - lift);
    }
    // Non-convex mesh colliders are hollow triangle shells in PhysX. An overlap alone
    // accepts a capsule entirely inside a large boulder. Test the solid at the waist.
    static bool InRock(Vector3 point)
    {
        foreach (Collider c in Physics.OverlapSphere(point, .02f, walkMask, ignore))
            if (c.bounds.Contains(point))
                return true;
        for (int i = 0; i < solids.Length; i++)
        {
            if (!solidBoxes[i].Contains(point))
                continue;
            Collider c = solids[i];
            // For a closed mesh an exit face comes before any entry face from an interior point.
            Ray ray = new Ray(point, Vector3.up);
            float span = c.bounds.size.y + 1;
            bool front = c.Raycast(ray, out RaycastHit entry, span);
            bool old = Physics.queriesHitBackfaces;
            try
            {
                Physics.queriesHitBackfaces = true;
                if (c.Raycast(ray, out RaycastHit any, span) &&
                    (!front || any.distance + .001f < entry.distance))
                    return true;
            }
            finally
            {
                Physics.queriesHitBackfaces = old;
            }
        }
        return false;
    }
    static Collider[] solids;
    static Bounds[] solidBoxes;
    static void Scan(string label, float cell, bool refine = false)
    {
        Physics.SyncTransforms();
        solids = bp.GetComponentsInChildren<Collider>()
                     .Where(c => c.enabled && !c.isTrigger && c is MeshCollider && !((MeshCollider)c).convex &&
                                 (walkMask & (1 << c.gameObject.layer)) != 0)
                     .ToArray();
        solidBoxes = solids.Select(c => c.bounds).ToArray();
        Vector3 origin = bp.position, start = V(0, -1, 0);
        int mid = Mathf.CeilToInt(24 / cell), size = mid * 2 + 1;
        List<Foot>[,] grid = new List<Foot>[size, size];
        List<Foot> all = new List<Foot>();
        RaycastHit[] hits = new RaycastHit[128];
        for (int i = 0; i < size; i++)
            for (int j = 0; j < size; j++)
            {
                Vector3 top = origin + V((i - mid) * cell, 36, (j - mid) * cell);
                int count = Physics.SphereCastNonAlloc(top, radius, Vector3.down, hits, 60, walkMask, ignore);
                if (count == hits.Length)
                    throw new Exception("hits");
                for (int k = 0; k < count; k++)
                {
                    RaycastHit h = hits[k];
                    if (h.distance <= 0 || h.normal.y < .025f)
                        continue;
                    Vector3 p = top - Vector3.up * (h.distance + radius);
                    // Confirm the local contact from a short cast. Long sweeps against
                    // triangle edges may report a different normal or height.
                    if (refine)
                    {
                        Vector3 above = p + Vector3.up * (radius + .25f);
                        if (!Physics.SphereCast(above, radius, Vector3.down, out RaycastHit local, .5f,
                                                walkMask, ignore))
                            continue;
                        h = local;
                        p = above - Vector3.up * (h.distance + radius);
                    }
                    if (Physics.CheckCapsule(p + Vector3.up * (radius + .006f),
                                             p + Vector3.up * (height - radius + .006f), radius, walkMask,
                                             ignore))
                        continue;
                    if (p.y < Gy(p.x, p.z) - .02f || InRock(p + Vector3.up))
                        continue;
                    List<Foot> list = grid[i, j] ?? (grid[i, j] = new List<Foot>());
                    if (list.Any(t => Math.Abs(t.p.y - p.y) < .012f))
                        continue;
                    Transform t = h.collider.transform;
                    while (t.parent && t.parent != bp)
                        t = t.parent;
                    Foot f = new Foot { i = i, j = j, p = p, surface = t.name.Replace("JVLmock_", "") };
                    f.stable = h.normal.y >= Mathf.Cos(38 * Mathf.Deg2Rad);
                    RaycastHit floor;
                    f.floor =
                        Physics.Raycast(p + Vector3.up * .38f, Vector3.down, out floor, 1, walkMask, ignore)
                            ? floor.point.y
                            : p.y - .62f;
                    all.Add(f);
                    list.Add(f);
                }
            }
        Foot exit = all.Where(f => f.stable).OrderBy(f => (f.p - origin - start).sqrMagnitude).First();
        IEnumerable<Foot> Neighbors(Foot f, int reach = 1)
        {
            for (int i = Math.Max(0, f.i - reach); i <= Math.Min(size - 1, f.i + reach); i++)
                for (int j = Math.Max(0, f.j - reach); j <= Math.Min(size - 1, f.j + reach); j++)
                {
                    List<Foot> col = grid[i, j];
                    if (col != null)
                        foreach (Foot g in col)
                            if (f != g)
                                yield return g;
                }
        }
        Queue<Foot> queue = new Queue<Foot>();
        exit.inside = true;
        queue.Enqueue(exit);
        // Classify the air space, without any walking or step restriction. A wall can
        // isolate the exterior. A ledge cannot exclude the landing below it.
        do
        {
            while (queue.Count > 0)
            {
                Foot f = queue.Dequeue();
                foreach (Foot g in Neighbors(f))
                {
                    if (g.inside)
                        continue;
                    if (f.p.y < g.p.y ? Pass(f.p, g.p) : Pass(g.p, f.p))
                    {
                        g.inside = true;
                        queue.Enqueue(g);
                    }
                }
            }
            // Test gaps up to 3 m explicitly. Sweep both directions between the high
            // point and the landing. This includes a push or jump from above.
            foreach (Foot f in all)
            {
                if (f.inside || !f.stable)
                    continue;
                for (int a = 0; a < 16 && !f.inside; a++)
                {
                    float angle = a * Mathf.PI / 8;
                    for (float d = 2 * cell; d <= 3.001f && !f.inside; d += cell)
                    {
                        int i = f.i + Mathf.RoundToInt(Mathf.Cos(angle) * d / cell),
                            j = f.j + Mathf.RoundToInt(Mathf.Sin(angle) * d / cell);
                        if (i < 0 || j < 0 || i >= size || j >= size)
                            break;
                        if (grid[i, j] == null)
                            continue;
                        foreach (Foot g in grid[i, j])
                        {
                            if (!g.inside)
                                continue;
                            if (f.p.y < g.p.y ? Pass(f.p, g.p) : Pass(g.p, f.p))
                            {
                                f.inside = true;
                                queue.Enqueue(f);
                                break;
                            }
                        }
                    }
                }
            }
        } while (queue.Count > 0);

        for (int mode = 0; mode < 2; mode++)
        {
            foreach (Foot t in all)
                if (t.safe)
                {
                    t.strict = true;
                    queue.Enqueue(t);
                }
            exit.safe = true;
            queue.Enqueue(exit);
            for (int stride = 1; stride <= 2; stride++)
            {
                if (stride == 2)
                    foreach (Foot t in all)
                        if (t.safe)
                            queue.Enqueue(t);
                while (queue.Count > 0)
                {
                    Foot f = queue.Dequeue();
                    foreach (Foot g in Neighbors(f, stride))
                    {
                        if (g.safe)
                            continue;
                        float rise = f.p.y - g.p.y;
                        float run = cell * Mathf.Sqrt((g.i - f.i) * (g.i - f.i) + (g.j - f.j) * (g.j - f.j));
                        if (run > .30f || run == 0 || rise > .30f)
                            continue;
                        // Never skip an intermediate slope on an ascent. For a descent, sweep
                        // the entire capsule to the edge and down to the next support.
                        if (run > cell * 1.415f && rise > 0)
                            continue;
                        if (rise > run * .78129f || f.floor - g.floor > .3001f && rise > .01f ||
                            (!f.stable && rise > .005f))
                            continue;
                        if (mode == 0 &&
                            (Mathf.Abs(rise) > run * .78129f || Mathf.Abs(g.floor - f.floor) > .3001f ||
                             !g.stable || !f.stable || run > cell * 1.415f))
                            continue;
                        if (f.p.y < g.p.y ? Pass(f.p, g.p) : Pass(g.p, f.p))
                        {
                            g.next = f;
                            g.safe = true;
                            queue.Enqueue(g);
                        }
                    }
                }
            }
        }
        log.WriteLine($"ISOLATED {all.Count(f=>!f.inside)} samples with no swept route in");
        // A narrow sloping crevice can fall between adjacent grid columns. Test
        // a direct swept descent as well as the horizontal-then-vertical stair test.
        int unresolved = all.Count(f => f.inside && !f.safe && f.stable);
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (Foot f in all)
            {
                if (!f.inside || f.safe)
                    continue;
                foreach (Foot g in Neighbors(f, 4))
                {
                    if (!g.safe || g.p.y > f.p.y + .005f)
                        continue;
                    Vector3 delta = g.p - f.p;
                    if (delta.x * delta.x + delta.z * delta.z > .36f)
                        continue;
                    if (!Block(f.p, delta) && !Block(g.p, -delta) || (g.p.y <= f.p.y && Pass(g.p, f.p)))
                    {
                        f.safe = true;
                        f.next = g;
                        changed = true;
                        break;
                    }
                }
            }
        }
        log.WriteLine($"Before continuous downhill sweeps {unresolved} stable samples lacked an exit");
        // Walking is checked from every surface, independent of how it was reached.
        // Keep ledges requiring a drop separate from basins with no downhill exit.
        bool Standing(Foot f) => f.stable || !Neighbors(f).Any(g => g.inside && g.p.y < f.p.y - .005f);
        List<Foot> bad = all.Where(f => f.inside && !f.safe && Standing(f)).ToList();
        foreach (IGrouping<string, Foot> misses in all.Where(f => f.inside && !f.strict && Standing(f))
                     .GroupBy(f => f.surface))
            log.WriteLine(
                $"STEP {misses.Key} {misses.Count()} low {misses.OrderBy(f=>f.p.y).First().p-origin}");
        log.WriteLine(
            $"STRICT {label} standing {all.Count(f=>f.inside&&Standing(f))} no step route {all.Count(f=>f.inside&&!f.strict&&Standing(f))}");

        log.WriteLine(
            $"CHECK {label} exit {exit.p-origin} grid {cell} total {all.Count} inside {all.Count(f=>f.inside)} strict {all.Count(f=>f.strict)} bad {bad.Count}");
        foreach (Vector3 target in new[] { V(-17, 0, 4), V(-17, 6, 17), V(-11, 12, 3), V(0, 14, 3), V(9, 12, 3),
                                           V(13, 12, 3), V(0, -1, 0), V(0, 0, -22), V(-11, 9, -9),
                                           V(13, 9, -9) })
        {
            Foot at = all.OrderBy(t => (t.p - target).sqrMagnitude).First();
            float step = 0;
            int count = 0;
            for (Foot t = at; t.next != null; t = t.next)
            {
                step = Mathf.Max(step, Mathf.Abs(t.floor - t.next.floor));
                count++;
            }
            log.WriteLine($"PROBE {target} nearest {at.p} strict {at.strict} path {count} max step {step:F3}");
        }
        if (refine)
        {
            foreach (Vector3 test in new[] { V(-13,9.5f,1), V(-12.15f,9.41f,.45f), V(15.96f,-.48f,-9.72f) })
            {
                Foot near=all.OrderBy(f=>(test-f.p).sqrMagnitude).First();
                log.WriteLine($"LOCAL {test} nearest {near.p} stable {near.stable} exit {near.safe} strict {near.strict}");
                int n=0;
                for (Foot a=near;a!=null && n++<20;a=a.next)
                    log.WriteLine($"trace {a.p} {a.surface} strict {a.strict}");
            }
        }
        HashSet<Foot> trouble = new HashSet<Foot>(bad);
        foreach (Foot a in bad)
        {
            if (a.down)
                continue;
            List<Foot> group = new List<Foot> { a };
            a.down = true;
            for (int l = 0; l < group.Count; l++)
                foreach (Foot b in Neighbors(group[l]))
                    if (trouble.Contains(b) && !b.down && Math.Abs(b.p.y - group[l].p.y) < .35f)
                    {
                        b.down = true;
                        group.Add(b);
                    }
            Bounds bounds = new Bounds(a.p - origin, Vector3.zero);
            foreach (Foot b in group)
                bounds.Encapsulate(b.p - origin);
            log.WriteLine(
                $"BAD {group.Count} stable {group.Count(t=>t.stable)} {bounds.min:F2} {bounds.max:F2} {string.Join(",",group.Select(f=>f.surface).Distinct())}");
        }
    }
}
