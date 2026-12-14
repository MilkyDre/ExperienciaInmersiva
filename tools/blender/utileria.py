# Genera la utilería low-poly del tour en Blender, a la medida exacta de Assets/_Project/Data/props.json.
#
#   blender -b --factory-startup --python tools/blender/utileria.py -- <carpeta del proyecto>
#
# Salida (Assets/_Project/Art/Models/Utileria/):
#   <tipo>_<ancho>x<fondo>x<alto>.fbx   un modelo por cada tipo y medida distinta (metros, origen al centro del piso)
#   utileria.json                        para cada objeto de props.json: qué modelo usa y hacia dónde mira
#
# Convención de cada modelo en Blender: ancho en X, fondo en Y, alto en Z, el frente (lo que ve el visitante) hacia -Y.
# Unity (PropsBuilder) gira el modelo para que el frente quede de espaldas al muro más cercano.

import bpy, bmesh, json, math, os, random, sys

ROOT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()
DATA = os.path.join(ROOT, "Assets", "_Project", "Data")
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Utileria")

# ---------- materiales (Unity los reemplaza por URP Lit con el mismo nombre y color) ----------
PALETA = {
    "Madera_clara": (0.73, 0.56, 0.37), "Madera_oscura": (0.42, 0.27, 0.15), "Madera_barril": (0.45, 0.28, 0.14),
    "Blanco": (0.93, 0.93, 0.91), "Gris": (0.55, 0.59, 0.62), "Grafito": (0.20, 0.22, 0.26),
    "Metal": (0.62, 0.64, 0.66), "Metal_oscuro": (0.22, 0.22, 0.24), "Laton": (0.78, 0.60, 0.25),
    "Pantalla": (0.05, 0.07, 0.10), "Cian": (0.35, 0.80, 0.90), "Naranja": (0.88, 0.48, 0.18),
    "Azul": (0.27, 0.42, 0.55), "Tela_naranja": (0.94, 0.60, 0.31), "Tela_azul": (0.30, 0.45, 0.60),
    "Arena": (0.85, 0.76, 0.54), "Tierra": (0.30, 0.22, 0.15), "Hoja": (0.33, 0.55, 0.32), "Hoja_clara": (0.50, 0.68, 0.36),
    "Coral_rojo": (0.91, 0.42, 0.42), "Coral_rosa": (0.95, 0.62, 0.66), "Coral_amarillo": (0.96, 0.78, 0.38),
    "Libro_rojo": (0.70, 0.25, 0.22), "Libro_azul": (0.22, 0.38, 0.62), "Libro_verde": (0.30, 0.52, 0.36),
}
_mats = {}


def mat(name):
    if name not in _mats:
        m = bpy.data.materials.new(name)
        c = PALETA[name]
        m.diffuse_color = (c[0], c[1], c[2], 1.0)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (c[0], c[1], c[2], 1.0)
        bsdf.inputs["Roughness"].default_value = 0.35 if name.startswith(("Metal", "Laton", "Pantalla")) else 0.75
        bsdf.inputs["Metallic"].default_value = 0.7 if name.startswith(("Metal", "Laton")) else 0.0
        _mats[name] = m
    return _mats[name]


# ---------- primitivas (todas devuelven un objeto ya con su material) ----------
_parts = []


def _obj(name, bm, material, smooth=False):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for poly in me.polygons:
        poly.use_smooth = smooth
    me.materials.append(mat(material))
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    _parts.append(ob)
    return ob


def box(x0, x1, y0, y1, z0, z1, material):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x = x0 if v.co.x < 0 else x1
        v.co.y = y0 if v.co.y < 0 else y1
        v.co.z = z0 if v.co.z < 0 else z1
    return _obj("caja", bm, material)


def cyl(cx, cy, r, z0, z1, material, seg=16, r2=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=z1 - z0)
    for v in bm.verts:
        v.co.x += cx; v.co.y += cy; v.co.z += (z0 + z1) / 2
    return _obj("cilindro", bm, material, smooth=True)


