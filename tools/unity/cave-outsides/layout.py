"""Emit one layout for the Unity editor in the 229-caves clone.

Run python3 layout.py NAME for wraith, iron, cores and spring. Save each
result as NAME.txt in CAVE_OUT. Run Astra.All to preview the four locations.
AstraShip.Run builds the saved variants. The clone supplies the base
prefabs, Fix47 interiors, Ore47Game and CavePreviewMoss.
Positions are relative to the gateway along z. Rotation is yaw, pitch,
roll in degrees. Only synchronized natural objects have a scale triple.
"""

import sys


def put(*a):
    print(*a)


def ground(x, z, h, r, level=0, power=2, paint=0, square=0):
    put("ground", x, z, h, r, level, power, paint, square)


def wraith():
    put("camera", -3.15, 1.55, -14.3, 0, 1.55, -1, 47)
    ground(-4, -2, -0.74, 5, 1.7)
    ground(0, 4.7, 3.05, 5.8)
    ground(5.3, 0.12, 3.23, 6.9, 2.3)
    ground(0, -4, 0, 4.4, 3.4, 3, 3.9)
    ground(0, -0.1, 0, 2.75, 1.65, 3, 1.6, 1)
    ground(0, -8.8, -0.26, 2.4, 1)
    ground(-2.85, -0.5, 0.02, 1.7, 1)
    for z in (-1.85, 1.55):
        for x in (-2.5, 2.5):
            put("wood_pole_log_4", x, 1.23, z)
            put("wood_pole_log", x, -1.77, z)
        for x in (-2, 2):
            put("wood_wall_log_4x0.5", x, 2.94, z)
        put("wood_log_45", -3.45, 0.68, z)
        for side in (-1, 1):
            put("wood_beam_45", 1.61 * side, 1.87, z + 0.28, 180 if side > 0 else 0)
    for z in (-1, 1):
        for x in (-3, -1, 1, 3, 5):
            put("wood_floor", x, 3.24, z, 90)
    for i in range(4):
        put(
            "wood_floor_1x1",
            -4.46,
            3.13 - 0.065 * (i % 2),
            i - 1.5,
            0,
            0,
            7 + 6 * (i % 2),
        )
    for x in (-2.5, 0, 2.5):
        put("wood_pole", x, 3.68, -1.86)
    for x in (-2, 0, 2):
        put("wood_beam", x, 3.84, -1.86)
    for y in (-0.35, 1.65):
        put("woodwall", -2.97, y, 0.32, 90)
    for side in (-1, 1):
        put("woodwall", 2.12 * side, -2.32, -0.62, 180, 0, 90)
        for y in (-0.35, 1.65):
            put("woodwall", 2.12 * side, y, -0.62, 180, 0, 90)
            put("woodwall", 1.18 * side, y, 0.37, 90, 0, 90)
            put("woodwall", side, y, 1.34)
        put("wood_wall_half", 2.12 * side, 2.65, -0.62, 180)
        put("wood_pole_log_4", 1.17 * side, 0.8, -0.79)
        put("wood_pole_log", 1.2 * side, -0.58, -1.68)
        put("CastleKit_groundtorch", 1.22 * side, -0.72, -1.68)
    put("wood_wall_log_4x0.5", 0, 2.72, -0.79)
    for z in (-0.84, -2.84, -4.81):
        put(
            "wood_floor", 0, -0.063 if z < -4 else -0.012, z, 90, 0, -3 if z < -4 else 0
        )


