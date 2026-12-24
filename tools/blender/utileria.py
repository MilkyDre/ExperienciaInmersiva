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
    "Pantalla_azul": (0.16, 0.42, 0.72), "Pantalla_verde": (0.20, 0.62, 0.48), "Acrilico": (0.55, 0.35, 0.20),
    "Amarillo": (0.95, 0.78, 0.25), "Vidrio": (0.80, 0.90, 0.94),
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


def seg(p0, p1, r0, material, r1=None, n=10):
    """Cilindro (o cono) entre dos puntos: brazos, piernas, espada."""
    import mathutils
    a, b = mathutils.Vector(p0), mathutils.Vector(p1)
    d = b - a
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r0, radius2=r0 if r1 is None else r1, depth=d.length)
    rot = d.normalized().to_track_quat("Z", "Y").to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=mathutils.Matrix.Translation((a + b) / 2) @ rot, verts=bm.verts)
    return _obj("segmento", bm, material, smooth=True)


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


def visor(cx, cy, cz, s=1.0, color="Blanco", mira=-1):
    """Visor de RV/RA: frente redondeado, lentes oscuras al frente (mira = -1 frente hacia -Y) y correa."""
    blob(cx, cy, cz, 0.095 * s, 0.055 * s, 0.055 * s, color, sub=2, jitter=0.0)
    box(cx - 0.085 * s, cx + 0.085 * s, cy + mira * 0.05 * s - 0.004, cy + mira * 0.05 * s + 0.004, cz - 0.03 * s, cz + 0.03 * s, "Pantalla")
    y0, y1 = sorted((cy - mira * 0.02 * s, cy - mira * 0.13 * s))                           # correa, hacia atrás
    box(cx - 0.10 * s, cx + 0.10 * s, y0, y1, cz - 0.012 * s, cz + 0.012 * s, "Grafito")


def soporte_rv(w, d, h):
    r = min(w, d) / 2 - 0.02
    cyl(0, 0, r, 0.0, 0.03, "Grafito", seg=28)                                              # zona de juego marcada
    cyl(0, 0, r - 0.03, 0.03, 0.035, "Cian", seg=28)
    cyl(0, 0, r - 0.08, 0.035, 0.036, "Grafito", seg=28)
    box(-0.04, 0.04, d / 2 - 0.10, d / 2 - 0.02, 0, h, "Metal_oscuro")                      # poste con monitor
    box(-0.26, 0.26, d / 2 - 0.09, d / 2 - 0.05, h - 0.34, h - 0.02, "Pantalla_azul")
    box(-0.28, 0.28, d / 2 - 0.05, d / 2 - 0.03, h - 0.36, h, "Grafito")
    cyl(0.32, d / 2 - 0.15, 0.06, 0.0, 0.62, "Metal_oscuro", seg=10)                       # busto con el visor puesto
    blob(0.32, d / 2 - 0.15, 0.74, 0.09, 0.10, 0.12, "Gris", sub=2, jitter=0.0)
    visor(0.32, d / 2 - 0.25, 0.76, s=1.15)
    for x in (-0.22, 0.22):                                                                 # mandos en su base
        box(x - 0.06, x + 0.06, d / 2 - 0.30, d / 2 - 0.18, 0.0, 0.05, "Grafito")
        cyl(x, d / 2 - 0.24, 0.035, 0.05, 0.17, "Blanco", seg=10)


def monitor(cx, cy, z, ancho, alto, color="Pantalla_azul"):
    box(cx - 0.12, cx + 0.12, cy - 0.06, cy + 0.06, z, z + 0.015, "Grafito")                # pie
    box(cx - 0.02, cx + 0.02, cy, cy + 0.03, z, z + 0.12, "Grafito")
    box(cx - ancho / 2, cx + ancho / 2, cy - 0.025, cy + 0.01, z + 0.10, z + 0.10 + alto, "Grafito")   # marco
    box(cx - ancho / 2 + 0.015, cx + ancho / 2 - 0.015, cy - 0.03, cy - 0.025, z + 0.115, z + 0.085 + alto, color)