def lathe(cx, cy, perfil, material, seg=20):
    """Sólido de revolución: perfil = [(radio, z), ...] de abajo hacia arriba, con tapas."""
    bm = bmesh.new()
    rings = []
    for r, z in perfil:
        rings.append([bm.verts.new((cx + r * math.cos(2 * math.pi * i / seg), cy + r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)])
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj("torno", bm, material, smooth=True)


def blob(cx, cy, cz, rx, ry, rz, material, sub=2, seed=0, jitter=0.12):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    rnd = random.Random(seed)
    for v in bm.verts:
        k = 1.0 + rnd.uniform(-jitter, jitter)
        v.co.x = cx + v.co.x * rx * k
        v.co.y = cy + v.co.y * ry * k
        v.co.z = cz + v.co.z * rz * k
    return _obj("bulto", bm, material, smooth=True)


def half_cyl_x(x0, x1, cy, r, z0, zr, material, seg=10):
    """Medio cilindro acostado a lo largo de X (tapa de cofre): base en z0, semieje vertical zr."""
    bm = bmesh.new()
    sides = []
    for x in (x0, x1):
        sides.append([bm.verts.new((x, cy - r * math.cos(math.pi * i / seg), z0 + zr * math.sin(math.pi * i / seg))) for i in range(seg + 1)])
    a, b = sides
    for i in range(seg):
        bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bm.faces.new((a[0], b[0], b[seg], a[seg]))      # base
    bm.faces.new(list(reversed(a)))
    bm.faces.new(b)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj("tapa", bm, material, smooth=True)


# ---------- un constructor por tipo; w = ancho (X), d = fondo (Y), h = alto (Z), frente en -Y ----------
def mostrador(w, d, h):
    t = 0.04
    box(-w / 2, w / 2, -d / 2, d / 2, h - t, h, "Blanco")                                   # cubierta
    box(-w / 2 + 0.02, w / 2 - 0.02, -d / 2 + 0.06, d / 2 - 0.02, 0.10, h - t, "Madera_clara")
    box(-w / 2 + 0.04, w / 2 - 0.04, -d / 2 + 0.10, d / 2 - 0.06, 0.0, 0.10, "Grafito")      # zócalo retranqueado
    box(-w / 2 + 0.02, w / 2 - 0.02, -d / 2 + 0.05, -d / 2 + 0.06, 0.55, 0.65, "Naranja")     # franja frontal
    box(0.5, 0.9, d / 2 - 0.30, d / 2 - 0.10, h, h + 0.02, "Grafito")                        # libro de registro


def banco(w, d, h):
    t = 0.05
    box(-w / 2, w / 2, -d / 2, d / 2, h - t, h, "Madera_clara")
    n = 2 if w < 1.8 else 3
    for i in range(n):
        x = -w / 2 + 0.12 + i * (w - 0.24) / (n - 1)
        box(x - 0.03, x + 0.03, -d / 2 + 0.05, d / 2 - 0.05, 0.0, h - t, "Metal_oscuro")


def pedestal_holo(w, d, h):
    r = min(w, d) / 2
    cyl(0, 0, r, 0.0, 0.08, "Grafito", seg=24)
    cyl(0, 0, r * 0.62, 0.08, h - 0.10, "Blanco", seg=24, r2=r * 0.52)
    cyl(0, 0, r * 0.85, h - 0.10, h - 0.03, "Blanco", seg=24)
    cyl(0, 0, r * 0.70, h - 0.03, h, "Pantalla", seg=24)
    cyl(0, 0, r * 0.88, h - 0.07, h - 0.05, "Cian", seg=24)


def arenero(w, d, h):
    e = 0.10
    box(-w / 2, w / 2, -d / 2, -d / 2 + e, 0, h, "Madera_clara")
    box(-w / 2, w / 2, d / 2 - e, d / 2, 0, h, "Madera_clara")
    box(-w / 2, -w / 2 + e, -d / 2 + e, d / 2 - e, 0, h, "Madera_clara")
    box(w / 2 - e, w / 2, -d / 2 + e, d / 2 - e, 0, h, "Madera_clara")
    box(-w / 2 + e, w / 2 - e, -d / 2 + e, d / 2 - e, 0, h - 0.07, "Arena")


def gradas(w, d, h):
    n = 3
    for i in range(n):
        y0 = -d / 2 + i * d / n
        z1 = h * (i + 1) / n
        box(-w / 2, w / 2, y0, d / 2, z1 - 0.05, z1, "Madera_clara")
        box(-w / 2, w / 2, y0 + 0.02, d / 2, 0, z1 - 0.05, "Gris")


def jardinera(w, d, h):
    e = 0.06
    box(-w / 2, w / 2, -d / 2, d / 2, 0, h - 0.12, "Grafito")
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.12, h - 0.10, "Madera_clara")
    box(-w / 2 + e, w / 2 - e, -d / 2 + e, d / 2 - e, h - 0.10, h - 0.06, "Tierra")
    rnd = random.Random(int(w * 100 + d * 10))
    n = max(2, int(w * d / 0.25))
    for i in range(n):
        x = rnd.uniform(-w / 2 + 0.15, w / 2 - 0.15)
        y = rnd.uniform(-d / 2 + 0.15, d / 2 - 0.15)
        r = rnd.uniform(0.12, 0.18)
        blob(x, y, h - 0.06 + r * 0.6, r, r, r * 0.8, "Hoja" if i % 2 else "Hoja_clara", sub=1, seed=i)