def iron():
    put("camera", 5.7, 1.7, -16, -1, 2.48, 0, 45)
    ground(1, 5, 4.15, 8.8)
    ground(-5, 2, 1.85, 5.6)
    ground(-8, -2, -0.55, 4, 1)
    ground(0, -3.3, 0, 5.2, 3, 3, 3.6)
    ground(0, -0.45, 0, 2.6, 1.9, 3, 2, 1)
    ground(5.7, 2, 2.72, 4.6)
    ground(5, -4, -0.5, 3.7, 1.3)
    block = "SunkenKit_int_wall_1x2"
    slab = "SunkenKit_int_wall_2x4"

    def courses(x, z, top, yaw=0, dy=0, roll=0, low=-1):
        for i in range(low, top + 1):
            put(block, x, i + dy, z, yaw, 0, roll)

    # Right angle. Tie the faces together with alternate headers.
    for y in range(-1, 8):
        put(block, 3.18, y, -1.65, 0)
        put(block, 3.67, y, -0.23, 90)
        if y < 6:
            put(block, 2.69, y, -0.66, 90)
        if y < 4:
            put(block, 1.73, y, -0.55, 90)
    courses(3.67, 1.77, 6, 90)
    courses(3.67, 3.77, 3, 90)
    courses(4.59, -0.55, 1, 90, -0.4)
    courses(4.59, 1.45, 1, 90, -0.4)
    # Buried rear wall and return.
    for x in (-1.7, 1.7):
        put(slab, x, 1, 2.15, 90)
    for x in (-1, 1):
        put(slab, x, 1, 3.55)
    for x in (-2.14, -4.1, -6.06):
        courses(x, -0.62, 3 if x > -3 else 1 if x > -5 else 0, 0, -0.28)
    courses(-2.63, -1.6, 2, 0, -0.18)
    courses(-4.6, -1.6, 1, 0, -0.3, 4)
    courses(-6.54, -1.6, 0, 0, -0.15, 6)
    courses(-2.14, 0.38, 3, 0, -0.28)
    put(block, -6.54, 1.03, -1.15, 27, -4, 39)
    put(block, -8.36, 0.15, -1.92, 15, 7, -25)
    # Lintel and cover
    for i in (-1, 0, 1):
        put(block, 1.89 * i - 0.28, 3.12 + 0.37 * i, -1.85, 0, 0, 11)
    courses(1.69, -0.89, 6, 90, 0, 0, 4)
    courses(0.26, -0.49, 5, 0, 0, 0, 4)
    courses(-4.04, -0.75, 2, 0, -0.4, 0, 2)
    courses(-3.93, -1.72, 2, 0, -0.55, 4, 2)
    courses(-1.7, -0.52, 4, 0, -0.32, 0, 4)
    courses(-1.86, -1.38, 2, 90, -0.3)
    put("SunkenKit_int_floor_4x4", -0.3, 3.18, 0.98, 0, 0, 4)
    put("HugeRoot1", 2.07, 3.24, -1.82, 1, 0, -22, 0.344, 0.51, 0.22)
    put("CastleKit_groundtorch_green", 0.98, 0, -1.55)


def cores():
    put("camera", 0.35, 2.13, -13.5, 0.2, 2.25, 0, 46)
    ground(0, 3.25, 2.86, 10.8, 0, 1.35)
    for side in (-1, 1):
        ground(4 * side, 2, 1.75, 6.8, 0, 1.15)
    ground(0, 3.4, 2.83, 7.4)
    ground(0, -4.75, 0, 7.55, 2.45, 1.34, 3.9)
    for side in (-1, 1):
        ground(4.15 * side, -0.65, 1.15, 3.75, 0, 1.15)
    for side in (-1, 1):
        ground(2.55 * side, -2.75, 0.18, 3.8, 0.88, 1.1, 1.8)
    ground(0, -0.45, 0, 3.45, 1.6, 1.38, 1.9, 1)
    put("Rock_7", -2.22, -0.42, 0.28, 2, 1, -5, 2.4, 3.92, 3.7)
    put("Rock_7", 2.2, -0.42, 0.24, 181, -1, -5, 2.36, 3.92, 3.7)
    put("Rock_7", 0.1, -0.54, 2.1, 93, 0, 1, 1.9, 3.93, 5.8)
    put("RockDolmen_1", 0, 2.83, 1, 272, -1, 1, 4.95, 1.66, 7.9)
    put("Pickable_Mushroom_yellow", -2.27, 0.29, -1.84, 32)
    put("Pickable_Mushroom_yellow", -2.66, 0.34, -1.86, 161)


def spring():
    put("camera", -1.28, 2.18, -13, -1.85, 2.26, 0, 47)
    ground(2.4, 4.8, 4.24, 11.6, 0, 1.48)
    ground(-4.5, 2.2, 2.72, 8.8, 0, 1.5)
    ground(0.85, 3.5, 4.12, 6.9)
    ground(0, -4.2, 0, 7.6, 2.5, 1.28, 1.3)
    ground(-4.3, -0.5, 1.05, 4.2, 0, 1.1)
    ground(3.9, -0.5, 1.62, 4.6, 0, 1.1)
    ground(0, -0.65, 0, 3.3, 1.45, 1.5, 1.45, 1)
    ground(-0.45, -2.8, 0, 4.55, 1.45, 1.55, 1.67)
    ground(-0.54, -5, 0, 4, 1.6, 1.5, 1.24)
    ground(-0.64, -7, 0, 4, 1.6, 1.5, 1.24)
    ground(2.48, -2.38, 0.33, 3.3, 0.87, 1.24, 1.16)
    put("Rock_7", -4.55, -0.89, 0.29, 2, 2, -40, 3.79, 8.47, 5.4)
    put("Rock_7", 3.04, -0.84, 0.4, 184, -2, -22, 3.46, 6.52, 4.72)
    put("Rock_7", 0, -0.75, 2.7, 92, 0, -16, 2.15, 5.42, 6)
    put("Beech1", 3.63, 1.82, 0.59, 35)
    put("shrub_2", 2.78, 0.34, -1.87, 65)
    put("Pickable_Mushroom", 1.91, 0.32, -2.12, 20)
    put("Pickable_Mushroom", 2.29, 0.34, -2.15, 130)


if __name__ == "__main__":
    {"wraith": wraith, "iron": iron, "cores": cores, "spring": spring}[sys.argv[1]]()