def puesto_pc(w, d, h):
    """Escritorio de 0,7 m de fondo contra el muro y, delante, el espacio de las sillas (todo dentro de w x d)."""
    m, fd = 0.74, 0.7
    y0 = d / 2 - fd                                                                          # borde frontal del escritorio
    box(-w / 2, w / 2, y0, d / 2, m - 0.03, m, "Blanco")
    for sx in (-1, 1):
        box(sx * (w / 2 - 0.04) - 0.02, sx * (w / 2 - 0.04) + 0.02, y0 + 0.04, d / 2 - 0.04, 0, m - 0.03, "Metal_oscuro")
    box(-w / 2 + 0.04, w / 2 - 0.04, d / 2 - 0.04, d / 2 - 0.02, 0.35, m - 0.03, "Grafito")   # faldón
    n = 2 if w >= 1.3 else 1
    colores = ["Pantalla_azul", "Pantalla_verde"]
    for i in range(n):
        x = 0 if n == 1 else (-w / 4 if i == 0 else w / 4)
        monitor(x, d / 2 - 0.16, m, 0.52, min(0.32, h - m - 0.12), colores[i % 2])
        box(x - 0.21, x + 0.21, y0 + 0.10, y0 + 0.25, m, m + 0.02, "Grafito")                  # teclado
        box(x + 0.25, x + 0.31, y0 + 0.14, y0 + 0.23, m, m + 0.025, "Grafito")                 # mouse
        tx = (0.18, 0.36) if (i == 0 or n == 1) else (-0.36, -0.18)
        box(x + tx[0], x + tx[1], d / 2 - 0.45, d / 2 - 0.08, 0.02, 0.45, "Grafito")           # torre
        cy = max(-d / 2 + 0.23, y0 - 0.22)
        cyl(x, cy, 0.22, 0.0, 0.05, "Metal_oscuro", seg=10)                                     # silla
        cyl(x, cy, 0.03, 0.05, 0.42, "Metal_oscuro", seg=8)
        box(x - 0.21, x + 0.21, cy - 0.21, cy + 0.21, 0.42, 0.48, "Tela_azul")
        box(x - 0.21, x + 0.21, cy - 0.24, cy - 0.19, 0.48, 0.85, "Tela_azul")                 # respaldo


def pantalla_clase(w, d, h):
    box(-w / 2, w / 2, -0.05, 0.05, 0.85, h - 0.05, "Grafito")                              # marco
    box(-w / 2 + 0.04, w / 2 - 0.04, -0.055, -0.05, 0.89, h - 0.09, "Pantalla_azul")
    box(-w * 0.3, w * 0.1, -0.06, -0.055, 1.30, 1.55, "Blanco")                              # algo proyectado
    box(-w * 0.3, w * 0.25, -0.06, -0.055, 1.15, 1.20, "Cian")
    for sx in (-1, 1):
        box(sx * w * 0.3 - 0.04, sx * w * 0.3 + 0.04, -0.03, 0.03, 0.0, 0.85, "Metal_oscuro")   # patas con ruedas
        box(sx * w * 0.3 - 0.05, sx * w * 0.3 + 0.05, -d / 2 + 0.02, d / 2 - 0.02, 0.0, 0.05, "Metal_oscuro")


def mesa_robots(w, d, h):
    mesa(w, d, h)
    rnd = random.Random(5)
    for i, x in enumerate((-w * 0.28, 0.0, w * 0.28)):
        y = rnd.uniform(-0.08, 0.08)
        box(x - 0.08, x + 0.08, y - 0.07, y + 0.07, h, h + 0.06, ["Naranja", "Azul", "Amarillo"][i])   # robot móvil
        for sx in (-1, 1):
            cyl(x + sx * 0.085, y, 0.035, h, h + 0.05, "Grafito", seg=10)
        cyl(x, y + 0.03, 0.012, h + 0.06, h + 0.10, "Cian", seg=6)                            # sensor


def cortadora_laser(w, d, h):
    box(-w / 2, w / 2, -d / 2, d / 2, 0.0, 0.70, "Grafito")                                  # gabinete
    box(-w / 2, w / 2, -d / 2, d / 2, 0.70, 0.82, "Blanco")
    box(-w / 2 + 0.05, w / 2 - 0.05, -d / 2 + 0.05, d / 2 - 0.05, 0.82, h - 0.02, "Acrilico")  # tapa de acrílico ahumado
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.02, h, "Blanco")
    box(w / 2 - 0.25, w / 2 - 0.06, -d / 2 - 0.005, -d / 2, 0.45, 0.62, "Pantalla_azul")      # panel de control
    cyl(w / 2 - 0.12, -d / 2 - 0.02, 0.03, 0.30, 0.34, "Naranja", seg=12)                     # parada de emergencia
    box(-w / 2 + 0.08, w / 2 - 0.35, -d / 2 - 0.005, -d / 2, 0.10, 0.60, "Metal_oscuro")       # puerta


