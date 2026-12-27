"""Run with numpy and UnityPy: python depths.py REPLAY_DIR OLD_BUNDLES NEW_BUNDLES.
Fort259.SeedCounts supplies the raw height grids. Water is 30 m. Terrain under a raised
walk gives an upper bound on depth. The Fort chest is on the upper deck.
"""

import csv, numpy as np, math, sys, UnityPy
from pathlib import Path
from functools import lru_cache


@lru_cache(None)
def modifiers(n, fix):
    e = UnityPy.load((Path(sys.argv[2 + int(fix)]) / n.lower()).read_bytes())
    rows = []
    for o in e.objects:
        if o.type.name != "MonoBehaviour":
            continue
        data = o.read_typetree()
        if "m_levelRadius" not in data:
            continue
        pos = (
            o.read().m_GameObject.read().m_Component[0].component.read().m_LocalPosition
        )
        rows.append(
            (
                data["m_sortOrder"],
                pos.x,
                pos.z,
                pos.y + data["m_levelOffset"],
                data["m_levelRadius"] if data["m_level"] else 0,
                data["m_square"],
                data["m_smoothRadius"] if data["m_smooth"] else 0,
                data["m_smoothPower"],
            )
        )
    return sorted(rows)


d = Path(sys.argv[1])


def line(*pts):
    return np.concatenate(
        [
            np.linspace(a, b, math.ceil(math.dist(a, b) * 10) + 1)
            for a, b in zip(pts, pts[1:])
        ]
    )


@lru_cache(None)
def routes(n):
    radius = 6.7 if "Hall" in n else 6.8
    ring = [
        (radius * math.sin(i * 0.0174533), radius * math.cos(i * 0.0174533))
        for i in range(361)
    ]
    if "Ships" in n:
        return (
            [(0, -6), (0, 6)],
            (2.8, -17),
            (8.7, 10.7),
            [
                line((x, -13), (x, 11), (0, 11.6), (0, 14))
                for s in [-1, 1]
                for x in [s * 2.9, s * 3.55, s * 4.2]
            ]
            + [
                line((-4, 0), (3.5, 0)),
                line((6, 10), (7.08, 9.47)),
                line((2.8, -17), (3.5, -13)),
                line((6, 10), (7.17, 9.19)),
                line((-13, 3), (-12.09, 2.06)),
                line((-14.21, 4.18), (-13.93, 3.90), (-11.20, 1.17)),
                line((5.05, 10.72), (5.4, 10.52), (8.74, 8.59)),
            ]
            + [line((x, -12), (x, -8)) for x in (8.48, 8.78)]
            + [
                route
                for o in (-0.55, 0, 0.55)
                for route in [
                    line((4, -10 + o), (10, -10 + o), (10, -7)),
                    line(
                        (3.65, 11),
                        (4, 12.07 + o / 5.5),
                        (7.3, 12.07 + o / 5.5),
                        (7.3, 11.6),
                    ),
                    line((-4, o), (3.5, o)),
                ]
            ],
        )
    if "Pit" in n:
        return (
            [(0, 0)],
            (-4, -18.8),
            (-8.1, 10),
            [line((x, -18.8), (x, -7)) for x in [-6.43, -4, -1.57]]
            + [
                line((-7, -8), (-8, -8.9), (-8, -10), (-13, -10)),
                line((-7, -8), (-6, 0), (-7, 10), (-1, 9), (5, 5)),
                line((10, 0), (5, 0)),
                ring,
            ],
        )
    if "Hall" in n:
        return (
            [(0, 0)],
            (0, -19),
            (0, 13.58),
            [line((x, -19), (x, -3)) for x in [-0.44, 0, 0.44]]
            + [ring]
            + [line((-4.3, z), (4.3, z)) for z in (12.54, 12.64, 12.74)]
            + [
                r
                for x in (-0.44, 0, 0.44)
                for s in [-1, 1]
                for r in [
                    line((12 * s, x), (4 * s, x)),
                    line(
                        (x, 4),
                        (x, 8.5),
                        (1.32 * s, 9.63),
                        (1.45 * s, 10),
                        (1.45 * s, 12),
                    ),
                ]
            ],
        )
    paths = []
    for o in [-0.16, 0, 0.16]:

        def bridge(z):
            return (
                2 + 0.92387953 * 5 * o - 0.38268343 * z,
                -11 + 0.38268343 * 5 * o + 0.92387953 * z,
            )

        paths.extend(
            [
                line(bridge(-5.45), bridge(5.45), (1, -3 + o)),
                line(
                    (1, -3 + o),
                    (-9 + o, -3 + o),
                    (-9 + o, 5 + o),
                    (1 + o, 5 + o),
                    (1 + o, 7 + o),
                    (-12, 7 + o),
                ),
                line((1 + o, 5), (1 + o, 1 + o), (-7, 1 + o), (-7, 2 + o)),
                line((-9 + o, -1), (-9 + o, 1 + o), (-6, 1 + o)),
            ]
        )
    return [(9.5, 12.5)], (4.09, -16.04), (-7, 3.4), paths


def report(row, fix):
    n = row["site"]
    x, z = float(row["x"]), float(row["z"])
    u, v = x % 1, z % 1
    y = 30 if fix else float(row["mesh"])
    h = (
        np.fromfile(
            d / ("".join(row[k] for k in ["seed", "pass", "site", "index"]) + ".bin"),
            dtype="f",
        )
        .reshape(45, 45)
        .astype(float)
    )
    zz, xx = np.mgrid[-22:23, -22:23]
    for _, a, b, e, r, s, m, p in modifiers(n, fix):
        dx = xx - math.floor(a + u + 0.5)
        dz = zz - math.floor(b + v + 0.5)
        dist = np.hypot(dx, dz)
        target = y + e
        if r:
            h[np.maximum(abs(dx), abs(dz)) <= math.ceil(r) if s else dist <= r] = target
        if m:
            h += (target - h) * np.maximum(0, 1 - (dist / m) ** p)

    def sample(pts):
        xx, zz = np.array(pts).T + np.array([[u + 22], [v + 22]])
        i, j = xx.astype(int), zz.astype(int)
        a, b = xx - i, zz - j
        l, r, t, f = h[j, i], h[j, i + 1], h[j + 1, i], h[j + 1, i + 1]
        return np.maximum(
            0,
            30
            - np.where(
                a + b <= 1,
                l + (r - l) * a + (t - l) * b,
                f + (t - f) * (1 - a) + (r - f) * (1 - b),
            ),
        )

    jets, start, chest, lines = routes(n)
    center, entrance, loot, *fire = sample([(0, 0), start, chest] + jets)
    if "Tree" in n:
        loot = max(0, 30 - y - 8.1)
    pts = np.concatenate(lines)
    depth = sample(pts)
    i = depth.argmax()
    return [
        round(center, 4),
        round(fire[0], 4),
        round(fire[1], 4) if len(fire) > 1 else "",
        round(entrance, 4),
        round(loot, 4),
        round(depth[i], 4),
        *np.round(pts[i], 4),
    ]


rows = list(csv.DictReader(open(d / "sites.csv")))
with open("depths.csv", "w") as f:
    w = csv.writer(f)
    w.writerow(
        list(rows[0])
        + [
            s + "_" + k
            for s in ["old", "fixed"]
            for k in "centre jet1 jet2 entry loot walkMax worstX worstZ".split()
        ]
    )
    for r in rows:
        w.writerow(list(r.values()) + report(r, False) + report(r, True))
