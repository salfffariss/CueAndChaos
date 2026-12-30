"""Mesh procedural dalam meter. X panjang, Y lebar, Z ke atas di Blender."""
from math import cos, sin, pi, sqrt

# Material memakai warna sRGB, kekasaran dan metalik.
PALETTE = {
    "Walnut": ["633420", 0.37, 0.0],
    "Rosewood": ["391F1B", 0.32, 0.0],
    "Honey": ["9F5E32", 0.31, 0.0],
    "Maple": ["E7BC80", 0.38, 0.0],
    "Brass": ["DAA44B", 0.29, 0.62],
    "OldGold": ["A27035", 0.37, 0.48],
    "Felt": ["087C62", 0.95, 0.0],
    "Cushion": ["096C56", 0.86, 0.0],
    "Leather": ["292327", 0.65, 0.0],
    "Pocket": ["0C1218", 0.97, 0.0],
    "Pearl": ["FFF0C8", 0.23, 0.08],
    "Jade": ["154844", 0.36, 0.0],
    "Grip": ["282A30", 0.76, 0.0],
    "Chalk": ["418BBC", 0.91, 0.0],
    "ShadeGreen": ["105E47", 0.28, 0.05],
    "BulbGlow": ["FFF0BF", 0.18, 0.0, 2.2],
    "OrbGlow": ["4AF0D8", 0.14, 0.05, 2.4],
    "GoldBright": ["F2C14E", 0.22, 0.86],
    "Obsidian": ["181D24", 0.35, 0.18],
    "Skin": ["E0B190", 0.56, 0.0],
    "Hair": ["2A1E1B", 0.62, 0.0],
    "Trouser": ["1F252C", 0.72, 0.0],
    "Shirt": ["F6EFE0", 0.64, 0.0],
    "BowTie": ["A8222B", 0.52, 0.0],
}


# Tiap bagian menyimpan satu material serta faces dengan urutan vertex ke luar.
# Segitiga dikumpulkan menurut fungsi supaya mudah diperiksa saat impor.
def face(model, part, mat, points):
    if part not in model:
        model[part] = [mat, []]
    assert model[part][0] == mat
    for i in range(1, len(points) - 1):
        model[part][1].append([points[0], points[i], points[i + 1]])


def strip(model, part, mat, a, b, loop):
    steps = len(a) if loop else len(a) - 1
    for j in range(steps):
        k = (j + 1) % len(a)
        face(model, part, mat, [a[j], a[k], b[k], b[j]])


def solid(model, part, mat, rings):
    # Penampang cembung, berurutan dari bawah ke atas.
    face(model, part, mat, list(reversed(rings[0])))
    for j in range(1, len(rings)):
        strip(model, part, mat, rings[j - 1], rings[j], True)
    face(model, part, mat, rings[-1])


def disk(x, y, z, radius, count):
    pts = []
    for j in range(count):
        a = 2 * pi * j / count
        pts.append([x + radius * cos(a), y + radius * sin(a), z])
    return pts


def turn(model, name, mat, x, y, profile, count):
    rings = []
    for p in profile:
        rings.append(disk(x, y, p[0], p[1], count))
    solid(model, name, mat, rings)


def rect(x, y, z, width, depth, radius):
    pts = []
    for c in range(4):
        mid = (0.5 + c) * pi / 2
        cx = x + (width / 2 - radius) * sqrt(2) * cos(mid)
        cy = y + (depth / 2 - radius) * sqrt(2) * sin(mid)
        for i in range(5):
            theta = (c + i / 4) * pi / 2
            pts.append([cx + radius * cos(theta), cy + radius * sin(theta), z])
    return pts


def block(model, name, mat, x, y, z, width, depth, height, bevel):
    # Profil tepi membentuk sorotan kecil tanpa bergantung pada modifier Blender.
    r = min(width / 4, depth / 4, max(0.0035, bevel * 2))
    lo = z - height / 2
    hi = z + height / 2
    halves = [[lo, bevel], [lo + bevel, 0], [hi - bevel, 0], [hi, bevel]]
    rings = []
    for t in halves:
        inset = t[1]
        rings.append(rect(x, y, t[0], width - inset * 2, depth - inset * 2, r - inset * 0.65))
    solid(model, name, mat, rings)