def fresadora_cnc(w, d, h):
    box(-w / 2, w / 2, -d / 2, d / 2, 0.0, 0.70, "Blanco")                                   # mesa base
    box(-w / 2 + 0.05, w / 2 - 0.05, -d / 2 + 0.05, d / 2 - 0.05, 0.70, 0.76, "Metal")      # cama
    for sx in (-1, 1):                                                                       # pórtico
        box(sx * (w / 2 - 0.08) - 0.04, sx * (w / 2 - 0.08) + 0.04, -0.06, 0.06, 0.76, h - 0.08, "Naranja")
    box(-w / 2 + 0.04, w / 2 - 0.04, -0.07, 0.07, h - 0.14, h - 0.04, "Naranja")
    box(-0.07, 0.07, -0.13, 0.0, h - 0.30, h, "Metal_oscuro")                                 # cabezal
    cyl(0, -0.07, 0.015, h - 0.38, h - 0.30, "Metal", seg=8)
    box(-0.20, 0.15, -0.20, 0.10, 0.76, 0.80, "Madera_clara")                                 # pieza en trabajo
    box(-w / 2 - 0.0, -w / 2 + 0.02, -d / 2, d / 2, 0.76, h - 0.2, "Acrilico")               # protección lateral
    box(w / 2 - 0.02, w / 2, -d / 2, d / 2, 0.76, h - 0.2, "Acrilico")


def estacion_visores(w, d, h):
    box(-w / 2, w / 2, -d / 2, d / 2, 0.0, 0.08, "Grafito")
    box(-w / 2, -w / 2 + 0.03, -d / 2, d / 2, 0.0, h, "Blanco")
    box(w / 2 - 0.03, w / 2, -d / 2, d / 2, 0.0, h, "Blanco")
    box(-w / 2 + 0.03, w / 2 - 0.03, d / 2 - 0.02, d / 2, 0.0, h, "Blanco")
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.03, h, "Blanco")
    niveles = 3
    for k in range(niveles):
        z = 0.08 + k * (h - 0.11) / niveles
        box(-w / 2 + 0.03, w / 2 - 0.03, -d / 2, d / 2 - 0.02, z, z + 0.02, "Blanco")
        box(-w / 2 + 0.03, w / 2 - 0.03, -d / 2 - 0.002, -d / 2 + 0.01, z + 0.02, z + 0.03, "Cian")   # luz de carga
        n = 4
        for i in range(n):
            x = -w / 2 + 0.03 + (i + 0.5) * (w - 0.06) / n
            visor(x, -0.02, z + 0.02 + 0.06, s=1.0, color="Blanco" if (i + k) % 3 else "Grafito")
    box(-0.3, 0.3, -d / 2 - 0.005, -d / 2, h - 0.18, h - 0.06, "Pantalla_azul")            # cartel "RA · RV"


def mesa_tablets(w, d, h):
    t = 0.04
    box(-w / 2, w / 2, -d / 2, d / 2, h - t, h, "Blanco")
    box(-w / 2 + 0.05, w / 2 - 0.05, -d / 2 + 0.05, d / 2 - 0.05, 0.0, h - t, "Madera_clara")
    n = 3
    for i in range(n):
        x = -w / 2 + (i + 0.5) * w / n
        box(x - 0.04, x + 0.04, -0.03, 0.05, h, h + 0.04, "Grafito")                           # soporte inclinado
        box(x - 0.13, x + 0.13, -0.06, 0.0, h + 0.02, h + 0.22, "Grafito")                     # tablet
        box(x - 0.12, x + 0.12, -0.065, -0.06, h + 0.03, h + 0.21, "Pantalla_verde" if i % 2 else "Pantalla_azul")
        cyl(x, 0.12, 0.05, h, h + 0.06, "Naranja", seg=8)                                      # marcador RA (objeto a escanear)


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


