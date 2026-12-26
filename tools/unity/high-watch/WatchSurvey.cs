using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static partial class Watch255
{
    // Sample a swept player in both directions on the intended line, independently of the grid search.
    static void Line(float offset)
    {
        Vector3[] points = { V(-23, 0, -7), V(-14, 0, -7), V(6, 10, -7),  V(7, 10, -7),
                             V(7, 10, -3),  V(6, 10, -3),  V(-4, 15, -3), V(-5, 15, -3),
                             V(-5, 15, 1),  V(-4, 15, 1),  V(8, 21, 1),   TowerPoint(V(13, 21, 1)) };
        // Offset straight runs laterally. Keep each toe and crest at the measured x.
        for (int i = 0; i < points.Length; i++)
            points[i] += V(i == 3 || i == 4 || i == 7 || i == 8 ? offset : 0, 0, offset);
        for (int reverse = 0; reverse < 2; reverse++)
        {
            Vector3 prev = Vector3.zero;
            float last = 0, step = 0;
            int fail = 0, n = 0;
            for (int i = 1; i < points.Length; i++)
            {
                int count = Mathf.CeilToInt((points[i] - points[i - 1]).magnitude / .05f);
                for (int j = i == 1 ? 0 : 1; j <= count; j++)
                {
                    Vector3 goal = Vector3.Lerp(points[i - 1], points[i], j / (float)count);
                    Vector3 top = goal + Vector3.up * 1.2f;
                    RaycastHit h, f;
                    if (!Physics.SphereCast(top, radius, Vector3.down, out h, 2, walkMask, ignore) ||
                        !Physics.Raycast(top, Vector3.down, out f, 2, walkMask, ignore))
                    {
                        if (fail++ < 4)
                            log.WriteLine($"missing {goal}");
                        continue;
                    }
                    Vector3 p = top - Vector3.up * (radius + h.distance);
                    bool clear =
                        !Physics.CheckCapsule(p + Vector3.up * (radius + .006f),
                                              p + Vector3.up * (height - radius + .006f), radius, walkMask, ignore);
                    float dy = n == 0 ? 0 : Mathf.Abs(f.point.y - last);
                    step = Mathf.Max(dy, step);
                    bool sweep = n == 0 || (prev.y < p.y ? Pass(prev, p) : Pass(p, prev));
                    if (!clear || !sweep || dy > .3001f || Mathf.Abs(p.y - goal.y) > .30f)
                    {
                        if (fail++ < 8)
                            log.WriteLine(
                                $"obstacle {goal:F2} {f.collider.transform.root.name} {f.collider.GetComponentInParent<ZNetView>()?.name} clear {clear} sweep {sweep} rise {dy:F3} normal {h.normal.y:F2} near {string.Join(",",Physics.OverlapCapsule(p+Vector3.up*(radius+.006f),p+Vector3.up*(height-radius+.006f),radius,walkMask,ignore).Select(c=>c.GetComponentInParent<ZNetView>()?.name))}");
                    }
                    n++;
                    prev = p;
                    last = f.point.y;
                }
            }
            log.WriteLine($"LINE {offset} reverse {reverse} samples {n} max step {step:F3} fail {fail}");
            Array.Reverse(points);
        }
    }
    static void Survey()
    {
        Collider[] stone = Pieces()
                               .Where(t => t.name.Contains("_mistlands"))
                               .SelectMany(t => t.GetComponentsInChildren<Collider>())
                               .Where(c => !c.isTrigger)
                               .ToArray();
        foreach (int slope in new[] { 0, 5, 10, 15 })
        {
            for (int k = 0; k < (slope == 0 ? 1 : 8); k++)
            {
                Vector3 tilt = Quaternion.Euler(0, k * 45, 0) * Vector3.forward * Mathf.Tan(slope * Mathf.Deg2Rad);
                Ground((x, z) => x * tilt.x + z * tilt.z, k % 2 * .47f, k % 3 * .41f - .41f);
                Transform birch = Pieces().Single(t => t.name.EndsWith("Birch2_aut"));
                Vector3 tree = birch.position;
                log.WriteLine($"ROOT slope {slope} bearing {45*k} gap {tree.y-Gy(tree.x,tree.z):F3}");
                int gaps = 0, open = 0, posts = 0;
                // Scan through the centre of the foot from outside the rock at boot and eye height.
                for (int i = 0; i < 128; i++)
                {
                    Vector3 dir = Quaternion.Euler(0, i * 360f / 128, 0) * Vector3.forward;
                    foreach (float level in new[] { .1f, .6f, 1.7f })
                    {
                        Vector3 from = V(3, 0, 2) + dir * 27;
                        from.y = Gy(from.x, from.z) + level;
                        Ray ray = new Ray(from, V(3, Gy(3, 2) + level, 2) - from);
                        if (!stone.Any(c => c.Raycast(ray, out RaycastHit h, 29)))
                            open++;
                    }
                }
                Transform[] pieces = Pieces();
                foreach (Transform t in pieces.Where(t => t.name.EndsWith("wood_pole2") && t.position.y < 14 &&
                                                          t.position.x >= -11 && t.position.x < 9.2f))
                {
                    Vector3 p = t.position;
                    if (pieces.Any(u => u.name == t.name && (u.position - p + Vector3.up * 2).sqrMagnitude < .001f))
                        continue;
                    posts++;
                    if (p.y - 1 > Gy(p.x, p.z) + .01f &&
                        !stone.Any(c =>
                                       c.Raycast(new Ray(p + Vector3.up * 2, Vector3.down), out RaycastHit h, 3.01f)))
                    {
                        gaps++;
                        log.WriteLine($"post gap {p}");
                    }
                }
                log.WriteLine($"FOOT slope {slope} bearing {45*k} open {open}/384 post gaps {gaps}/{posts}");
                if (slope == 15)
                    Support();
            }
        }
        Ground((x, z) => 0);
        foreach (float d in new[] { 0, .3f, -.3f })
            Line(d);
    }
}