def mesa(w, d, h):
    t = 0.04
    box(-w / 2, w / 2, -d / 2, d / 2, h - t, h, "Madera_clara")
    box(-w / 2 + 0.06, w / 2 - 0.06, -d / 2 + 0.06, d / 2 - 0.06, h - t - 0.06, h - t, "Blanco")
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (w / 2 - 0.07), sy * (d / 2 - 0.07)
            box(x - 0.025, x + 0.025, y - 0.025, y + 0.025, 0, h - t, "Metal_oscuro")


def estante(w, d, h):
    e = 0.025
    box(-w / 2, -w / 2 + e, -d / 2, d / 2, 0, h, "Madera_clara")
    box(w / 2 - e, w / 2, -d / 2, d / 2, 0, h, "Madera_clara")
    box(-w / 2 + e, w / 2 - e, d / 2 - 0.015, d / 2, 0, h, "Blanco")
    rnd = random.Random(7)
    niveles = 4
    for i in range(niveles + 1):
        z = 0.06 + i * (h - 0.06 - e) / niveles
        box(-w / 2 + e, w / 2 - e, -d / 2, d / 2 - 0.015, z, z + e, "Madera_clara")
        if i < niveles:
            x = -w / 2 + e + 0.03
            while x < w / 2 - e - 0.08:
                bw = rnd.uniform(0.03, 0.06)
                bh = rnd.uniform(0.18, 0.27) * min(1.0, (h - 0.1) / niveles / 0.3)
                if rnd.random() < 0.8:
                    box(x, x + bw, -d / 2 + 0.06, d / 2 - 0.05, z + e, z + e + bh, rnd.choice(["Libro_rojo", "Libro_azul", "Libro_verde", "Blanco"]))
                x += bw + rnd.uniform(0.0, 0.03)


def barril(w, d, h):
    r = min(w, d) / 2
    perfil = [(r * 0.86, 0.0), (r * 0.94, h * 0.15), (r, h * 0.5), (r * 0.94, h * 0.85), (r * 0.86, h)]
    lathe(0, 0, perfil, "Madera_barril", seg=20)
    for z in (0.12, 0.88):
        zz = h * z
        rr = r * (0.94 + 0.06 * (1 - abs(z - 0.5) * 2)) + 0.008
        cyl(0, 0, rr, zz - 0.025, zz + 0.025, "Metal_oscuro", seg=20)
    cyl(0, 0, r * 0.84, h - 0.005, h + 0.002, "Madera_oscura", seg=20)


def cofre(w, d, h):
    hb = h * 0.6
    box(-w / 2, w / 2, -d / 2, d / 2, 0, hb, "Madera_oscura")
    half_cyl_x(-w / 2, w / 2, 0, d / 2, hb, h - hb, "Madera_oscura")
    for x in (-w / 2 + 0.08, w / 2 - 0.08):                                                # flejes
        box(x - 0.025, x + 0.025, -d / 2 - 0.006, d / 2 + 0.006, 0, hb + 0.005, "Laton")
    box(-0.06, 0.06, -d / 2 - 0.02, -d / 2, hb - 0.12, hb + 0.02, "Laton")                # cerradura


