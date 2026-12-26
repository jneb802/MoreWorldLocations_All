"""Sample the deck landing at 16 rotations and 16 sub-grid offsets per rotation."""

from math import sin, cos, pi, hypot, floor
from pathlib import Path
import sys

rows = [
    list(map(float, line.split()[1:]))
    for line in Path(sys.argv[1]).read_text().splitlines()
    if line.startswith("ground ")
]


def height(x, z):
    u, v = world(x, z)
    a, b = floor(u), floor(v)

    def vertex(i, j):
        y = -0.1 * ((i - dx) * s + (j - dz) * c)
        for X, Z, h, r, l, p, paint, square in rows:
            k, m = world(X, Z + 2.51)
            k, m = i - round(k), j - round(m)
            d = hypot(k, m)
            if l and (max(abs(k), abs(m)) if square else d) <= l:
                y = h
            if r and d < r:
                y = h + (y - h) * (d / r) ** p
        return y

    return sum(
        vertex(i, j) * (1 - abs(i - u)) * (1 - abs(j - v))
        for i in (a, a + 1)
        for j in (b, b + 1)
    )


def world(x, z):
    return dx + c * x + s * z, dz - s * x + c * z


all_steps = []
for k in range(16):
    c, s = cos(k * pi / 8), sin(k * pi / 8)
    for dx in (0.03, 0.28, 0.53, 0.78):
        for dz in (0.03, 0.28, 0.53, 0.78):
            all_steps.append(
                [round(3.34 - height(6.02, z + 2.51), 3) for z in (-0.7, 0, 0.7, 1)]
            )
for i in range(4):
    steps = sorted(a[i] for a in all_steps)
    print(i, min(steps), steps[128], max(steps))
print("highest minimum step across sampled approaches", max(min(a) for a in all_steps))