def validate(model, expected):
    # Hanya pustaka standar Python yang dibutuhkan untuk memeriksa geometri.
    from math import dist, isfinite
    lo = [float("inf")] * 3
    hi = [-float("inf")] * 3
    total = 0
    for name, (material, triangles) in model.items():
        assert triangles and material in PALETTE, name
        for tri in triangles:
            total += 1
            for point in tri:
                for axis, value in enumerate(point):
                    assert isfinite(value), name
                    lo[axis] = min(lo[axis], value)
                    hi[axis] = max(hi[axis], value)
            a, b, c = tri
            u = [b[i] - a[i] for i in range(3)]
            v = [c[i] - a[i] for i in range(3)]
            normal = [u[i-2] * v[i-1] - u[i-1] * v[i-2] for i in range(3)]
            assert dist(normal, [0, 0, 0]) > 1e-12, (name, "segitiga kosong")
    size = [hi[i] - lo[i] for i in range(3)]
    assert dist(size, expected) < 1e-6, size
    print("Dimensi", [round(v, 5) for v in size], "meter,", total, "segitiga")


def export_model(name, model, expected):
    """Buat satu scene Blender baru dari geometri dan ekspor sebagai GLB."""
    import sys
    from pathlib import Path
    validate(model, expected)
    if "--check" in sys.argv:
        return
    import bpy

    if not bpy.app.background:
        raise RuntimeError("Gunakan Blender --background agar pekerjaan terbuka tetap aman.")
    # File produksi tidak disentuh di luar dua keluaran yang bernama sesuai aset.
    root = Path(__file__).resolve().parents[1]
    out = root / "assets" / "models" / (name + ".glb")
    out.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    mats = {}
    for group, (key, tris) in model.items():
        if key not in mats:
            spec = PALETTE[key]
            color, rough, metal = spec[0], spec[1], spec[2]
            emit = spec[3] if len(spec) > 3 else 0.0
            srgb = [v / 255 for v in bytes.fromhex(color)]
            rgba = [v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in srgb] + [1.0]
            mat = bpy.data.materials.new(name + "_" + key)
            mat.diffuse_color = rgba
            mat.roughness = rough
            mat.metallic = metal
            if not getattr(mat, "use_nodes", True):
                mat.use_nodes = True
            shader = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            shader.inputs["Base Color"].default_value = rgba
            shader.inputs["Roughness"].default_value = rough
            shader.inputs["Metallic"].default_value = metal
            if emit > 0.0:
                if "Emission Color" in shader.inputs:
                    shader.inputs["Emission Color"].default_value = rgba
                if "Emission Strength" in shader.inputs:
                    shader.inputs["Emission Strength"].default_value = emit
            mats[key] = mat
        vertices = {}
        faces = []
        for tri in tris:
            indices = []
            for point in tri:
                pt = tuple(round(v, 9) for v in point)
                indices.append(vertices.setdefault(pt, len(vertices)))
            faces.append(indices)
        mesh = bpy.data.meshes.new(group)
        mesh.from_pydata(list(vertices), [], faces)
        if mesh.validate():
            raise RuntimeError(f"Periksa mesh {group} yang tidak valid")
        mesh.update()
        mesh.materials.append(mats[key])
        obj = bpy.data.objects.new(group, mesh)
        scene.collection.objects.link(obj)
    if "--blend" in sys.argv:
        bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name(name + ".blend")))
    result = bpy.ops.export_scene.gltf(filepath=str(out), export_format="GLB",
                                       export_yup=True, export_animations=False,
                                       export_cameras=False, export_lights=False)
    if "FINISHED" not in result or not out.exists():
        raise RuntimeError("GLB gagal diekspor")
    print("Ekspor GLB", out)
