"""A-04 | Dispenser skill CNC. Titik asal di tengah alas (Z=0), tinggi 1.18 m."""
import sys
from pathlib import Path
from math import cos, sin, pi

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometri import turn, solid, export_model

WIDTH = 0.52
DEPTH = 0.52
HEIGHT = 1.18


def build():
    model = {}
    # Alas bertingkat walnut dan kuningan.
    turn(model, "AlasKayu", "Walnut", 0.0, 0.0, [
        [0.000, 0.260], [0.038, 0.260], [0.052, 0.242], [0.095, 0.220], [0.115, 0.180]
    ], 36)
    turn(model, "LisAlas", "Brass", 0.0, 0.0, [
        [0.036, 0.260], [0.048, 0.258], [0.095, 0.224], [0.108, 0.220]
    ], 36)

    # Tiang utama gelap dengan aksen cincin kuningan.
    turn(model, "Tiang", "Jade", 0.0, 0.0, [
        [0.115, 0.118], [0.180, 0.092], [0.740, 0.076], [0.805, 0.095]
    ], 32)
    for cz in (0.21, 0.50, 0.78):
        turn(model, "CincinTiang", "Brass", 0.0, 0.0, [
            [cz - 0.014, 0.088], [cz - 0.008, 0.104], [cz + 0.008, 0.104], [cz + 0.014, 0.088]
        ], 32)

    # Dudukan mangkuk di atas tiang.
    turn(model, "DudukanOrb", "Walnut", 0.0, 0.0, [
        [0.805, 0.115], [0.835, 0.175], [0.875, 0.195], [0.900, 0.178]
    ], 36)
    turn(model, "CincinDudukan", "Brass", 0.0, 0.0, [
        [0.870, 0.198], [0.888, 0.204], [0.905, 0.192]
    ], 36)

    # Empat penyangga lengkung kecil di sekeliling orb.
    for i in range(4):
        ang = i * pi / 2 + pi / 4
        rings = []
        for z, rad, thick in [(0.88, 0.172, 0.013), (0.95, 0.192, 0.011), (1.03, 0.184, 0.010), (1.09, 0.156, 0.008)]:
            cx = rad * cos(ang)
            cy = rad * sin(ang)
            ring = []
            for j in range(12):
                a = 2 * pi * j / 12
                ring.append([cx + thick * cos(a), cy + thick * sin(a), z])
            rings.append(ring)
        solid(model, "Penyangga", "Brass", rings)

    # Orb bercahaya (puncak Z = 1.18 m, jari-jari 0.125 m berpusat di Z = 1.055 m).
    orb_profile = []
    cz, r = 1.055, 0.125
    steps = 18
    for i in range(steps + 1):
        phi = -pi / 2 + pi * i / steps
        rad = max(0.004, r * cos(phi))
        orb_profile.append([cz + r * sin(phi), rad])
    turn(model, "Orb", "OrbGlow", 0.0, 0.0, orb_profile, 36)
    return model


if __name__ == "__main__":
    export_model("dispenser_skill", build(), [WIDTH, DEPTH, HEIGHT])
