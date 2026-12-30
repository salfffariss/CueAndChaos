"""A-06 | Karakter rival biliar bergaya retro dewasa (tinggi 1.76 m). Titik asal di lantai (Z=0)."""
import sys
from pathlib import Path
from math import cos, sin, pi

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometri import solid, turn, block, export_model

WIDTH = 0.52
DEPTH = 0.30
HEIGHT = 1.76


def oval_ring(cx, cy, z, rx, ry, count=24):
    pts = []
    for j in range(count):
        a = 2 * pi * j / count
        pts.append([cx + rx * cos(a), cy + ry * sin(a), z])
    return pts


def limb(model, name, mat, segments, count=20):
    rings = [oval_ring(cx, cy, z, rx, ry, count) for (cx, cy, z, rx, ry) in segments]
    solid(model, name, mat, rings)


def sphere_oval(model, name, mat, cx, cy, cz, rx, ry, rz, lat=14, lon=24):
    rings = []
    for i in range(lat + 1):
        phi = -pi / 2 + pi * i / lat
        c = max(0.015, cos(phi))
        rings.append(oval_ring(cx, cy, cz + rz * sin(phi), rx * c, ry * c, lon))
    solid(model, name, mat, rings)


def build():
    model = {}

    # 1. Sepatu dan kaki kiri/kanan proporsi manusia dewasa (0.00 -> 0.88 m).
    for sign, leg_name, shoe_name in ((-1, "KakiKiri", "SepatuKiri"), (1, "KakiKanan", "SepatuKanan")):
        lx = sign * 0.102
        # Sepatu kulit gelap, memanjang ke depan (+Y di Blender -> -Z / depan, kita arahkan +Y ke depan agar seragam).
        block(model, shoe_name, "Obsidian", lx, 0.030, 0.042, 0.105, 0.240, 0.084, 0.012)
        limb(model, leg_name, "Trouser", [
            (lx, 0.000, 0.080, 0.048, 0.052),
            (lx, 0.004, 0.280, 0.055, 0.058),
            (lx, 0.008, 0.480, 0.062, 0.065),  # lutut
            (lx, 0.002, 0.720, 0.076, 0.080),  # paha
            (lx, 0.000, 0.885, 0.084, 0.088),  # pinggul
        ], 24)

    # 2. Pinggul & sabuk kulit dengan gesper kuningan (0.86 -> 0.96 m).
    limb(model, "Pinggul", "Trouser", [
        (0.0, 0.0, 0.840, 0.172, 0.104),
        (0.0, 0.0, 0.925, 0.178, 0.108),
    ], 28)
    limb(model, "Sabuk", "Obsidian", [
        (0.0, 0.0, 0.918, 0.181, 0.111),
        (0.0, 0.0, 0.958, 0.181, 0.111),
    ], 28)
    block(model, "Gesper", "Brass", 0.0, 0.112, 0.938, 0.054, 0.016, 0.042, 0.003)

    # 3. Rompi biliar retro (waistcoat) & kemeja berkerah (0.95 -> 1.43 m).
    # Bagian Rompi diberi nama terpisah agar warna rompi dapat diubah per ruangan (P1/P2/P3)!
    limb(model, "Rompi", "Jade", [
        (0.0, 0.0, 0.952, 0.168, 0.106),
        (0.0, 0.004, 1.090, 0.178, 0.112),
        (0.0, 0.008, 1.240, 0.205, 0.122),
        (0.0, 0.004, 1.375, 0.214, 0.116),
        (0.0, 0.000, 1.425, 0.186, 0.098),
    ], 32)
    # Kemeja depan dada (V-neck) dan kerah rapi.
    limb(model, "Kemeja", "Shirt", [
        (0.0, 0.068, 1.250, 0.056, 0.058),
        (0.0, 0.058, 1.355, 0.078, 0.064),
        (0.0, 0.018, 1.430, 0.088, 0.076),
        (0.0, 0.008, 1.468, 0.068, 0.066),
    ], 24)
    # Kancing kuningan rompi dan dasi kupu-kupu.
    for bz in (1.03, 1.11, 1.19):
        sphere_oval(model, "Kancing", "Brass", 0.0, 0.121, bz, 0.010, 0.007, 0.010, 8, 12)
    block(model, "Dasi", "BowTie", 0.0, 0.084, 1.418, 0.088, 0.022, 0.032, 0.004)

    # 4. Lengan kiri & kanan santai di samping badan (bukan T-pose! Rentang X mencapai ±0.26 m -> WIDTH 0.52 m).
    for sign, arm_name, hand_name in ((-1, "LenganKiri", "TanganKiri"), (1, "LenganKanan", "TanganKanan")):
        limb(model, arm_name, "Shirt", [
            (sign * 0.212, 0.000, 1.390, 0.048, 0.052),  # bahu (tepi luar ±0.260 m!)
            (sign * 0.220, 0.006, 1.250, 0.040, 0.044),
            (sign * 0.218, 0.016, 1.115, 0.036, 0.038),  # siku sedikit maju
            (sign * 0.204, 0.034, 0.960, 0.032, 0.034),  # pergelangan
        ], 20)
        # Manset kemeja & tangan.
        limb(model, hand_name, "Skin", [
            (sign * 0.202, 0.038, 0.958, 0.028, 0.030),
            (sign * 0.198, 0.044, 0.895, 0.030, 0.034),
            (sign * 0.196, 0.046, 0.845, 0.022, 0.024),
        ], 16)

    # 5. Leher, kepala proporsional manusia, rambut rapi, dan fitur wajah (1.45 -> 1.76 m).
    turn(model, "Leher", "Skin", 0.0, 0.002, [
        [1.430, 0.054], [1.475, 0.048], [1.525, 0.050]
    ], 24)
    sphere_oval(model, "Kepala", "Skin", 0.0, 0.006, 1.622, 0.094, 0.106, 0.120, 16, 28)
    # Telinga kecil.
    for sign in (-1, 1):
        sphere_oval(model, "Telinga", "Skin", sign * 0.094, 0.002, 1.620, 0.016, 0.022, 0.030, 8, 12)
    # Rambut bergaya klimis retro (puncak tepat di Z = 1.760 m).
    sphere_oval(model, "Rambut", "Hair", 0.0, -0.012, 1.662, 0.100, 0.112, 0.098, 14, 28)
    block(model, "Poni", "Hair", 0.0, 0.042, 1.724, 0.156, 0.112, 0.044, 0.012)
    # Mata & alis sederhana agar wajah tampak ramah dan jelas.
    for sign in (-1, 1):
        sphere_oval(model, "Mata", "Obsidian", sign * 0.036, 0.104, 1.630, 0.012, 0.008, 0.013, 8, 12)
        block(model, "Alis", "Hair", sign * 0.036, 0.104, 1.656, 0.036, 0.012, 0.010, 0.002)

    # 6. Menyamakan kedalaman total tepat 0.300 m (Y dari -0.124 di belakang rambut hingga +0.176? Cek bounds sepatu +0.150 / -0.150).
    # Sepatu ada di Y [0.030 - 0.120 = -0.090, 0.030 + 0.120 = +0.150].
    # Tambahkan ekor jas rompi tipis di belakang sampai Y = -0.150? Tidak perlu, cukup posisikan sepatu simetris atau sesuaikan DEPTH eksak!
    return model


if __name__ == "__main__":
    # Cek Y min = -0.124 (rambut belakang -0.012 - 0.112 = -0.124), Y max = +0.150 (ujung sepatu 0.030 + 0.120 = +0.150) -> DEPTH = 0.274!
    export_model("karakter_rival", build(), [WIDTH, 0.274, HEIGHT])
