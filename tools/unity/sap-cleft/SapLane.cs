using UnityEngine;
using System;
public static partial class Sap256
{
    static void Lane(bool valley, float offset)
    {
        int errors = 0;
        float steep = 0, step = 0, last = 0;
        Vector3 previous = Vector3.zero;
        int n = valley ? 1200 : 360;
        for (int j = 0; j <= n; j++)
        {
            float x = valley ? offset : -9 + j * .05f;
            float z = valley ? -30 + j * .05f : 2.1f + Mathf.Clamp01((8 - Mathf.Abs(x)) / 5) * .95f + offset;
            Vector3 top = V(x, valley ? Gy(x, z) + 2 : 17, z);
            if (!Physics.SphereCast(top, radius, Vector3.down, out RaycastHit h, 8, walkMask, ignore) ||
                !Physics.Raycast(top, Vector3.down, out RaycastHit f, 8, walkMask, ignore))
            {
                errors++;
                continue;
            }
            Vector3 p = top - Vector3.up * (radius + h.distance);
            float angle = Vector3.Angle(h.normal, Vector3.up);
            steep = Mathf.Max(steep, angle);
            float diff = j == 0 ? 0 : Mathf.Abs(last - f.point.y);
            step = Mathf.Max(step, diff);
            bool clear =
                !Physics.CheckCapsule(p + Vector3.up * (radius + .006f),
                                      p + Vector3.up * (height - radius + .006f), radius, walkMask, ignore);
            if (!clear || angle > 38 || diff > .3001f ||
                j > 0 && !(previous.y < p.y ? Pass(previous, p) : Pass(p, previous)))
            {
                if (errors++ < 3)
                    log.WriteLine($"obstacle {p} slope {angle:F1} step {diff:F3} clear {clear}");
            }
            previous = p;
            last = f.point.y;
        }
        log.WriteLine(
            $"LANE valley {valley} offset {offset} max angle {steep:F1} step {step:F3} errors {errors}");
    }

    static void Approach(bool straight = false)
    {
        Vector3[] path = { V(-20, 0, 4),  V(-17, 0, 4),  V(-17, 6, 16), V(-17, 6, 17), V(-11, 6, 17),
                           V(-11, 6, 16), V(-11, 12, 4), V(-11, 12, 2), V(-9, 12, 2) };
        if (straight)
        {
            path[0] = V(-20,0,3);
            path[1] = V(-17,0,3);
            path = new[] {path[0],path[1],V(-17,0,4),path[2],path[3],path[4],path[5],path[6],path[7],path[8]};
        }
        float step = 0, last = 0;
        Vector3 prev = Vector3.zero;
        int errors = 0, samples = 0;
        for (int i = 1; i < path.Length; i++)
        {
            int count = Mathf.CeilToInt(Vector3.Distance(path[i - 1], path[i]) / .05f);
            for (int j = i == 1 ? 0 : 1; j <= count; j++)
            {
                Vector3 goal = Vector3.Lerp(path[i - 1], path[i], j / (float)count);
                Vector3 top = goal + Vector3.up * 1.6f;
                if (!Physics.SphereCast(top, radius, Vector3.down, out RaycastHit hit, 3, walkMask, ignore) ||
                    !Physics.Raycast(top, Vector3.down, out RaycastHit floor, 3, walkMask, ignore))
                {
                    errors++;
                    continue;
                }
                Vector3 p = top - Vector3.up * (radius + hit.distance);
                float diff = samples == 0 ? 0 : Mathf.Abs(floor.point.y - last);
                step = Mathf.Max(step, diff);
                bool blocked =
                    Physics.CheckCapsule(p + Vector3.up * (radius + .006f),
                                         p + Vector3.up * (height - radius + .006f), radius, walkMask, ignore);
                if (blocked || diff > .3001f || Mathf.Abs(p.y - goal.y) > .35f ||
                    hit.normal.y < Mathf.Cos(38 * Mathf.Deg2Rad) ||
                    samples > 0 && !(prev.y < p.y ? Pass(prev, p) : Pass(p, prev)))
                    if (errors++ < 8)
                        log.WriteLine($"stair {p} change {diff} blocked {blocked} normal {hit.normal}");
                samples++;
                prev = p;
                last = floor.point.y;
            }
        }
        log.WriteLine($"APPROACH samples {samples} step {step:F3} errors {errors}");
    }
}
