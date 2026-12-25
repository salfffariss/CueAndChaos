"""A-01 | Meja biliar CNC. Titik asal di lantai, ukuran 2,50 x 1,40 x 0,85 m."""
import sys
from pathlib import Path
from math import cos, sin, pi

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometri import block, turn, disk, strip, face, solid, export_model

# Koordinat pusat pocket, muka bantalan, ketinggian kain dan bibir meja.
X = 1.126
Y = 0.576
R_CORNER = 0.076
R_SIDE = 0.071
BED = 0.795
RAIL = 0.85
STEP = pi / 24


def patch(model, part, mat, a, b, c, reflect):
    if reflect:
        face(model, part, mat, [a, c, b])
    else:
        face(model, part, mat, [a, b, c])


def cloth(model, sx, sy):
    # Satu kuadran bidang permainan. Dua potongan lingkaran benar-benar terbuka.
    path = [[0, 0], [X, 0]]
    for j in range(13):
        a = (12 + j) * STEP
        path.append([X + R_CORNER * cos(a), Y - R_CORNER * sin(a)])
    for j in range(13):
        a = j * STEP
        path.append([R_SIDE * cos(a), Y - R_SIDE * sin(a)])
    center = [sx * X * 0.5, sy * Y * 0.5, BED]
    low = [center[0], center[1], BED - 0.032]
    for j in range(len(path)):
        p = path[j]
        q = path[(j + 1) % len(path)]
        a = [sx * p[0], sy * p[1], BED]
        b = [sx * q[0], sy * q[1], BED]
        c = [b[0], b[1], BED - 0.032]
        d = [a[0], a[1], BED - 0.032]
        patch(model, "Kain", "Felt", center, a, b, sx * sy < 0)
        patch(model, "Kain", "Felt", low, c, d, sx * sy < 0)
        if j > 0 and j < len(path) - 1:
            patch(model, "Kain", "Felt", a, d, c, sx * sy < 0)
            patch(model, "Kain", "Felt", a, c, b, sx * sy < 0)


def pocket(model, x, y, corner):
    # Keranjang berongga. Dasar menahan bola jauh di bawah bidang permainan.
    r = R_CORNER if corner else R_SIDE
    turn(model, "Kantong", "Pocket", x, y, [
        [0.561, 0.047], [0.568, 0.056], [0.668, r + 0.003],
        [0.759, r + 0.003], [0.778, r], [0.778, r - 0.005],
        [0.669, r - 0.006], [0.579, 0.045]], 48)
    # Gelang berlubang mengikuti dinding luar keranjang. Jangan menutup jalur jatuh bola.
    bands = [disk(x, y, z, radius, 48) for z, radius in [
        (0.613, r - .009), (0.615, r - .003), (0.625, r - .001),
        (0.627, r - .007), (0.627, r - .011), (0.613, r - .011)]]
    for a, b in zip(bands, bands[1:] + bands[:1]):
        strip(model, "GelangKantong", "OldGold", a, b, True)
    # Bibir 270 derajat di sudut dan 180 derajat di samping.
    first = 0
    count = 24
    if corner:
        count = 36
        if x > 0 and y > 0:
            first = -12
        if x < 0 and y > 0:
            first = 0
        if x < 0 and y < 0:
            first = 12
        if x > 0 and y < 0:
            first = 24
    elif y < 0:
        first = 24
    # Penampang dari dinding bagian dalam menuju pelat kuningan luar.
    prev = []
    for j in range(count + 1):
        a = (first + j) * STEP
        u = cos(a)
        v = sin(a)
        outside = 0.124 / max(abs(u), abs(v))
        if corner and u * x > 0 and v * y > 0:
            outside = 0.124
        profile = [
            [r - 0.005, 0.762], [r - 0.005, 0.838], [r, 0.846],
            [r + 0.012, 0.846], [r + 0.016, 0.850], [outside - 0.005, 0.850],
            [outside, 0.845], [outside, 0.789], [outside - 0.005, 0.783],
            [outside - 0.009, 0.703], [r + 0.009, 0.703], [r + 0.009, 0.762]]
        section = []
        for p in profile:
            section.append([x + u * p[0], y + v * p[0], p[1]])
        if j > 0:
            for n in range(len(section)):
                k = (n + 1) % len(section)
                part = "Kulit"
                mat = "Leather"
                if n >= 3 and n <= 7:
                    part = "Pelat"
                    mat = "Brass"
                face(model, part, mat, [prev[n], prev[k], section[k], section[n]])
        prev = section