def maqueta(w, d, h):
    # La cubierta termina justo a la altura h: ImmersiveBuilder pone ahí el relieve de la bahía.
    t = 0.06
    box(-w / 2, w / 2, -d / 2, d / 2, h - t, h, "Blanco")
    box(-w / 2 + 0.05, w / 2 - 0.05, -d / 2 + 0.05, d / 2 - 0.05, h - t - 0.12, h - t, "Gris")
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (w / 2 - 0.12), sy * (d / 2 - 0.12)
            box(x - 0.04, x + 0.04, y - 0.04, y + 0.04, 0, h - t - 0.12, "Grafito")


def coral(w, d, h, seed):
    rnd = random.Random(seed)
    colores = ["Coral_rojo", "Coral_rosa", "Coral_amarillo"]
    blob(0, 0, 0.08, w * 0.40, d * 0.40, 0.10, "Gris", sub=2, seed=seed, jitter=0.2)       # roca base
    for i in range(7):
        a = rnd.uniform(0, 2 * math.pi)
        rr = rnd.uniform(0.0, 0.25) * min(w, d)
        x, y = rr * math.cos(a), rr * math.sin(a)
        top = rnd.uniform(0.55, 1.0) * h
        cyl(x, y, rnd.uniform(0.035, 0.06), 0.08, top, colores[i % 3], seg=8, r2=0.015)
        if rnd.random() < 0.6:
            blob(x, y, top, 0.07, 0.07, 0.06, colores[(i + 1) % 3], sub=1, seed=seed + i)


def puesto_juego(w, d, h):
    m = 0.55
    box(-w / 2, w / 2, -d / 2, d / 2, m - 0.04, m, "Grafito")                               # mesa baja
    for x in (-w / 2 + 0.05, w / 2 - 0.08):
        box(x, x + 0.03, -d / 2 + 0.05, d / 2 - 0.05, 0, m - 0.04, "Metal_oscuro")
    box(-w * 0.35, w * 0.35, d / 2 - 0.12, d / 2 - 0.06, m + 0.02, h, "Pantalla")           # pantalla
    box(-w * 0.36, w * 0.36, d / 2 - 0.06, d / 2 - 0.03, m + 0.01, h, "Azul")
    box(-0.05, 0.05, d / 2 - 0.10, d / 2 - 0.04, m, m + 0.02, "Metal_oscuro")
    for x in (-w * 0.2, w * 0.2):                                                            # mandos
        blob(x, -d / 2 + 0.2, m + 0.015, 0.07, 0.04, 0.015, "Blanco", sub=1, seed=3, jitter=0.0)
    box(-w / 2, w / 2, -d / 2, -d / 2 + 0.015, m - 0.08, m - 0.04, "Cian")                  # luz frontal


def sofa(w, d, h):
    base = 0.34
    box(-w / 2, w / 2, -d / 2, d / 2, 0.04, base, "Tela_azul")
    box(-w / 2 + 0.03, w / 2 - 0.03, -d / 2 + 0.03, d / 2 - 0.03, 0, 0.04, "Metal_oscuro")
    blob(0, -0.05, base + 0.04, w / 2 - 0.12, d / 2 - 0.15, 0.06, "Tela_azul", sub=2, jitter=0.0)
    box(-w / 2, w / 2, d / 2 - 0.16, d / 2, base, h, "Tela_azul")                           # respaldo
    for s in (-1, 1):
        box(s * w / 2 - (0.12 if s > 0 else 0), s * w / 2 + (0.12 if s < 0 else 0), -d / 2, d / 2 - 0.16, base, h - 0.12, "Tela_azul")


