"""Tes geometri, tanpa Godot atau Blender. Jalankan python assets_py/cek_aset.py."""
from math import hypot, isclose
import meja_biliar as table
import stik_cue as cue
import lampu_gantung as lamp
import dispenser_skill as dispenser
import piala_juara as trophy
import karakter_rival as rival
from geometri import validate


def jarak_ke_segitiga(x, y, tri):
    """Jarak proyeksi titik ke segitiga pada bidang XY, termasuk kasus sisi tegak."""
    best = float("inf")
    arah = []
    for a, b in zip(tri, tri[1:] + tri[:1]):
        u, v = b[0] - a[0], b[1] - a[1]
        dx, dy = x - a[0], y - a[1]
        t = min(1.0, max(0.0, (dx*u + dy*v) / (u*u + v*v or 1.0)))
        best = min(best, hypot(dx - t*u, dy - t*v))
        arah.append(u * dy - v * dx)
    return 0.0 if min(arah) > 0 or max(arah) < 0 else best


def main():
    meja = table.build()
    stik = cue.build()
    lampu = lamp.build()
    disp = dispenser.build()
    piala = trophy.build()
    karakter = rival.build()
    validate(meja, [2.50, 1.40, 0.85])
    validate(stik, [1.47, 0.032, 0.032])
    validate(lampu, [lamp.WIDTH, lamp.DEPTH, lamp.HEIGHT])
    validate(disp, [dispenser.WIDTH, dispenser.DEPTH, dispenser.HEIGHT])
    validate(piala, [trophy.WIDTH, trophy.DEPTH, trophy.HEIGHT])
    validate(karakter, [rival.WIDTH, 0.274, rival.HEIGHT])
    assert len(meja["Bantalan"][1]) == 6 * 28
    assert len(meja["Penanda"][1]) == 18 * 12
    assert len(meja["Kaki"][1]) == 4 * (2 * 14 + 11 * 32)
    assert len(meja["Kantong"][1]) == 6 * (2 * 46 + 7 * 96)
    assert max(p[0] for _, group in stik.values() for tri in group for p in tri) == 0
    assert isclose(max(p[2] for t in meja["Kain"][1] for p in t), table.BED)
    # Cek garis jatuh bola lurus sampai Z=0.60 m. Tidak menilai pantulan.
    radius = 0.028575
    for sy in (-1, 1):
        for sx in (-1, 0, 1):
            x, y = sx * table.X, sy * table.Y
            clear = min(jarak_ke_segitiga(x, y, tri)
                        for _, group in meja.values() for tri in group
                        if max(v[2] for v in tri) >= 0.60)
            assert clear > radius, (x, y, clear)
            print(f"Pocket {x:+.3f}, {y:+.3f} m | radius kosong {clear:.4f} m")
    print("Geometri A-01 sampai A-06 lulus pemeriksaan.")


if __name__ == "__main__":
    main()