def vitrina(w, d, h):
    """Vitrina de proyectos (adelanto del muelle en el hall): mueble bajo, caja de vidrio con repisa y piezas hechas en el taller."""
    base = 0.85
    box(-w / 2 + 0.04, w / 2 - 0.04, -d / 2 + 0.04, d / 2 - 0.04, 0.0, 0.08, "Grafito")              # zócalo retranqueado
    box(-w / 2, w / 2, -d / 2, d / 2, 0.08, base, "Blanco")                                         # mueble
    box(-w / 2 + 0.05, w / 2 - 0.05, -d / 2 - 0.005, -d / 2, 0.58, 0.62, "Naranja")                 # franja frontal
    box(-w / 2, w / 2, -d / 2, d / 2, base, base + 0.03, "Madera_clara")                            # cubierta
    box(-w / 2 + 0.01, w / 2 - 0.01, d / 2 - 0.02, d / 2, base + 0.03, h - 0.08, "Blanco")          # fondo
    for sx in (-1, 1):                                                                               # parantes delanteros
        box(sx * (w / 2 - 0.0125) - 0.0125, sx * (w / 2 - 0.0125) + 0.0125, -d / 2, -d / 2 + 0.025, base + 0.03, h - 0.08, "Metal")
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.08, h, "Blanco")                                         # coronación
    box(-w / 2 + 0.03, w / 2 - 0.03, -d / 2 + 0.03, -d / 2 + 0.05, h - 0.085, h - 0.08, "Cian")      # luz bajo la coronación
    repisa = base + 0.03 + (h - 0.08 - base - 0.03) * 0.5
    box(-w / 2 + 0.02, w / 2 - 0.02, -d / 2 + 0.03, d / 2 - 0.02, repisa, repisa + 0.012, "Vidrio")
    # Piezas: abajo un jarrón impreso, un robot y un engranaje; arriba un barco y dos piezas cortadas con láser.
    z0 = base + 0.03
    lathe(-w * 0.30, 0.0, [(0.05, z0), (0.07, z0 + 0.06), (0.045, z0 + 0.16), (0.055, z0 + 0.22)], "Naranja", seg=16)
    box(-0.08, 0.06, -0.06, 0.06, z0, z0 + 0.09, "Azul")
    for sx in (-1, 1):
        cyl(-0.01 + sx * 0.075, 0.0, 0.035, z0, z0 + 0.045, "Grafito", seg=10)
    cyl(-0.01, 0.0, 0.012, z0 + 0.09, z0 + 0.13, "Cian", seg=6)
    cyl(w * 0.28, 0.02, 0.08, z0, z0 + 0.025, "Cian", seg=12)
    for k in range(8):
        a = k * math.pi / 4
        box(w * 0.28 + 0.085 * math.cos(a) - 0.015, w * 0.28 + 0.085 * math.cos(a) + 0.015,
            0.02 + 0.085 * math.sin(a) - 0.015, 0.02 + 0.085 * math.sin(a) + 0.015, z0, z0 + 0.025, "Cian")
    z1 = repisa + 0.012
    half_cyl_x(-0.18, 0.12, 0.0, 0.05, z1, 0.05, "Madera_oscura")                                   # casco del barquito
    box(-0.04, -0.03, -0.005, 0.005, z1 + 0.04, z1 + 0.22, "Madera_oscura")                         # mástil
    box(-0.035, 0.08, -0.003, 0.003, z1 + 0.08, z1 + 0.20, "Blanco")                                # vela
    box(w * 0.22, w * 0.22 + 0.16, -0.02, 0.0, z1, z1 + 0.12, "Acrilico")                           # piezas de láser
    box(w * 0.22 + 0.04, w * 0.22 + 0.2, 0.03, 0.05, z1, z1 + 0.09, "Madera_clara")
    # Vidrio al final (frente y costados), para que no tape la vista de las piezas en el modelo.
    box(-w / 2 + 0.025, w / 2 - 0.025, -d / 2 + 0.006, -d / 2 + 0.014, base + 0.03, h - 0.08, "Vidrio")
    for sx in (-1, 1):
        box(sx * (w / 2 - 0.004) - 0.004, sx * (w / 2 - 0.004) + 0.004, -d / 2 + 0.02, d / 2 - 0.02, base + 0.03, h - 0.08, "Vidrio")