def soporte_rv(w, d, h):
    cyl(0, 0, min(w, d) / 2 - 0.02, 0.0, 0.03, "Grafito", seg=28)                          # tapete circular
    cyl(0, 0, min(w, d) / 2 - 0.05, 0.03, 0.035, "Cian", seg=28)
    box(-0.05, 0.05, d / 2 - 0.12, d / 2 - 0.02, 0, h, "Metal_oscuro")                      # poste
    box(-0.25, 0.25, d / 2 - 0.10, d / 2 - 0.04, h - 0.32, h - 0.02, "Pantalla")             # pantalla del poste
    blob(0, d / 2 - 0.20, h - 0.40, 0.10, 0.06, 0.05, "Blanco", sub=1, jitter=0.0)           # visor colgado
    box(-0.02, 0.02, d / 2 - 0.20, d / 2 - 0.10, h - 0.36, h - 0.33, "Metal_oscuro")


def banco_taller(w, d, h):
    t = 0.05
    box(-w / 2, w / 2, -d / 2, d / 2, h - t, h, "Madera_clara")
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (w / 2 - 0.06), sy * (d / 2 - 0.06)
            box(x - 0.03, x + 0.03, y - 0.03, y + 0.03, 0, h - t, "Metal")
    box(-w / 2 + 0.06, w / 2 - 0.06, -d / 2 + 0.06, d / 2 - 0.06, 0.15, 0.18, "Madera_clara")  # repisa baja
    box(-w / 2 + 0.2, -w / 2 + 0.6, -0.15, 0.15, 0.18, 0.36, "Naranja")                          # cajas de herramientas
    box(-w / 2 + 0.7, -w / 2 + 1.0, -0.12, 0.12, 0.18, 0.30, "Azul")
    box(w / 2 - 0.55, w / 2 - 0.15, -0.10, 0.20, h, h + 0.004, "Grafito")                       # tapete de corte
    box(w / 2 - 0.50, w / 2 - 0.25, 0.0, 0.15, h, h + 0.05, "Grafito")                          # cautín/soporte


def impresora_3d(w, d, h):
    box(-w / 2, w / 2, -d / 2, d / 2, 0, 0.10, "Grafito")
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (w / 2 - 0.04), sy * (d / 2 - 0.04)
            box(x - 0.02, x + 0.02, y - 0.02, y + 0.02, 0.10, h - 0.04, "Metal_oscuro")
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.04, h, "Naranja")
    box(-w / 2 + 0.06, w / 2 - 0.06, -d / 2 + 0.06, d / 2 - 0.06, h - 0.04, h, "Grafito")   # hueco del marco (tapa)
    box(-w * 0.35, w * 0.35, -d * 0.35, d * 0.35, 0.18, 0.20, "Metal")                     # cama
    box(-w / 2 + 0.04, w / 2 - 0.04, -0.02, 0.02, 0.42, 0.45, "Metal")                     # eje X
    box(-0.05, 0.05, -0.05, 0.05, 0.36, 0.48, "Naranja")                                   # cabezal
    cyl(0.05, 0.0, 0.06, 0.20, 0.30, "Cian", seg=6)                                         # pieza impresa
    box(-w / 2, -w / 2 + 0.02, -d / 2, d / 2, 0.10, h - 0.04, "Pantalla")                  # panel lateral (ahumado)


def plinto(w, d, h):
    box(-w / 2 + 0.03, w / 2 - 0.03, -d / 2 + 0.03, d / 2 - 0.03, 0.0, 0.06, "Grafito")
    box(-w / 2 + 0.02, w / 2 - 0.02, -d / 2 + 0.02, d / 2 - 0.02, 0.06, h - 0.03, "Blanco")
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.03, h, "Blanco")


def cojin(w, d, h):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=10, radius=1.0)
    for v in bm.verts:
        z = (v.co.z + 1) / 2                            # 0..1
        squash = 1.0 - 0.25 * z * z
        v.co.x = v.co.x * w / 2 * squash
        v.co.y = v.co.y * d / 2 * squash
        v.co.z = max(0.0, z * h)
    _obj("cojin", bm, "Tela_naranja", smooth=True)


DIRECCIONALES = {"mostrador", "banco", "gradas", "estante", "cofre", "puesto_juego", "sofa", "soporte_rv", "banco_taller"}
CONSTRUCTORES = {k: v for k, v in globals().items() if callable(v) and k in {
    "mostrador", "banco", "pedestal_holo", "arenero", "gradas", "jardinera", "mesa", "estante", "barril", "cofre",
    "maqueta", "coral", "puesto_juego", "sofa", "soporte_rv", "banco_taller", "impresora_3d", "plinto", "cojin"}}


