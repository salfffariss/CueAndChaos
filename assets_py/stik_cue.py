"""A-02 | Stik cue CNC. Titik kontak kapur pada (0, 0, 0), mengarah +X."""
import sys
from pathlib import Path
from math import sin, cos, pi

sys.path.insert(0, str(Path(__file__).resolve().parent))
from geometri import solid, face, export_model

LENGTH = 1.47
SIDES = 48


def shaft(model, name, mat, profile):
    # Jarak dari ujung stik selalu positif. Model memanjang ke sumbu X negatif.
    rings = []
    for p in profile:
        circle = []
        for i in range(SIDES):
            a = i * 2 * pi / SIDES
            circle.append([-p[0], p[1] * cos(a), p[1] * sin(a)])
        rings.append(circle)
    solid(model, name, mat, rings)


def build():
    model = {}
    shaft(model, "Bumper", "Grip", [
        [LENGTH, 0.0100], [1.468, 0.0120], [1.461, 0.0128], [1.458, 0.0120]])
    shaft(model, "Butt", "Rosewood", [
        [1.458, 0.0140], [1.455, 0.0160], [1.447, 0.0160], [1.401, 0.0157]])
    shaft(model, "ButtRing", "Brass", [[1.401, 0.0158], [1.395, 0.0158]])
    shaft(model, "Sleeve", "Jade", [[1.395, 0.0157], [1.340, 0.0155]])
    shaft(model, "CapRing", "Pearl", [[1.34, 0.0156], [1.335, 0.0156]])
    shaft(model, "Grip", "Grip", [[1.335, 0.0155], [1.028, 0.0140]])
    for j in range(21):
        x = 1.325 - 0.0144 * j
        r = 0.014 + (x - 1.028) * 0.0015 / 0.307
        shaft(model, "GripWrap", "Jade", [[x, r + 0.00022], [x - 0.0024, r + 0.00022]])
    shaft(model, "WrapRing", "Brass", [[1.028, 0.0142], [1.020, 0.0142]])
    shaft(model, "Forearm", "Rosewood", [[1.02, 0.014], [0.772, 0.011]])
    # Empat intarsia berpasangan pada kayu di depan pegangan.
    for j in range(4):
        a = j * pi / 2
        for k in [0, 1]:
            t = a + k * pi / 4
            stem = []
            for p in [[1.008, 0], [0.985, -0.226], [0.799 + k * 0.055, 0], [0.985, 0.226]]:
                r = 0.011 + (p[0] - 0.772) * 0.003 / 0.248 + 0.00018
                stem.append([-p[0], r * cos(t + p[1]), r * sin(t + p[1])])
            # Dua segitiga bertemu di punggung, mengikuti tirus batang.
            name = "PointsGold" if k == 0 else "PointsPearl"
            material = "Brass" if k == 0 else "Pearl"
            face(model, name, material, [stem[0], stem[2], stem[1]])
            face(model, name, material, [stem[0], stem[3], stem[2]])
    shaft(model, "JointA", "Brass", [[0.772, 0.011], [0.766, 0.011]])
    shaft(model, "JointB", "Jade", [[0.766, 0.011], [0.746, 0.0108]])
    shaft(model, "JointC", "Pearl", [[0.746, 0.0108], [0.742, 0.0108]])
    shaft(model, "JointD", "Brass", [[0.742, 0.0108], [0.735, 0.0107]])
    shaft(model, "MapleShaft", "Maple", [
        [0.735, 0.0107], [0.47, 0.00895], [0.22, 0.00688], [0.026, 0.00634]])
    shaft(model, "Ferrule", "Pearl", [[0.026, 0.00634], [0.005, 0.00634]])
    shaft(model, "Tip", "Chalk", [
        [0.005, 0.00634], [0.003, 0.00634], [0.0015, 0.0057], [0, 0.0032]])
    return model


if __name__ == "__main__":
    export_model("stik_cue", build(), [LENGTH, 0.032, 0.032])
