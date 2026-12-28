"""A-03 | Lampu gantung tiga kap CNC. Titik asal di tengah alas (Z=0), tinggi 0.90 m."""
import sys
from pathlib import Path
from math import cos, sin, pi

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometri import solid, disk, turn, block, export_model

WIDTH = 1.92
DEPTH = 0.52
HEIGHT = 0.90
SHADE_XS = (-0.70, 0.0, 0.70)


def build():
    model = {}
    # Palang utama kuningan dan dua tiang gantung ke plafon (Z = 0.90 m di langit-langit).
    bar_z = 0.56
    bar_r = 0.022
    bar_end = 0.78
    bar_rings = []
    for x in (-bar_end, bar_end):
        ring = []
        for j in range(28):
            a = 2 * pi * j / 28
            ring.append([x, bar_r * cos(a), bar_z + bar_r * sin(a)])
        bar_rings.append(ring)
    solid(model, "PipaUtama", "Brass", bar_rings)

    # Tutup ujung palang dan kanopi plafon.
    for sign in (-1, 1):
        cx = sign * bar_end
        turn(model, "UjungPipa", "OldGold", cx, 0.0, [
            [bar_z - 0.030, 0.014], [bar_z - 0.026, 0.028], [bar_z + 0.026, 0.028], [bar_z + 0.030, 0.014]
        ], 24)
        px = sign * 0.52
        turn(model, "TiangGantung", "Brass", px, 0.0, [
            [bar_z + 0.015, 0.015], [0.855, 0.015]
        ], 24)
        turn(model, "Kanopi", "Walnut", px, 0.0, [
            [0.850, 0.030], [0.865, 0.088], [0.892, 0.095], [HEIGHT, 0.090]
        ], 32)
        turn(model, "CincinKanopi", "Brass", px, 0.0, [
            [0.840, 0.022], [0.855, 0.042], [0.865, 0.042]
        ], 24)

    # Tiga kap hijau retro berbingkai emas dan bohlam bercahaya di bagian bawah (Z >= 0).
    for sx in SHADE_XS:
        # Leher kuningan dari palang menuju puncak kap.
        turn(model, "LeherKap", "Brass", sx, 0.0, [
            [0.320, 0.042], [0.345, 0.056], [0.380, 0.046], [0.415, 0.024], [bar_z, 0.022]
        ], 28)
        # Kap kerucut hijau dengan bingkai bawah emas.
        turn(model, "KapHijau", "ShadeGreen", sx, 0.0, [
            [0.026, 0.254], [0.085, 0.228], [0.165, 0.184], [0.255, 0.122], [0.320, 0.064]
        ], 40)
        # Bingkai bawah emas (tepi luar mencapai radius 0.26 -> lebar total 0.52, bentang X = 1.96).
        turn(model, "BingkaiEmas", "Brass", sx, 0.0, [
            [0.008, 0.252], [0.014, 0.260], [0.026, 0.260], [0.032, 0.252]
        ], 40)
        # Bohlam / diffuser bercahaya di dasar kap (menyentuh Z = 0.000).
        turn(model, "Bohlam", "BulbGlow", sx, 0.0, [
            [0.000, 0.068], [0.014, 0.126], [0.032, 0.178], [0.052, 0.205], [0.070, 0.172]
        ], 32)

    # Pelat penghubung kayu di plafon agar kokoh secara visual.
    block(model, "BalokPlafon", "Walnut", 0.0, 0.0, HEIGHT - 0.016, 1.24, 0.16, 0.032, 0.005)
    return model


if __name__ == "__main__":
    export_model("lampu_gantung", build(), [WIDTH, DEPTH, HEIGHT])
