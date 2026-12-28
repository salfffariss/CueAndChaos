"""A-05 | Piala Juara CNC. Titik asal di tengah alas (Z=0), tinggi 0.68 m."""
import sys
from pathlib import Path
from math import cos, sin, pi

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometri import turn, solid, export_model

WIDTH = 0.46
DEPTH = 0.30
HEIGHT = 0.68


def build():
    model = {}
    # Alas bertingkat gelap dengan pelat emas.
    turn(model, "AlasPiala", "Obsidian", 0.0, 0.0, [
        [0.000, 0.150], [0.055, 0.150], [0.068, 0.132], [0.120, 0.126], [0.138, 0.105]
    ], 40)
    turn(model, "PlakatEmas", "GoldBright", 0.0, 0.0, [
        [0.054, 0.150], [0.064, 0.146], [0.122, 0.128], [0.134, 0.122]
    ], 40)

    # Batang piala berprofil klasik emas.
    turn(model, "Batang", "GoldBright", 0.0, 0.0, [
        [0.138, 0.095], [0.165, 0.056], [0.215, 0.032], [0.255, 0.055],
        [0.295, 0.032], [0.345, 0.052], [0.370, 0.088]
    ], 36)

    # Mangkuk piala emas melengkung sampai puncak Z = 0.68 m.
    turn(model, "Mangkuk", "GoldBright", 0.0, 0.0, [
        [0.370, 0.082], [0.405, 0.118], [0.465, 0.138], [0.545, 0.145],
        [0.620, 0.148], [0.662, 0.150], [HEIGHT, 0.142]
    ], 44)
    # Cincin hiasan di tengah dan bibir mangkuk.
    turn(model, "LisMangkuk", "OldGold", 0.0, 0.0, [
        [0.648, 0.149], [0.664, 0.150], [0.674, 0.148]
    ], 44)

    # Dua pegangan melengkung simetris pada sumbu X (membentang tepat sampai ±0.23 m -> lebar 0.46 m).
    tube_r = 0.013
    for sign in (-1, 1):
        spine = [
            (0.125, 0.620),
            (0.185, 0.632),
            (0.217, 0.595),
            (0.217, 0.562),
            (0.217, 0.530),
            (0.188, 0.472),
            (0.135, 0.435),
            (0.100, 0.415),
        ]
        rings = []
        for idx, (rx, rz) in enumerate(spine):
            px = sign * rx
            if idx == 0:
                tx, tz = sign * (spine[1][0] - rx), spine[1][1] - rz
            elif idx == len(spine) - 1:
                tx, tz = sign * (rx - spine[idx - 1][0]), rz - spine[idx - 1][1]
            else:
                tx, tz = sign * (spine[idx + 1][0] - spine[idx - 1][0]), spine[idx + 1][1] - spine[idx - 1][1]
            length = (tx * tx + tz * tz) ** 0.5 or 1.0
            nx, nz = -tz / length, tx / length
            ring = []
            for j in range(16):
                a = 2 * pi * j / 16
                ca, sa = cos(a), sin(a)
                ring.append([px + tube_r * ca * nx, tube_r * sa, rz + tube_r * ca * nz])
            rings.append(ring)
        solid(model, "Pegangan", "GoldBright", rings)
    return model


if __name__ == "__main__":
    export_model("piala_juara", build(), [WIDTH, DEPTH, HEIGHT])