def rail(model, side, half):
    # half = 0 untuk rel pendek, -1/+1 untuk separuh rel panjang.
    cross = half == 0
    mid = 0
    extent = 0.452
    edge = X
    if not cross:
        mid = half * 0.563
        extent = 0.439
        edge = Y
    for item in [
        ["Bingkai", "Walnut", 0.8165, 0.065, 0.124, 0.062, 0.004],
        ["LisAtas", "Brass", 0.781, 0.008, 0.119, 0.062, 0.001],
        ["Panel", "Rosewood", 0.696, 0.164, 0.087, 0.047, 0.005],
        ["LisBawah", "OldGold", 0.618, 0.012, 0.090, 0.047, 0.002]]:
        loc = side * (edge + item[5])
        if cross:
            block(model, item[0], item[1], loc, mid, item[2], item[4], extent*2, item[3], item[6])
        else:
            block(model, item[0], item[1], mid, loc, item[2], extent*2, item[4], item[3], item[6])

    # Bentuk trapesium pada ujung karet menyisakan mulut pocket.
    layers = []
    for p in [[0.795, 0.014], [0.831, 0.0], [0.842, 0.008], [0.848, 0.023]]:
        z = p[0]
        f = p[1]
        if cross:
            shape = [[1.10 + f, -0.465 - f], [1.132, -0.497],
                     [1.132, 0.497], [1.10 + f, 0.465 + f]]
        else:
            shape = [[0.066 - 0.18 * f, 0.55 + f], [1.015 + f, 0.55 + f],
                     [1.047, 0.582], [0.060, 0.582]]
        ring = []
        for pt in shape:
            if cross:
                ring.append([side * pt[0], pt[1], z])
            else:
                ring.append([half * pt[0], side * pt[1], z])
        if (cross and side < 0) or ((not cross) and half * side < 0):
            ring.reverse()
        layers.append(ring)
    solid(model, "Bantalan", "Cushion", layers)


def diamond(model, x, y):
    # Titik bidik rata dengan lis luar.
    layers = []
    for z in [0.8487, 0.850]:
        layers.append([[x - 0.014, y, z], [x, y - 0.014, z],
                       [x + 0.014, y, z], [x, y + 0.014, z]])
    solid(model, "Penanda", "Pearl", layers)


def leg(model, x, y):
    turn(model, "Kaki", "Walnut", x, y, [
        [0.044, 0.078], [0.067, 0.084], [0.09, 0.082],
        [0.115, 0.068], [0.215, 0.066], [0.386, 0.092],
        [0.430, 0.102], [0.456, 0.101], [0.468, 0.084],
        [0.504, 0.084], [0.532, 0.112], [0.632, 0.112]], 16)
    turn(model, "AlasKaki", "OldGold", x, y, [
        [0, 0.076], [0.012, 0.086], [0.045, 0.086], [0.054, 0.079]], 32)
    turn(model, "CincinKaki", "Brass", x, y, [
        [0.456, 0.098], [0.466, 0.104], [0.476, 0.104], [0.481, 0.09]], 32)
    block(model, "Dudukan", "Rosewood", x, y, 0.636, 0.25, 0.25, 0.124, 0.009)


def build():
    model = {}
    block(model, "Rangka", "Walnut", 0, 0, 0.698, 2.07, 0.957, 0.13, 0.010)
    for sy in [-1, 1]:
        pocket(model, 0, sy * Y, False)
        rail(model, sy, 0)
        for i in [-1, 0, 1]:
            diamond(model, sy * 1.186, i * 0.275)
        for sx in [-1, 1]:
            cloth(model, sx, sy)
            rail(model, sy, sx)
            pocket(model, sx * X, sy * Y, True)
            leg(model, sx * 0.882, sy * 0.392)
            for i in range(1, 4):
                diamond(model, sx * i * 0.275, sy * 0.638)
    return model


if __name__ == "__main__":
    export_model("meja_biliar", build(), [2.5, 1.4, 0.85])