def franja_curva(pts, t, z0, z1, material):
    """Muro grueso que sigue una línea curva en planta (pts = [(x, y), ...]) entre las alturas z0 y z1."""
    bm = bmesh.new()
    n = len(pts)
    rails = {"Lb": [], "Lt": [], "Rb": [], "Rt": []}
    for i, (x, y) in enumerate(pts):
        ax, ay = pts[max(i - 1, 0)]
        bx, by = pts[min(i + 1, n - 1)]
        tx, ty = bx - ax, by - ay
        k = math.hypot(tx, ty) or 1.0
        nx, ny = -ty / k * t / 2, tx / k * t / 2
        rails["Lb"].append(bm.verts.new((x + nx, y + ny, z0)))
        rails["Lt"].append(bm.verts.new((x + nx, y + ny, z1)))
        rails["Rb"].append(bm.verts.new((x - nx, y - ny, z0)))
        rails["Rt"].append(bm.verts.new((x - nx, y - ny, z1)))
    Lb, Lt, Rb, Rt = rails["Lb"], rails["Lt"], rails["Rb"], rails["Rt"]
    for i in range(n - 1):
        bm.faces.new((Lb[i], Lb[i + 1], Lt[i + 1], Lt[i]))
        bm.faces.new((Rb[i], Rt[i], Rt[i + 1], Rb[i + 1]))
        bm.faces.new((Lt[i], Lt[i + 1], Rt[i + 1], Rt[i]))
        bm.faces.new((Lb[i], Rb[i], Rb[i + 1], Lb[i + 1]))
    bm.faces.new((Lb[0], Lt[0], Rt[0], Rb[0]))
    bm.faces.new((Lb[-1], Rb[-1], Rt[-1], Lt[-1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj("muro_curvo", bm, material)


def muro_curvo(w, d, h):
    """Mampara curva (estudio de casos, INES): separa zonas sin cerrarlas. Recorre el lado largo y se curva dentro de la caja."""
    largo_y = d >= w
    largo, ancho = (d, w) if largo_y else (w, d)
    t = 0.09
    flecha = ancho - t
    pts = []
    n = 18
    for i in range(n + 1):
        u = -1.0 + 2.0 * i / n
        a = u * (largo / 2 - t / 2)
        b = -ancho / 2 + t / 2 + flecha * (1.0 - u * u)
        pts.append((b, a) if largo_y else (a, b))
    franja_curva(pts, t * 0.8, 0.0, 0.08, "Grafito")              # zócalo
    franja_curva(pts, t, 0.08, h - 0.04, "Tela_azul")             # panel acústico de fieltro
    franja_curva(pts, t + 0.012, h - 0.04, h, "Madera_clara")     # coronación de madera
    for k in (0.33, 0.66):                                         # dos líneas de madera a media altura
        z = 0.08 + (h - 0.12) * k
        franja_curva(pts, t + 0.006, z, z + 0.03, "Madera_clara")


def muro_ideas(w, d, h):
    """Pizarra de pie del rincón de mentoría: las notas adhesivas las pega Unity al tocarla (MuroDeIdeas)."""
    for sx in (-1, 1):                                                                       # parantes y patas
        x = sx * (w / 2 - 0.04)
        box(x - 0.03, x + 0.03, -0.03, 0.03, 0.0, h, "Metal_oscuro")
        box(x - 0.04, x + 0.04, -d / 2, d / 2, 0.0, 0.03, "Metal_oscuro")
    box(-w / 2 + 0.07, w / 2 - 0.07, -0.02, 0.02, 0.45, h - 0.22, "Madera_clara")            # marco
    box(-w / 2 + 0.10, w / 2 - 0.10, -0.025, 0.025, 0.48, h - 0.25, "Blanco")                # superficie escribible (blanca por ambos lados)
    box(-w / 2 + 0.07, w / 2 - 0.07, -0.03, 0.02, h - 0.20, h - 0.05, "Naranja")             # franja "Muro de ideas"
    box(-w / 2 + 0.10, w / 2 - 0.10, -0.09, -0.02, 0.44, 0.47, "Grafito")                   # bandeja de plumones
    for i, c in enumerate(("Azul", "Naranja", "Hoja")):
        x = -0.3 + i * 0.12
        box(x, x + 0.09, -0.07, -0.05, 0.47, 0.49, c)


def mesa_mentoria(w, d, h):
    """Mesa redonda para cuatro, del rincón de mentoría (estudio de casos IzQ: sala de mentoría)."""
    tabla = 0.74
    cyl(0, 0, 0.45, tabla - 0.035, tabla, "Madera_clara", seg=28)
    cyl(0, 0, 0.05, 0.03, tabla - 0.035, "Metal_oscuro", seg=12)
    cyl(0, 0, 0.26, 0.0, 0.03, "Metal_oscuro", seg=20)
    radio = min(w, d) / 2 - 0.23
    for k, color in enumerate(("Tela_naranja", "Azul", "Tela_naranja", "Azul")):
        a = math.pi / 4 + k * math.pi / 2
        cx, cy = radio * math.cos(a), radio * math.sin(a)
        ox, oy = math.cos(a), math.sin(a)
        for lx, ly in ((-0.16, -0.16), (-0.16, 0.16), (0.16, -0.16), (0.16, 0.16)):
            box(cx + lx - 0.015, cx + lx + 0.015, cy + ly - 0.015, cy + ly + 0.015, 0.0, 0.44, "Metal")
        box(cx - 0.2, cx + 0.2, cy - 0.2, cy + 0.2, 0.44, 0.48, color)                       # asiento
        bx, by = cx + ox * 0.18, cy + oy * 0.18                                               # respaldo hacia afuera
        px, py = -oy, ox
        seg((bx - px * 0.17, by - py * 0.17, 0.66), (bx + px * 0.17, by + py * 0.17, 0.66), 0.09, color, n=4)
        for sgn in (-1, 1):
            seg((bx + sgn * px * 0.17, by + sgn * py * 0.17, 0.46), (bx + sgn * px * 0.17, by + sgn * py * 0.17, h - 0.08), 0.012, "Metal", n=6)


def atril(w, d, h):
    """Atril del expositor del conversatorio: pie de metal, columna de madera y cubierta inclinada hacia el orador."""
    cyl(0, 0, min(w, d) * 0.42, 0.0, 0.03, "Metal_oscuro", seg=24)                                 # base
    box(-w * 0.28, w * 0.28, -d * 0.18, d * 0.18, 0.03, h - 0.14, "Madera_clara")                 # columna
    box(-w * 0.3, w * 0.3, -d * 0.2, d * 0.2, h - 0.5, h - 0.48, "Metal_oscuro")                  # repisa interior
    # Cubierta inclinada: más alta al frente (hacia el público, -y en Blender = frente del modelo) que atrás.
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.14, h - 0.11, "Madera_oscura")
    t = _parts[-1]
    for v in t.data.vertices:
        v.co.z += (-v.co.y / d) * 0.10                                                              # frente +5 cm, atrás -5 cm
    box(-w * 0.32, w * 0.32, -d / 2 - 0.004, -d / 2, h - 0.62, h - 0.2, "Naranja")              # franja con el logo al público
    cyl(0.12, d * 0.25, 0.008, h - 0.08, h + 0.12, "Metal_oscuro", seg=8)                        # micrófono de cuello
    cyl(0.12, d * 0.25 - 0.002, 0.018, h + 0.12, h + 0.16, "Grafito", seg=10)


def muestrario(w, d, h):
    """Biblioteca de materiales del taller (estudio de casos, Cashmere): muestras de maderas, acrílicos, metales y filamentos."""
    t = 0.025
    for sx in (-1, 1):
        box(sx * (w / 2) - (t if sx > 0 else 0), sx * (w / 2) + (0 if sx > 0 else t), -d / 2, d / 2, 0.0, h, "Madera_clara")
    box(-w / 2, w / 2, d / 2 - 0.012, d / 2, 0.0, h, "Blanco")                                  # fondo
    box(-w / 2, w / 2, -d / 2, d / 2, h - t, h, "Madera_clara")
    box(-w / 2 + 0.06, w / 2 - 0.06, -d / 2 - 0.005, -d / 2, h - 0.17, h - 0.06, "Pantalla_azul")  # cartel
    niveles = 5
    colores = [("Madera_clara", "Madera_oscura", "Acrilico", "Cian"), ("Naranja", "Azul", "Amarillo", "Hoja"),
               ("Metal", "Laton", "Grafito", "Blanco"), ("Vidrio", "Acrilico", "Coral_rosa", "Madera_barril")]
    for k in range(niveles):
        z = 0.06 + k * (h - 0.32) / (niveles - 1)
        box(-w / 2 + t, w / 2 - t, -d / 2, d / 2 - 0.012, z - 0.02, z, "Madera_clara")
        if k == niveles - 1:
            for i in range(4):                                                                     # carretes de filamento
                x = -w / 2 + 0.12 + i * (w - 0.24) / 3
                lathe(x, 0.0, [(0.02, z), (0.075, z), (0.075, z + 0.012), (0.06, z + 0.012), (0.06, z + 0.06), (0.075, z + 0.06), (0.075, z + 0.072), (0.02, z + 0.072)],
                      ("Naranja", "Cian", "Blanco", "Grafito")[i], seg=16)
            continue
        if k == 0:
            box(-w / 2 + 0.06, w / 2 - 0.06, -d / 2 + 0.04, d / 2 - 0.05, z, z + 0.18, "Grafito")  # cajones de muestras
            continue
        fila = colores[(k - 1) % len(colores)]
        for i, c in enumerate(fila):                                                               # placas de muestra apoyadas
            x = -w / 2 + 0.1 + i * (w - 0.2) / 3
            box(x - 0.07, x + 0.07, 0.0, 0.015, z, z + 0.2, c)
            box(x - 0.05, x + 0.05, -0.08, -0.06, z, z + 0.05, c)


def escritorio_cowork(w, d, h):
    """Mesa compartida del coworking del 3er nivel: cubierta larga, notebooks, lámparas y pisos a ambos lados."""
    tabla = 0.74
    prof = min(0.8, d - 0.7)
    box(-w / 2, w / 2, -prof / 2, prof / 2, tabla - 0.03, tabla, "Madera_clara")
    for sx in (-1, 1):
        x = sx * (w / 2 - 0.1)
        box(x - 0.03, x + 0.03, -prof / 2 + 0.05, prof / 2 - 0.05, 0.0, tabla - 0.03, "Metal_oscuro")
        box(x - 0.03, x + 0.03, -prof / 2 + 0.05, prof / 2 - 0.05, 0.0, 0.04, "Metal_oscuro")
    box(-w / 2 + 0.2, w / 2 - 0.2, -0.015, 0.015, tabla, tabla + 0.3, "Tela_azul")              # separador central de fieltro
    puestos = max(2, int(w / 0.8))
    for side in (-1, 1):
        for i in range(puestos):
            x = -w / 2 + (i + 0.5) * w / puestos
            y = side * prof * 0.28
            box(x - 0.16, x + 0.16, y - 0.11, y + 0.11, tabla, tabla + 0.015, "Grafito")            # notebook: base
            yb = y + side * 0.11
            seg((x - 0.16, yb, tabla + 0.015), (x + 0.16, yb, tabla + 0.015), 0.006, "Grafito", n=4)
            box(x - 0.16, x + 0.16, yb - 0.008 + side * 0.03, yb + 0.008 + side * 0.03, tabla + 0.02, tabla + 0.23, "Pantalla_azul")
            ys = side * (prof / 2 + 0.25)                                                           # piso alto
            cyl(x, ys, 0.17, 0.62, 0.66, ("Naranja", "Azul", "Hoja")[i % 3], seg=14)
            cyl(x, ys, 0.02, 0.0, 0.62, "Metal", seg=8)
            cyl(x, ys, 0.16, 0.0, 0.02, "Metal", seg=12)
    for x in (-w / 4, w / 4):                                                                       # lámparas
        cyl(x, 0, 0.05, tabla, tabla + 0.02, "Metal_oscuro", seg=10)
        seg((x, 0, tabla + 0.02), (x, 0, h - 0.05), 0.008, "Metal_oscuro", n=6)
        cyl(x, 0, 0.09, h - 0.08, h, "Amarillo", seg=14)


def cabina_telefonica(w, d, h):
    """Cabina acústica para llamadas (coworking): paneles de fieltro, techo con luz y frente de vidrio (hacia -Y)."""
    t = 0.05
    box(-w / 2, w / 2, d / 2 - t, d / 2, 0.0, h, "Tela_azul")                                     # fondo
    for sx in (-1, 1):
        box(sx * w / 2 - (t if sx > 0 else 0), sx * w / 2 + (0 if sx > 0 else t), -d / 2, d / 2, 0.0, h, "Tela_azul")
    box(-w / 2, w / 2, -d / 2, d / 2, h - 0.08, h, "Madera_clara")                                 # techo
    box(-w / 2 + t, w / 2 - t, -d / 2 + 0.06, d / 2 - t, h - 0.1, h - 0.08, "Amarillo")            # luz interior
    box(-w / 2, w / 2, -d / 2, d / 2, 0.0, 0.05, "Madera_clara")                                   # zócalo
    box(-w / 2 + t, w / 2 - t, -d / 2, -d / 2 + 0.012, 0.05, h - 0.08, "Vidrio")                  # puerta de vidrio
    seg((w / 2 - 0.16, -d / 2 - 0.03, 0.9), (w / 2 - 0.16, -d / 2 - 0.03, 1.3), 0.012, "Metal", n=6)
    box(-w / 2 + t, w / 2 - t, d / 2 - 0.45, d / 2 - t, 0.7, 0.74, "Madera_clara")                 # repisa
    cyl(0.12, d / 2 - 0.3, 0.2, 0.0, 0.45, "Naranja", seg=16)                                     # piso
    box(-0.15, 0.15, d / 2 - 0.35, d / 2 - 0.15, 0.74, 0.755, "Grafito")                           # notebook


DIRECCIONALES = {"mostrador", "banco", "gradas", "estante", "cofre", "puesto_juego", "sofa", "soporte_rv", "banco_taller",
                 "puesto_pc", "pantalla_clase", "mesa_robots", "cortadora_laser", "fresadora_cnc", "estacion_visores", "mesa_tablets", "vitrina", "muro_ideas", "muestrario", "atril"}
CONSTRUCTORES = {k: v for k, v in globals().items() if callable(v) and k in {
    "mostrador", "banco", "pedestal_holo", "arenero", "gradas", "jardinera", "mesa", "estante", "barril", "cofre",
    "maqueta", "coral", "puesto_juego", "sofa", "soporte_rv", "banco_taller", "impresora_3d", "plinto", "cojin",
    "puesto_pc", "pantalla_clase", "mesa_robots", "cortadora_laser", "fresadora_cnc", "estacion_visores", "mesa_tablets",
    "vitrina", "muro_curvo", "muro_ideas", "mesa_mentoria", "muestrario", "atril",
    "escritorio_cowork", "cabina_telefonica"}}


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


def exportar(nom, carpeta=None):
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
    # UV en metros por proyección de caja (1 unidad UV = 1 m): así las texturas PBR de Poly Haven quedan a escala real.
    uv = bm.loops.layers.uv.verify()
    for face in bm.faces:
        n = face.normal
        eje = max(range(3), key=lambda k: abs(n[k]))
        for loop in face.loops:
            co = loop.vert.co
            loop[uv].uv = (co.y, co.z) if eje == 0 else ((co.x, co.z) if eje == 1 else (co.x, co.y))
    bm.to_mesh(ob.data)
    bm.free()
    path = os.path.join(carpeta or OUT, nom + ".fbx")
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
        if p.get("prefab"):                         # modelo realista de Poly Haven: lo pone Unity (PropsBuilder.MakePrefab)
            continue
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

    cowork = []                                     # muebles del coworking del 3er nivel (coworking.json), vistos desde el ágora
    cpath = os.path.join(DATA, "coworking.json")
    if os.path.exists(cpath):
        for i, it in enumerate(json.load(open(cpath, encoding="utf-8"))["items"]):
            nom = nombre(it["kind"], it["w"], it["d"], it["h"])
            if nom not in hechos:
                CONSTRUCTORES[it["kind"]](it["w"], it["d"], it["h"])
                hechos[nom] = exportar(nom)
                total += hechos[nom]
            cowork.append({"index": i, "kind": it["kind"], "model": nom})

    for f in os.listdir(OUT):                       # modelos que ya no usa ningún objeto (p. ej. al quitar el estante)
        base, ext = os.path.splitext(f)
        if ext.lower() == ".fbx" and base not in hechos:
            os.remove(os.path.join(OUT, f))
            if os.path.exists(os.path.join(OUT, f + ".meta")):
                os.remove(os.path.join(OUT, f + ".meta"))
            print("[Utilería] borrado (ya no se usa):", f)
    with open(os.path.join(OUT, "utileria.json"), "w", encoding="utf-8") as f:
        paleta = [{"name": k, "r": v[0], "g": v[1], "b": v[2]} for k, v in PALETA.items()]   # colores sRGB para Unity
        json.dump({"generator": "tools/blender/utileria.py", "props": salida, "coworking": cowork, "palette": paleta}, f, ensure_ascii=False, indent=1)
    for nom, t in sorted(hechos.items()):
        print("[Utilería] %-34s %5d triángulos" % (nom, t))
    print("[Utilería] LISTO: %d modelos, %d objetos, %d triángulos en total" % (len(hechos), len(salida), total))


if __name__ == "__main__" and not os.environ.get("UTILERIA_COMO_MODULO"):
    main()