def frente(p, rooms):
    """Hacia dónde mira el objeto: de espaldas al muro más cercano de su sala. Devuelve (giro en Unity, ancho, fondo)."""
    if p["kind"] not in DIRECCIONALES:
        return 0, p["w"], p["d"]
    rects = rooms[p["room"]]["rects"]
    r = next((r for r in rects if r["x0"] <= p["x"] <= r["x1"] and r["z0"] <= p["z"] <= r["z1"]), rects[0])
    dist = {"oeste": p["x"] - r["x0"], "este": r["x1"] - p["x"], "norte": p["z"] - r["z0"], "sur": r["z1"] - p["z"]}
    muro = min(dist, key=dist.get)
    # En Unity el modelo mira a +Z del mundo (= norte del plano). Giro positivo = hacia +X (oriente).
    return {"sur": (0, p["w"], p["d"]), "norte": (180, p["w"], p["d"]),
            "oeste": (90, p["d"], p["w"]), "este": (-90, p["d"], p["w"])}[muro]


def nombre(kind, w, d, h, extra=""):
    return "%s_%sx%sx%s%s" % (kind, ("%g" % w), ("%g" % d), ("%g" % h), extra)


def limpiar():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    for me in list(bpy.data.meshes):
        bpy.data.meshes.remove(me)
    _parts.clear()


def exportar(nom):
    objs = list(_parts)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = nom
    ob.data.name = nom
    # Une materiales repetidos (cada pieza trajo su propia ranura).
    unicos = []
    for poly in ob.data.polygons:
        m = ob.data.materials[poly.material_index]
        if m not in unicos:
            unicos.append(m)
    nuevos = [unicos.index(ob.data.materials[poly.material_index]) for poly in ob.data.polygons]
    ob.data.materials.clear()
    for m in unicos:
        ob.data.materials.append(m)
    for poly, k in zip(ob.data.polygons, nuevos):        # clear() deja todos los índices en 0: se reponen después
        poly.material_index = k
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bm.to_mesh(ob.data)
    bm.free()
    path = os.path.join(OUT, nom + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=True)
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    limpiar()
    return tris


def main():
    os.makedirs(OUT, exist_ok=True)
    props = json.load(open(os.path.join(DATA, "props.json"), encoding="utf-8"))["props"]
    rooms = {r["id"]: r for r in json.load(open(os.path.join(DATA, "layout.json"), encoding="utf-8"))["rooms"]}
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0
    limpiar()

    hechos, salida, total = {}, [], 0
    coral_n = 0
    for i, p in enumerate(props):
        kind = p["kind"]
        if kind not in CONSTRUCTORES:
            print("[Utilería] sin modelo para", kind, "(queda la caja)")
            continue
        yaw, w, d = frente(p, rooms)
        h = p["h"]
        extra = ""
        if kind == "coral":
            coral_n += 1
            extra = "_" + str(coral_n)                 # cada coral es distinto
        nom = nombre(kind, w, d, h, extra)
        if nom not in hechos:
            if kind == "coral":
                coral(w, d, h, seed=coral_n * 31)
            else:
                CONSTRUCTORES[kind](w, d, h)
            hechos[nom] = exportar(nom)
            total += hechos[nom]
        salida.append({"index": i, "kind": kind, "x": p["x"], "z": p["z"], "model": nom, "yaw": yaw})

    with open(os.path.join(OUT, "utileria.json"), "w", encoding="utf-8") as f:
        paleta = [{"name": k, "r": v[0], "g": v[1], "b": v[2]} for k, v in PALETA.items()]   # colores sRGB para Unity
        json.dump({"generator": "tools/blender/utileria.py", "props": salida, "palette": paleta}, f, ensure_ascii=False, indent=1)
    for nom, t in sorted(hechos.items()):
        print("[Utilería] %-34s %5d triángulos" % (nom, t))
    print("[Utilería] LISTO: %d modelos, %d objetos, %d triángulos en total" % (len(hechos), len(salida), total))


main()
