using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static partial class Fort259
{
    // Sample a swept player in both directions on the intended line, independently of the grid search.

    static void Routes()
    {
        foreach (float offset in new[] { 0, .16f, -.16f })
        {
            float x = 7 + offset;
            Line("log", offset,
                 new[] { V(x, 0, -16.5f), V(x, 0, -16.08f), V(x, 1, -14.08f), V(x, 1.32f, -13.7f), V(x, 1.32f, -8.3f),
                         V(x, 1, -7.92f), V(x, 0, -5.92f), V(x, 0, -5.6f) }
                     .Select(p => V(6, 0, -11) + Quaternion.Euler(0, -45, 0) * (p - V(7, 0, -11)))
                     .ToArray());
            Line("tower", offset,
                 new[] { V(-9 + offset, 0, -8.5f), V(-9 + offset, 0, -8), V(-9 + offset, 4, 0),
                         V(-9 + offset, 4, 7 + offset), V(-8, 4, 7 + offset), V(0, 8, 7 + offset),
                         V(1 + offset, 8, 7 + offset), V(1 + offset, 8, 9 + offset), V(-6, 8, 9 + offset),
                         V(-10, 10, 9 + offset), V(-12, 10, 9 + offset) });
            Line("chest", offset, new[] { V(1 + offset, 8, 9), V(1 + offset, 8, 13), V(-3, 8, 13) });
            Line("hut", offset, new[] { V(-9, 4, 1 + offset), V(-7 + offset, 4, 1 + offset), V(-7 + offset, 4, 4) });
        }
    }
    static void Line(string name, float offset, Vector3[] points)
    {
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
            log.WriteLine($"LINE {name} {offset} reverse {reverse} samples {n} max step {step:F3} fail {fail}");
            Array.Reverse(points);
        }
    }
}
