"""Mobiliario moderno del Piso 2 (Centro_Tour). Uso: blender -b --python tools/blender/mobiliario_moderno.py -- <salida> [modelo ...]
Un FBX por mueble, en metros, pivote al centro en el piso, frente hacia -Y. UV en metros (las pantallas, de 0 a 1).
Los nombres de material los resuelve MobiliarioModernoBuilder.cs."""
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index('--') + 1:]; OUT = A[0]; ONLY = A[1:]
parts = []

def mat(n):
    return bpy.data.materials.get(n) or bpy.data.materials.new(n)

def add(bm, m, M=None, smooth=True, uv=True):
    if M is not None: bm.transform(M)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if uv:
        l = bm.loops.layers.uv.verify()
        for f in bm.faces:
            n = f.normal; k = max(range(3), key=lambda i: abs(n[i]))
            for lo in f.loops:
                c = lo.vert.co; lo[l].uv = (c.y, c.z) if k == 0 else (c.x, c.z) if k == 1 else (c.x, c.y)
    for f in bm.faces: f.smooth = smooth
    me = bpy.data.meshes.new('p'); bm.to_mesh(me); bm.free(); me.materials.append(mat(m))
    o = bpy.data.objects.new('p', me); bpy.context.collection.objects.link(o); parts.append(o); return o

def T(loc=(0, 0, 0), rx=0, ry=0, rz=0):
    r = math.radians
    return Matrix.Translation(loc) @ Matrix.Rotation(r(rz), 4, 'Z') @ Matrix.Rotation(r(ry), 4, 'Y') @ Matrix.Rotation(r(rx), 4, 'X')

def box(m, s, loc, bev=.003, seg=1, rx=0, ry=0, rz=0, M=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    if bev: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bev, min(s) * .45), segments=seg, profile=.5, affect='EDGES')
    X = T(loc, rx, ry, rz); return add(bm, m, M @ X if M else X)

def cyl(m, r, h, loc, r2=None, v=24, rx=0, ry=0, rz=0, bev=0, M=None):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=v, radius1=r, radius2=r if r2 is None else r2, depth=h)
    if bev: bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and any(len(f.verts) > 4 for f in e.link_faces)], offset=bev, segments=2, profile=.5, affect='EDGES')
    X = T(loc, rx, ry, rz); return add(bm, m, M @ X if M else X)

def soft(m, s, loc, r=.04, puff=.0, cuts=7, rx=0, ry=0, rz=0, M=None):
    """Cojin: caja redondeada y levemente inflada."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    h = Vector(s) / 2; r = min(r, min(h) * .98)
    for v in bm.verts:
        p = Vector([math.copysign(abs(c) ** .75, c) for c in v.co]); w = Vector((p.x * h.x, p.y * h.y, p.z * h.z))
        q = Vector([max(-(h[i] - r), min(h[i] - r, w[i])) for i in range(3)]); d = w - q
        o = q + (d.normalized() * r if d.length > 1e-6 else d)
        k = min(range(3), key=lambda i: h[i]); a, b = [i for i in range(3) if i != k]
        o[k] += math.copysign(puff, p[k]) * (1 - p[a] ** 2) * (1 - p[b] ** 2) if abs(p[k]) > .5 else 0
        v.co = o
    X = T(loc, rx, ry, rz); return add(bm, m, M @ X if M else X)

def tube(m, pts, r, close=False, smooth=False, res=6, M=None):
    cu = bpy.data.curves.new('c', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = res // 2; cu.use_fill_caps = True; cu.resolution_u = 6
    s = cu.splines.new('NURBS' if smooth else 'POLY'); s.points.add(len(pts) - 1)
    for p, q in zip(s.points, pts): p.co = (*q, 1)
    s.use_cyclic_u = close
    if smooth: s.use_endpoint_u = not close; s.order_u = 3
    o = bpy.data.objects.new('t', cu); bpy.context.collection.objects.link(o)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    bm = bmesh.new(); bm.from_mesh(me); return add(bm, m, M)

def sheet(m, fn, nu, nv, th=.01, M=None):
    bm = bmesh.new(); g = [[bm.verts.new(fn(-1 + 2 * i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]
    fs = [bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i])) for j in range(nv) for i in range(nu)]
    bm.normal_update(); bmesh.ops.solidify(bm, geom=fs, thickness=th); return add(bm, m, M)

def lathe(m, prof, loc=(0, 0, 0), n=28, M=None):
    bm = bmesh.new(); rings = [[bm.verts.new((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z)) for i in range(n)] for r, z in prof]
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    for ring in (rings[0], rings[-1]): bm.faces.new(ring)
    X = T(loc); return add(bm, m, M @ X if M else X)

def screen(m, w, h, loc, rx=0, rz=0, curve=0, M=None):
    """Imagen que mira hacia -Y."""
    n = 12 if curve else 1; bm = bmesh.new(); l = bm.loops.layers.uv.verify(); row = []
    for i in range(n + 1):
        u = i / n; x = (u - .5) * w; y = -curve * (2 * u - 1) ** 2
        row.append((bm.verts.new((x, y, -h / 2)), bm.verts.new((x, y, h / 2)), u))
    for a, b in zip(row, row[1:]):
        f = bm.faces.new((a[0], b[0], b[1], a[1]))
        for lo, uv in zip(f.loops, ((a[2], 0), (b[2], 0), (b[2], 1), (a[2], 1))): lo[l].uv = uv
    X = T(loc, rx, 0, rz); bm.transform(M @ X if M else X)
    me = bpy.data.meshes.new('s'); bm.to_mesh(me); bm.free(); me.materials.append(mat(m))
    o = bpy.data.objects.new('s', me); bpy.context.collection.objects.link(o); parts.append(o)

# ---- Piezas -------------------------------------------------------------------------------------------------
def monitor(img, x, y, z, w=.61, h=.345, rz=0, curve=0, brazo=True):
    M = T((x, y, z), 0, 0, rz); c = z * 0 + .30
    if curve:
        sheet('Grafito', lambda u, v: Vector((u * (w / 2 + .008), .006 - curve * u * u, c - h / 2 - .01 + v * (h + .018))), 12, 1, .022, M)
    else: box('Grafito', (w + .012, .018, h + .016), (0, .012, c), .004, 2, M=M)
    screen(img, w, h, (0, -.0045 if curve else .0015, c), 0, 0, curve, M)
    box('Aluminio', (.045, .03, .20), (0, .05, c - .08), .006, 2, M=M)
    if brazo: cyl('Aluminio', .016, .26, (0, .075, .13), M=M); cyl('Aluminio', .045, .012, (0, .075, .006), v=28, bev=.003, M=M)
    else: box('Aluminio', (.24, .18, .008), (0, .05, .004), .003, 2, M=M); box('Aluminio', (.05, .014, .22), (0, .075, .11), .004, M=M)

def teclado(x, y, z, rz=0, w=.36, m='Aluminio', luz=None):
    M = T((x, y, z), 0, 0, rz); box(m, (w, .125, .009), (0, 0, .006), .004, 2, M=M)
    nx = int(w / .024); step = (w - .02) / nx
    for r in range(4):
        for i in range(nx): box('Negro' if m != 'Blanco' else 'Tecla', (step - .003, .021, .004), (-w / 2 + .01 + step * (i + .5), -.042 + r * .026, .0125), 0, M=M)
    if luz: box(luz, (w - .004, .119, .002), (0, 0, .0112), 0, M=M)

def raton(x, y, z, m='Aluminio'): soft(m, (.058, .105, .034), (x, y, z + .014), .017, .003, 4)

def laptop(img, x, y, z, rz=0, ang=108):
    M = T((x, y, z), 0, 0, rz); box('Aluminio', (.312, .22, .012), (0, 0, .007), .005, 2, M=M)
    box('Negro', (.27, .095, .001), (0, .035, .0134), 0, M=M); box('Grafito', (.115, .072, .0008), (0, -.06, .0133), 0, M=M)
    H = M @ T((0, .108, .013), -(ang - 90)); box('Aluminio', (.312, .006, .208), (0, .003, .104), .0025, 2, M=H)
    screen(img, .30, .188, (0, -.0008, .106), M=H)

def taza(x, y, z, m='Ceramica'): lathe(m, [(.001, .004), (.03, .0), (.037, .02), (.039, .085), (.035, .085), (.033, .02), (.001, .012)], (x, y, z), 20)
def cuaderno(x, y, z, rz, m): box(m, (.148, .21, .014), (x, y, z + .007), .003, rz=rz); box('Papel', (.142, .205, .011), (x + .004, y, z + .007), 0, rz=rz)
def suculenta(x, y, z, s=1):
    lathe('Ceramica', [(.001, 0), (.034 * s, 0), (.045 * s, .07 * s), (.04 * s, .07 * s), (.038 * s, .055 * s), (.001, .055 * s)], (x, y, z), 20); random.seed(int(x * 100))
    for i in range(16):
        a = i * 2.4; t = 20 + 55 * (i / 16)
        soft('Hoja', (.022 * s, .062 * s, .008 * s), (x + .022 * s * math.cos(a), y + .022 * s * math.sin(a), z + (.09 + .012 * (1 - i / 16)) * s), .004, 0, 2, rx=90 - t, rz=math.degrees(a) - 90)
def lampara(x, y, z, rz=0):
    M = T((x, y, z), 0, 0, rz); cyl('Grafito', .07, .012, (0, 0, .006), v=28, bev=.003, M=M); cyl('Grafito', .006, .40, (0, 0, .21), v=12, M=M)
    box('Grafito', (.36, .022, .012), (.14, 0, .41), .004, 2, M=M); box('Led', (.33, .014, .003), (.145, 0, .403), 0, M=M)

def silla(tela, malla, marco='Grafito', cabecero=False, alto=.56):
    for k in range(5):
        a = 72 * k + 18; M = T((0, 0, 0), 0, 0, a)
        box(marco, (.29, .042, .026), (.165, 0, .088), .010, 2, ry=6, M=M); cyl('Negro', .027, .045, (.305, 0, .028), v=16, rx=90, bev=.005, M=M); cyl(marco, .009, .05, (.305, 0, .065), v=10, M=M)
    cyl(marco, .038, .05, (0, 0, .105), v=20, bev=.005); cyl('Aluminio', .020, .22, (0, 0, .24), v=16); cyl(marco, .028, .14, (0, 0, .19), v=16)
    box(marco, (.20, .26, .045), (0, .02, .375), .015, 2); soft(tela, (.50, .49, .085), (0, -.01, .455), .038, .008, 9); box(marco, (.44, .43, .014), (0, .0, .41), .006, 2)
    z0 = .56
    def f(u, v): return Vector((u * (.235 - .035 * v * v + .012 * math.sin(v * 3.1)), .245 + .085 * v * v - .035 * math.sin(v * math.pi) - .055 * u * u, z0 + v * alto))
    sheet(malla, f, 12, 12, .012)
    rim = [f(-1 + 2 * i / 8, 0) for i in range(9)] + [f(1, i / 8) for i in range(1, 9)] + [f(1 - 2 * i / 8, 1) for i in range(1, 9)] + [f(-1, 1 - i / 8) for i in range(1, 8)]
    tube(marco, rim, .0125, True, True)
    tube(marco, [(0, .06, .375), (0, .22, .36), (0, .295, .44), (0, .275, .62), (0, .245, .76)], .018, smooth=True)
    for s in (-1, 1):
        tube(marco, [(s * .12, .02, .375), (s * .27, .03, .38), (s * .285, .03, .46), (s * .285, .03, .655)], .013, smooth=True); soft('Negro', (.085, .25, .03), (s * .285, .0, .67), .013, 0, 5)
    if cabecero: soft(tela, (.27, .06, .15), (0, .30, z0 + alto + .06), .028, .006, 6, rx=-8); box(marco, (.05, .02, .12), (0, .335, z0 + alto - .01), .006)

def patas(xs, d, h, m='Blanco'):
    for x in xs:
        for s in (-1, 1): box(m, (.045, .045, h), (x, s * (d / 2 - .06), h / 2), .006, 2)
        box(m, (.045, d - .10, .04), (x, 0, h - .02), .006, 2)

# ---- Muebles ------------------------------------------------------------------------------------------------
def silla_trabajo(): silla('Tela_salvia', 'Malla_gris', 'Blanco')
def silla_trabajo_b(): silla('Tela_grafito', 'Malla_gris', 'Grafito')
def silla_gamer(): silla('Tela_grafito', 'Tela_grafito', 'Grafito', True, .66)

def mesa_equipo(base=0):
    z = .74; box('Roble', (2.8, 1.44, .028), (0, 0, z - .014), .005, 2); patas((-1.28, 0, 1.28), 1.44, z - .028)
    for s in (-1, 1): box('Blanco', (2.5, .03, .05), (0, s * .5, z - .06), .004)
    box('Blanco', (2.4, .22, .02), (0, 0, z - .16), .004); soft('Fieltro_salvia', (2.62, .032, .40), (0, 0, z + .20), .016, 0, 5)
    im = ['Pantalla_codigo', 'Pantalla_diseno', 'Pantalla_datos', 'Pantalla_cad']
    for i, (x, s) in enumerate(((-.70, -1), (.70, -1), (-.70, 1), (.70, 1))):
        n = len(parts); m = im[(i + base) % 4]
        if (i + base) % 3 == 1: laptop(m, 0, -.40, z); lampara(-.42, -.22, z); taza(.30, -.42, z); suculenta(.45, -.17, z)
        else:
            monitor(m, 0, -.20, z); teclado(0, -.50, z, 0, .36, 'Blanco'); raton(.26, -.50, z, 'Blanco'); cuaderno(-.38, -.48, z, 12, 'Fieltro_terracota' if i % 2 else 'Tela_salvia')
            if i % 2: taza(.40, -.32, z, 'Ceramica_terracota')
        X = T((x, 0, 0), 0, 0, 0 if s < 0 else 180)
        for o in parts[n:]: o.data.transform(X)
def mesa_equipo_b(): mesa_equipo(1)

def puesto_aula():
    z = .74; box('Roble', (1.6, .75, .028), (0, 0, z - .014), .005, 2); patas((-.70, .70), .75, z - .028); box('Blanco', (1.36, .02, .28), (0, .30, z - .19), .003)
    monitor('Pantalla_codigo', -.40, .12, z, .53, .30, 4); monitor('Pantalla_bloques', .40, .12, z, .53, .30, -4)
    for x in (-.4, .4): teclado(x, -.18, z, 0, .34, 'Blanco'); raton(x + .24, -.18, z, 'Blanco')
    suculenta(0, .2, z, 1.1)

def puesto_gamer(img='Pantalla_juego1', luz='Led_violeta'):
    z = .74; box('Negro_mate', (1.6, .78, .03), (0, 0, z - .015), .006, 2); box(luz, (1.56, .006, .008), (0, -.389, z - .022), 0)
    for s in (-1, 1): box('Grafito', (.05, .62, .03), (s * .68, 0, .018), .006, 2); box('Grafito', (.05, .08, z - .05), (s * .68, .06, z / 2), .008, 2); box('Grafito', (.05, .60, .03), (s * .68, 0, z - .045), .006, 2)
    monitor(img, -.08, .16, z, .80, .34, 0, .045); box('Tapete', (.86, .32, .003), (-.02, -.19, z + .0015), .001); teclado(-.12, -.19, z + .003, 0, .36, 'Grafito', luz); raton(.24, -.19, z + .003, 'Negro')
    # Torre con costado de vidrio y ventiladores luminosos
    M = T((.62, .08, z)); box('Negro_mate', (.21, .42, .43), (0, 0, .225), .006, 2, M=M); box('Vidrio_oscuro', (.004, .38, .39), (-.107, 0, .225), 0, M=M)
    for k in range(3):
        c = [(.05 * math.cos(t * math.pi / 10), -.213, .085 + .135 * k + .05 * math.sin(t * math.pi / 10)) for t in range(20)]; tube(luz, c, .0045, True, M=M)
    # Audifonos en soporte
    M = T((-.66, .10, z)); cyl('Grafito', .05, .01, (0, 0, .005), M=M); cyl('Grafito', .007, .25, (0, 0, .13), v=10, M=M)
    tube('Negro', [(.085 * math.cos(t * math.pi / 10), 0, .17 + .095 * math.sin(t * math.pi / 10)) for t in range(11)], .010, M=M)
    for s in (-1, 1): soft('Negro', (.035, .075, .09), (s * .085, 0, .155), .017, 0, 4, M=M)
def puesto_gamer_b(): puesto_gamer('Pantalla_juego2', 'Led_cian')

def sofa_modular():
    for s in (-1, 1):
        x = s * .52; box('Tela_arena', (1.02, .90, .20), (x, 0, .20), .035, 3); soft('Tela_arena', (1.00, .74, .17), (x, -.08, .375), .055, .018, 9)
        soft('Tela_arena', (1.0, .22, .46), (x, .34, .58), .075, .02, 9, rx=-8)
    for s in (-1, 1): soft('Tela_arena', (.17, .92, .50), (s * 1.10, 0, .33), .06, .0, 7)
    soft('Fieltro_terracota', (.46, .15, .44), (-.72, .14, .66), .06, .03, 7, rx=-16, rz=9); soft('Tela_salvia', (.44, .14, .42), (.68, .15, .65), .06, .03, 7, rx=-17, rz=-10)
    for x in (-1.0, 1.0):
        for y in (-.36, .36): cyl('Grafito', .016, .10, (x, y, .05), v=12)

def butaca():
    def f(u, v): a = u * 1.95; r = .40 + .03 * v; return Vector((r * math.sin(a), r * math.cos(a) * .92, .24 + v * (.50 - .20 * abs(u) ** 2.2)))
    sheet('Tela_salvia', f, 26, 8, .075); soft('Tela_salvia', (.66, .66, .17), (0, -.06, .36), .07, .02, 9); cyl('Tela_salvia', .36, .12, (0, 0, .24), v=32, bev=.03)
    for k in range(4): a = math.radians(45 + 90 * k); tube('Roble_oscuro', [(.24 * math.cos(a), .24 * math.sin(a), .20), (.32 * math.cos(a), .32 * math.sin(a), 0)], .015)

def mesa_centro():
    for r, x, y, z in ((.40, -.14, 0, .36), (.27, .36, .16, .47)):
        cyl('Roble', r, .024, (x, y, z - .012), v=48, bev=.005); cyl('Grafito', .018, z - .03, (x, y, z / 2), v=14); cyl('Grafito', r * .62, .010, (x, y, .005), v=36, bev=.003)
    cuaderno(-.22, .03, .36, 20, 'Tela_salvia'); cuaderno(-.215, .035, .374, 32, 'Fieltro_terracota'); suculenta(.02, -.08, .36, 1.3); taza(.38, .12, .47)

def puff(): soft('Fieltro_terracota', (.46, .46, .40), (0, 0, .205), .10, .012, 9)
def puff_b(): soft('Tela_arena', (.46, .46, .40), (0, 0, .205), .10, .012, 9)

def taburete():
    h = .47; soft('Tela_salvia', (.36, .36, .06), (0, 0, h), .028, .006, 7); cyl('Roble', .165, .018, (0, 0, h - .035), v=32, bev=.004)
    for k in range(4): a = math.radians(45 + 90 * k); tube('Roble', [(.11 * math.cos(a), .11 * math.sin(a), h - .04), (.18 * math.cos(a), .18 * math.sin(a), 0)], .013)
def taburete_alto():
    h = .70; cyl('Roble', .175, .035, (0, 0, h), v=36, bev=.010)
    for k in range(4): a = math.radians(45 + 90 * k); tube('Grafito', [(.12 * math.cos(a), .12 * math.sin(a), h - .02), (.20 * math.cos(a), .20 * math.sin(a), 0)], .010)
    tube('Grafito', [(.178 * math.cos(t * math.pi / 12), .178 * math.sin(t * math.pi / 12), .25) for t in range(24)], .007, True)

def robot(x, y, z, m, rz):
    M = T((x, y, z), 0, 0, rz); box('Blanco', (.13, .17, .045), (0, 0, .05), .014, 3, M=M); box(m, (.11, .07, .05), (0, -.03, .097), .014, 3, M=M)
    for s in (-1, 1):
        cyl('Negro', .034, .022, (s * .078, .035, .034), v=24, ry=90, bev=.005, M=M); cyl('Negro', .034, .022, (s * .078, -.045, .034), v=24, ry=90, bev=.005, M=M); cyl('Negro', .011, .006, (s * .025, -.067, .10), v=16, rx=90, M=M); cyl('Led_cian', .006, .007, (s * .025, -.0675, .10), v=12, rx=90, M=M)
def mesa_robotica():
    z = .74; cyl('Blanco_mesa', .62, .026, (0, 0, z - .013), v=56, bev=.006); cyl('Roble', .622, .006, (0, 0, z - .029), v=56)
    cyl('Blanco', .035, z - .04, (0, 0, z / 2), v=20); cyl('Blanco', .30, .014, (0, 0, .007), v=40, bev=.004)
    robot(-.18, -.10, z, 'Naranja', 30); robot(.20, .06, z, 'Cian', -40); laptop('Pantalla_bloques', -.02, .30, z, 180); random.seed(4)
    for i in range(14): box(['Naranja', 'Cian', 'Amarillo', 'Blanco'][i % 4], (.032, .016, .012), (.10 + random.uniform(-.16, .2), -.30 + random.uniform(-.10, .12), z + .006), .002, rz=random.uniform(0, 180))

def pantalla_movil():
    box('Grafito', (1.70, .045, .985), (0, 0, 1.38), .010, 2); screen('Pantalla_clase', 1.655, .935, (0, -.0235, 1.385))
    for s in (-1, 1): box('Blanco', (.05, .035, 1.50), (s * .36, .05, .80), .008, 2); box('Blanco', (.05, .62, .035), (s * .36, .0, .075), .010, 2); [cyl('Negro', .03, .03, (s * .36, y, .03), v=16, ry=90, bev=.005) for y in (-.28, .28)]
    box('Roble', (.80, .26, .022), (0, -.06, .78), .004, 2)

def visor(x, y, z, rz=0, m='Blanco'):
    M = T((x, y, z), 0, 0, rz); soft(m, (.185, .085, .10), (0, -.03, 0), .036, .006, 6, M=M); soft('Negro', (.165, .02, .078), (0, -.069, 0), .009, 0, 5, M=M)
    tube('Tela_grafito', [(.088 * math.cos(t), .0 + .125 * math.sin(t), .006) for t in [i * math.pi / 12 for i in range(13)]], .011, M=M); tube('Tela_grafito', [(0, -.03, .05), (0, .05, .085), (0, .122, .01)], .009, smooth=True, M=M)
def soporte_vr():
    cyl('Blanco', .20, .014, (0, 0, .007), v=40, bev=.004); cyl('Roble', .032, 1.06, (0, 0, .54), v=24); cyl('Blanco', .07, .03, (0, 0, 1.075), v=28, bev=.008); soft('Grafito', (.13, .13, .15), (0, .02, 1.15), .06, 0, 6); visor(0, 0, 1.17)
    for s in (-1, 1): tube('Negro', [(s * .10 + .035 * math.cos(t * math.pi / 8), -.07, .92 + .035 * math.sin(t * math.pi / 8)) for t in range(16)], .006, True); soft('Negro', (.03, .035, .10), (s * .10, -.055, .85), .014, 0, 4); box('Blanco', (.16, .02, .02), (s * .06, -.035, .94), .004)

def estante_visores():
    w, d, h = 1.4, .40, 1.75
    for s in (-1, 1): box('Roble', (.026, d, h), (s * (w / 2 - .013), 0, h / 2), .003)
    box('Roble', (w - .05, .012, h - .1), (0, d / 2 - .008, h / 2), 0)
    for k, z in enumerate((.10, .52, .92, 1.32, h - .013)):
        box('Roble', (w - .052, d, .024), (0, 0, z), .003)
        if k in (1, 2, 3):
            box('Led', (w - .10, .012, .006), (0, .16, z + .385), 0)
            for i, x in enumerate((-.45, 0, .45)): visor(x, 0, z + .072, 0, 'Blanco' if (i + k) % 2 else 'Grafito')
    for s in (-1, 1): box('Blanco', (w / 2 - .035, .018, .39), (s * (w / 4 - .008), -d / 2 + .010, .31), .003); box('Roble_oscuro', (.12, .012, .012), (s * .10, -d / 2 - .004, .47), .004)

def mesa_tablets():
    z = 1.02; box('Roble', (1.6, .68, .032), (0, 0, z - .016), .006, 2)
    for s in (-1, 1): box('Blanco', (.05, .54, z - .032), (s * .70, 0, (z - .032) / 2), .010, 2)
    box('Blanco', (1.38, .03, .10), (0, 0, z - .12), .005)
    for i, x in enumerate((-.50, 0, .50)):
        M = T((x, -.08, z + .075), -62); box('Grafito', (.255, .008, .18), (0, 0, 0), .003, 2, M=M); screen(['Pantalla_diseno', 'Pantalla_cad', 'Pantalla_bloques'][i], .24, .165, (0, -.0045, 0), M=M); box('Aluminio', (.10, .10, .008), (x, .0, z + .004), .003); box('Aluminio', (.03, .012, .09), (x, .0, z + .045), .003, rx=-20)

def biombo():
    """Panel acustico curvo de fieltro acanalado."""
    R, H = 1.05, 1.80; a0 = .62; n = 34
    for i in range(n):
        a = -a0 + 2 * a0 * (i + .5) / n; soft('Fieltro_salvia', (.040, .042, H), (R * math.sin(a), R - R * math.cos(a), H / 2 + .02), .018, 0, 2, rz=math.degrees(a))
    sheet('Fieltro_salvia', lambda u, v: Vector((R * math.sin(a0 * u * .985), R - R * math.cos(a0 * u * .985), .03 + v * (H - .02))), 24, 1, .016)
    for z in (.02, H + .025):
        bm = bmesh.new(); vs = [[bm.verts.new((r * math.sin(t), R - r * math.cos(t), z)) for r in (R - .03, R + .03)] for t in [-a0 + 2 * a0 * i / 24 for i in range(25)]]
        fs = [bm.faces.new((p[0], p[1], q[1], q[0])) for p, q in zip(vs, vs[1:])]; bmesh.ops.solidify(bm, geom=fs, thickness=.024); add(bm, 'Roble')

def banco_maker(var=0):
    z = .92; box('Abedul', (2.4, .85, .040), (0, 0, z - .02), .005, 2); patas((-1.12, 1.12), .85, z - .04, 'Blanco'); box('Abedul', (2.16, .60, .02), (0, 0, .20), .003)
    for k in range(3): box('Blanco', (.50, .56, .19), (.78, .02, .62 - .20 * k + .13), .006, 2); box('Roble_oscuro', (.16, .014, .012), (.78, -.267, .62 - .20 * k + .19), .004)
    box('Blanco', (2.3, .02, .62), (0, .40, z + .40), .004); random.seed(var)
    for i in range(23):
        for j in range(6): cyl('Hueco', .006, .003, (-1.1 + .1 * i, .389, z + .15 + .1 * j), v=6, rx=90)
    for i in range(6):   # herramientas colgadas
        x = -1.0 + .20 * i; h = .16 + .05 * ((i * 7) % 3); cyl(['Naranja', 'Cian', 'Negro'][i % 3], .013, .10, (x, .365, z + .55), v=12, bev=.003); cyl('Aluminio', .004, h, (x, .365, z + .50 - h / 2), v=8)
    box('Led', (2.2, .03, .010), (0, .28, z + .74), 0); box('Grafito', (2.26, .05, .02), (0, .28, z + .757), .004)
    for s in (-1, 1): box('Grafito', (.03, .16, .02), (s * 1.0, .33, z + .757), .003)
    box('Tapete_verde', (.62, .42, .003), (-.55, -.12, z + .002), .001)
    if var: laptop('Pantalla_cad', .30, -.10, z, -8); taza(.62, -.05, z); robot(-.55, -.08, z + .003, 'Naranja', 25)
    else:
        for i, (x, m) in enumerate(((.05, 'Naranja'), (.30, 'Cian'), (.50, 'Amarillo'))): lathe(m, [(.001, 0), (.06, 0), (.075, .05), (.03 + .01 * i, .11), (.055, .16), (.05, .16), (.001, .02)], (x, .05, z), 6 + 2 * i)
        cuaderno(-.55, -.12, z + .003, 8, 'Tela_salvia'); box('Aluminio', (.30, .028, .003), (-.52, -.27, z + .005), .001, rz=6)
def banco_maker_b(): banco_maker(1)

def impresora():
    """Impresora 3D cerrada, sobre un gabinete."""
    box('Blanco', (.62, .60, .62), (0, 0, .33), .010, 2); box('Roble_oscuro', (.014, .012, .14), (.22, -.306, .42), .004); z = .64
    box('Grafito', (.46, .46, .03), (0, 0, z + .015), .008, 2); box('Grafito', (.46, .46, .05), (0, 0, z + .475), .010, 2)
    for x in (-.215, .215):
        for y in (-.215, .215): box('Grafito', (.03, .03, .44), (x, y, z + .24), .006, 2)
    box('Blanco', (.40, .01, .42), (0, .222, z + .24), 0); box('Vidrio', (.40, .004, .41), (0, -.226, z + .245), 0)
    box('Negro', (.30, .30, .008), (0, 0, z + .10), .002); box('Led', (.36, .012, .008), (0, -.16, z + .445), 0); box('Naranja', (.07, .07, .06), (.02, .02, z + .36), .012, 2); cyl('Aluminio', .005, .40, (0, .02, z + .37), v=8, ry=90)
    lathe('Cian', [(.001, 0), (.055, 0), (.07, .05), (.05, .10), (.035, .15), (.045, .21), (.001, .21)], (.02, .02, z + .104), 8); screen('Pantalla_datos', .10, .055, (.14, -.2315, z + .475)); cyl('Naranja', .09, .06, (0, .05, z + .535), v=28, bev=.005)

def cortadora():
    box('Blanco', (1.30, .85, .62), (0, 0, .38), .025, 3); box('Grafito', (1.24, .80, .06), (0, 0, .05), .008); box('Blanco', (1.30, .22, .22), (0, .315, .79), .03, 3)
    box('Vidrio_ambar', (1.10, .56, .012), (0, -.10, .775), .003, rx=-9); box('Grafito', (1.18, .64, .025), (0, -.10, .755), .008, 2, rx=-9); box('Led', (1.0, .01, .01), (0, .19, .735), 0); box('Aluminio', (.36, .02, .02), (0, -.44, .70), .006)
    screen('Pantalla_datos', .20, .11, (.45, .2015, .81)); cyl('Rojo', .022, .02, (.60, .20, .85), v=20, rx=90, bev=.003)

def gabinete():
    """Estanteria abierta con cajas, para el taller."""
    w, d, h = 1.2, .42, 1.9
    for x in (-w / 2, w / 2):
        for y in (-d / 2, d / 2): box('Grafito', (.028, .028, h), (x, y, h / 2), .004)
    random.seed(3)
    for k, z in enumerate((.12, .55, .98, 1.41, 1.84)):
        box('Abedul', (w, d, .024), (0, 0, z), .003)
        if k < 4:
            for i in range(3): box(['Blanco', 'Fieltro_salvia', 'Papel', 'Fieltro_terracota'][(i + k) % 4], (.33, .34, .20 + .05 * ((i + k) % 3)), (-.39 + .39 * i, 0, z + .012 + (.20 + .05 * ((i + k) % 3)) / 2), .012, 2)

def carro():
    box('Blanco', (.62, .44, .60), (0, 0, .44), .012, 2); box('Abedul', (.66, .48, .024), (0, 0, .755), .004, 2)
    for k in range(4): box('Blanco', (.58, .012, .13), (0, -.224, .22 + .145 * k), .004, 2); box('Naranja', (.20, .014, .010), (0, -.234, .265 + .145 * k), .003)
    for x in (-.26, .26):
        for y in (-.17, .17): cyl('Negro', .045, .03, (x, y, .045), v=20, ry=90, bev=.006); box('Aluminio', (.04, .05, .05), (x, y, .115), .004)
    tube('Grafito', [(.31, -.16, .66), (.40, -.16, .68), (.40, .16, .68), (.31, .16, .66)], .012)

def jardinera(): box('Roble', (2.0, .60, .42), (0, 0, .23), .008, 2); box('Tierra', (1.92, .52, .02), (0, 0, .435), 0); box('Grafito', (1.92, .52, .03), (0, 0, .015), 0)

def luminaria():
    """Perfil LED suspendido (2,4 m); el pivote es el cielo."""
    box('Grafito', (2.4, .07, .08), (0, 0, -.60), .006, 2); box('Led', (2.36, .054, .006), (0, 0, -.642), 0); box('Led', (2.36, .04, .004), (0, 0, -.558), 0)
    for s in (-1, 1): cyl('Grafito', .0025, .56, (s * 1.0, 0, -.28), v=6)

def gradas(largo=2.7):
    for k in range(3):
        d = 1.0 / 3; h = .30 * (k + 1); y = -.5 + d * (k + .5)
        box('Blanco_mesa', (largo, d, h - .03), (0, y, (h - .03) / 2), 0); box('Roble', (largo + .012, d + .012, .032), (0, y - .004, h - .016), .005, 2); box('Led', (largo - .04, .006, .008), (0, y - d / 2 - .003, h - .040), 0)
    for i, (x, k, m) in enumerate(((-.38, 0, 'Fieltro_terracota'), (.12, 1, 'Tela_salvia'), (.34, 0, 'Tela_arena'), (-.20, 2, 'Tela_arena'))): soft(m, (.42, .30, .055), (x * largo, -.5 + (k + .5) / 3, .30 * (k + 1) + .026), .026, .006, 6)
def gradas_b(): gradas(2.1)

# ---- Sala de exposiciones y recepción -----------------------------------------------------------------------------
def silla_visita(c='Plastico_terracota', pata='Grafito'):
    """Silla apilable de casco curvo."""
    def f(u, v):
        if v < .5: t = v / .5; return Vector((u * .215, -.21 + .40 * t, .445 - .012 * (1 - u * u) - .006 * t))
        t = (v - .5) / .5; return Vector((u * (.215 - .02 * t), .19 + .10 * t + .035 * math.sin(t * 1.6) - .03 * u * u * t, .44 + .40 * t ** 1.15))
    sheet(c, f, 10, 18, .012)
    for s in (-1, 1):
        tube(pata, [(s * .20, -.22, .008), (s * .175, -.17, .425), (s * .175, .15, .42), (s * .21, .25, .008)], .010)
    for y in (-.13, .12): tube(pata, [(-.175, y, .425), (.175, y, .42)], .008)
def silla_visita_b(): silla_visita('Plastico_blanco', 'Aluminio')
def silla_visita_c(): silla_visita('Plastico_azul')
def silla_visita_d(): silla_visita('Plastico_mostaza')

def sillon_charla():
    for k in range(4): box('Aluminio', (.29, .034, .020), (.16 * math.cos(math.radians(45 + 90 * k)), .16 * math.sin(math.radians(45 + 90 * k)), .05), .008, 2, ry=5, rz=45 + 90 * k)
    cyl('Aluminio', .020, .30, (0, 0, .20), v=16); soft('Tela_arena', (.54, .52, .11), (0, 0, .40), .05, .012, 9)
    def f(u, v): a = u * 1.75; r = .31 + .035 * v; return Vector((r * math.sin(a), -.02 + r * math.cos(a), .36 + v * (.22 + .20 * (.5 + .5 * math.cos(min(abs(a) * 1.35, math.pi))))))
    sheet('Tela_arena', f, 28, 8, .035)

def mesa_auxiliar():
    cyl('Roble', .22, .022, (0, 0, .47), v=36, bev=.005)
    for k in range(3): a = math.radians(120 * k + 30); tube('Grafito', [(.17 * math.cos(a), .17 * math.sin(a), .0), (.09 * math.cos(a), .09 * math.sin(a), .46)], .008)
    for x, y in ((-.08, .04), (.07, -.05)): lathe('Vidrio', [(.001, .003), (.028, .003), (.033, .11), (.030, .11), (.026, .012), (.001, .012)], (x, y, .481), 20)

def mesa_cafe(img='Pantalla_codigo', rz=20):
    cyl('Roble', .42, .028, (0, 0, .735), v=48, bev=.006); cyl('Negro_mate', .032, .70, (0, 0, .37), v=20); cyl('Negro_mate', .24, .016, (0, 0, .010), v=40, bev=.004)
    laptop(img, .06, -.10, .749, rz); taza(-.20, .12, .749); cuaderno(-.10, -.24, .749, -18, 'Tapete_verde')
def mesa_cafe_b(): mesa_cafe('Pantalla_datos', -160)

def escenario():
    """Tarima de 5,0 x 2,1 m y 45 cm de alto con dos peldaños al frente."""
    box('Roble', (5.0, 2.1, .44), (0, 0, .22), 0); box('Tablas', (5.02, 2.12, .02), (0, 0, .44), .004, 1); box('Led', (4.9, .006, .010), (0, -1.056, .418), 0)
    for k, (h, y) in enumerate(((.30, -1.05 - .15), (.15, -1.05 - .45))): box('Roble', (3.0, .30, h - .02), (0, y, (h - .02) / 2), 0); box('Tablas', (3.02, .315, .02), (0, y - .005, h - .01), .004); box('Led', (2.9, .005, .007), (0, y - .1545, h - .028), 0)

def panel_escenario():
    box('Roble', (3.7, .10, 3.05), (0, .05, 1.525), .004); box('Grafito', (3.34, .035, 1.90), (0, -.012, 1.86), .006, 2); screen('Pantalla_charla', 3.28, 1.845, (0, -.0305, 1.86))
    for s in (-1, 1): box('Led', (.012, .016, 3.0), (s * 1.862, .06, 1.52), 0); box('Hueco', (.004, .004, 3.05), (s * 1.70, -.001, 1.525), 0)

def panel_pantalla(img='Pantalla_agenda'):
    """Pantalla sobre respaldo de roble con halo; pivote al centro, muro en y=0."""
    box('Led', (3.02, .012, 2.02), (0, -.022, 0), 0); box('Roble', (3.1, .045, 2.1), (0, -.052, 0), .005, 2); box('Negro', (2.64, .035, 1.50), (0, -.090, 0), .006, 2); screen(img, 2.60, 1.4625, (0, -.1085, 0))
def panel_pantalla_b(): panel_pantalla('Pantalla_explora')

def atril():
    box('Grafito', (.56, .42, .03), (0, 0, .015), .006, 2); box('Blanco', (.46, .34, 1.02), (0, .0, .54), .02, 3); box('Grafito', (.54, .42, .03), (0, -.0, 1.085), .008, 2, rx=-12); box('Led_cian', (.30, .004, .012), (0, -.173, .80), 0); tube('Negro', [(.10, .08, 1.10), (.10, .10, 1.26), (.08, .20, 1.34)], .006, smooth=True); soft('Negro', (.03, .06, .03), (.078, .22, 1.35), .014, 0, 3)

def cercha():
    """Cercha de iluminación de 5,8 m con seis focos."""
    L = 5.8; q = [(-.13, 0), (.13, 0), (0, -.22)]; n = 20
    for y, z in q: tube('Negro_mate', [(-L / 2, y, z), (L / 2, y, z)], .020)
    for i in range(n):
        a, b = -L / 2 + L * i / n, -L / 2 + L * (i + 1) / n
        for (y0, z0), (y1, z1) in ((q[0], q[1]), (q[1], q[2]), (q[2], q[0])): tube('Negro_mate', [(a, y0, z0), (b, y1, z1)] if i % 2 else [(a, y1, z1), (b, y0, z0)], .008, res=4)
    for x in (-2.3, 2.3): cyl('Negro_mate', .006, 1.9, (x, 0, .95), v=8)
    for i in range(6):
        x = -2.4 + .96 * i; box('Negro', (.05, .06, .12), (x, 0, -.29), .006); M = T((x, 0, -.46), 52, 0, (x * -7)); cyl('Negro_mate', .085, .26, (0, 0, .0), v=24, bev=.010, M=M); cyl('Led', .062, .004, (0, 0, -.131), v=24, M=M)
        tube('Negro_mate', [(x - .10, 0, -.44), (x - .10, 0, -.35), (x + .10, 0, -.35), (x + .10, 0, -.44)], .008)

def foco_cilindro(cable=0):
    if cable: cyl('Negro_mate', .004, cable, (0, 0, cable / 2), v=8)
    cyl('Negro_mate', .075, .30, (0, 0, -.15), v=32, bev=.006); cyl('Led', .058, .004, (0, 0, -.2995), v=28)
def foco_colgante(): foco_cilindro(3.6)

def macetero_colgante(sem=4):
    random.seed(sem); lathe('Roble', [(.001, -.98), (.17, -.96), (.24, -.86), (.26, -.74), (.235, -.74), (.21, -.84), (.001, -.86)], n=32); cyl('Tierra', .225, .02, (0, 0, -.77), v=28)
    cyl('Negro_mate', .004, 3.0, (0, 0, 1.5), v=8)
    for k in range(3): a = 2.1 * k; tube('Papel', [(.25 * math.cos(a), .25 * math.sin(a), -.745), (0, 0, 0)], .004)
    for i in range(34):
        a = random.uniform(0, 6.283); r = random.uniform(.16, .27); L = random.uniform(.15, .75); p = [Vector((r * math.cos(a) * .5, r * math.sin(a) * .5, -.75)), Vector((r * math.cos(a) * 1.15, r * math.sin(a) * 1.15, -.68)), Vector((r * math.cos(a) * 1.4, r * math.sin(a) * 1.4, -.78 - L * .5)), Vector((r * math.cos(a) * 1.35 + random.uniform(-.05, .05), r * math.sin(a) * 1.35, -.80 - L))]
        tube('Hoja_oscura', p, .003, smooth=True, res=4); n = int(6 + L * 22)
        for j in range(n):
            t = (j + random.random()) / n * 2.999; k = int(t); c = p[k].lerp(p[k + 1], t - k); w = random.uniform(.028, .048)
            bm = bmesh.new(); v = [bm.verts.new(q) for q in ((0, 0, 0), (w * .5, w * .55, .010), (0, w * 1.35, -.006), (-w * .5, w * .55, .010))]; bm.faces.new((v[0], v[1], v[2])); bm.faces.new((v[0], v[2], v[3])); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.0015)
            add(bm, 'Hoja' if random.random() < .6 else 'Hoja_oscura', T(c, random.uniform(-70, 10), random.uniform(-30, 30), math.degrees(a) - 90 + random.uniform(-80, 80)))
def macetero_colgante_b(): macetero_colgante(9)

def ducto():
    """Ducto espiral galvanizado de 10,6 m a lo largo de X."""
    L, R = 10.6, .20; prof = []; n = 62
    for i in range(n): z = -L / 2 + L * i / n; prof += [(R, z), (R, z + L / n * .84), (R + .007, z + L / n * .9), (R + .007, z + L / n * .97)]
    lathe('Aluminio', prof, n=22, M=T((0, 0, 0), 0, 90, 0))
    for x in (-3.6, 0, 3.6): box('Aluminio', (.34, .16, .10), (x, 0, -.21), .008); box('Negro_mate', (.29, .11, .004), (x, 0, -.262), 0); cyl('Negro_mate', .005, 2.7, (x + .5, 0, 1.5), v=8); cyl('Aluminio', .213, .03, (x + .5, 0, 0), v=22, ry=90)

def pilar_madera(alto=6.45):
    """Revestimiento de tacos de madera de relieve irregular alrededor de un pilar de 40 cm."""
    random.seed(11); r = .225; z = 0
    while z < alto - .02:
        h = min(random.choice((.16, .22, .30, .38)), alto - z)
        for k in range(4):
            x = -.25
            while x < .245:
                w = min(random.choice((.10, .14, .18)), .25 - x); w = .25 - x if .25 - x - w < .06 else w; d = random.uniform(.028, .075)
                box(random.choice(('Roble_viejo', 'Roble_viejo', 'Roble_viejo_b', 'Roble_viejo_c')), (w - .003, d, h - .003), (x + w / 2, -r - d / 2, z + h / 2), .004, 1, M=T((0, 0, 0), 0, 0, 90 * k)); x += w
        z += h
def pilar_madera_b(): pilar_madera(5.25)

def exhibidor(k=0):
    box('Blanco_mesa', (.46, .46, .92), (0, 0, .49), .006, 2); box('Grafito', (.42, .42, .03), (0, 0, .015), 0); box('Roble', (.48, .48, .024), (0, 0, .962), .004, 2); box('Led', (.40, .40, .003), (0, 0, .9755), 0); box('Vidrio', (.42, .42, .42), (0, 0, 1.187), .002)
    box('Papel', (.16, .004, .10), (0, -.234, .76), 0)
    if k == 0: robot(0, 0, .978, 'Naranja', 25)
    elif k == 1: lathe('Cian', [(.001, 0), (.075, 0), (.105, .09), (.05, .18), (.062, .27), (.055, .27), (.042, .18), (.001, .02)], (0, 0, .978), 9)
    else:
        for s in (0, 90): box('Grafito', (.30, .022, .014), (0, 0, 1.12), .004, 2, rz=45 + s)
        soft('Blanco', (.11, .11, .055), (0, 0, 1.125), .025, .004, 5); cyl('Aluminio', .004, .13, (0, 0, 1.04), v=8)
        for a in range(4): x, y = .15 * math.cos(math.radians(45 + 90 * a)), .15 * math.sin(math.radians(45 + 90 * a)); cyl('Naranja', .014, .03, (x, y, 1.135), v=14); box('Negro', (.13, .012, .003), (x, y, 1.153), 0, rz=30 + 50 * a)
def exhibidor_b(): exhibidor(1)
def exhibidor_c(): exhibidor(2)

def alfombra_redonda(): cyl('Tela_arena', 1.45, .012, (0, 0, .006), v=72, bev=.003)

def meson_recepcion():
    """Mesón de 2,6 m con tramo bajo accesible (75 cm); el público queda al frente."""
    box('Fieltro_oscuro', (1.74, .56, 1.02), (.42, .03, .53), 0); n = 29
    for i in range(n): box('Roble', (.040, .024, 1.0), (-.43 + 1.72 * i / (n - 1), -.262, .53), .003)
    for s, x in ((0, 1.30), (1, -.46)): box('Roble', (.03, .60, 1.04), (x, .02, .53), .003)
    box('Blanco_mesa', (1.86, .66, .035), (.42, .0, 1.0675), .006, 2); box('Led', (1.72, .008, .010), (.42, -.285, 1.044), 0); box('Led', (1.70, .008, .010), (.42, -.24, .030), 0)
    box('Blanco_mesa', (.88, .66, .035), (-.88, .0, .7525), .006, 2); box('Roble', (.03, .60, .735), (-1.30, .02, .3675), .003); box('Roble', (.86, .024, .30), (-.88, .24, .585), .002)
    monitor('Pantalla_agenda', .62, .10, 1.085, rz=180); teclado(.62, .25, 1.085, 180, m='Blanco'); suculenta(1.10, -.10, 1.085, 1.3); cuaderno(.05, -.12, 1.085, 14, 'Fieltro_terracota'); box('Papel', (.10, .21, .05), (-.88, -.10, .795), .002); lathe('Ceramica', [(.001, 0), (.035, 0), (.04, .10), (.035, .10), (.001, .01)], (-1.15, .05, .77), 20)

def texto(t, m, s, loc, bold=True):
    cu = bpy.data.curves.new('tx', 'FONT'); cu.body = t; cu.size = s; cu.extrude = .009; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.resolution_u = 3; cu.font = bpy.data.fonts.load('C:/Windows/Fonts/' + ('segoeuib.ttf' if bold else 'segoeui.ttf'), check_existing=True)
    o = bpy.data.objects.new('tx', cu); bpy.context.collection.objects.link(o); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    bm = bmesh.new(); bm.from_mesh(me); add(bm, m, T(loc, 90), smooth=False)

def panel_recepcion():
    """Tabique de listones de 2,9 x 2,75 m con el nombre del centro."""
    box('Fieltro_oscuro', (2.9, .09, 2.75), (0, .05, 1.375), 0); n = 48
    for i in range(n): box('Roble', (.040, .024, 2.70), (-1.41 + 2.82 * i / (n - 1), -.007, 1.375), 0)
    for s in (-1, 1): box('Roble', (.02, .13, 2.75), (s * 1.455, .04, 1.375), .002)
    box('Roble', (2.93, .13, .02), (0, .04, 2.755), .002)
    texto('CENTRO DE', 'Negro_mate', .20, (0, -.03, 2.16)); texto('INNOVACIÓN', 'Negro_mate', .33, (0, -.03, 1.87)); box('Led', (1.9, .010, .014), (0, -.026, 1.62), 0)

def totem_directorio(): box('Grafito', (.62, .36, .02), (0, 0, .01), .005, 2); box('Grafito', (.60, .07, 1.82), (0, 0, .93), .012, 3); screen('Pantalla_directorio', .53, .942, (0, -.0365, 1.22)); box('Led_cian', (.53, .003, .008), (0, -.036, .68), 0)

# ---- Personas de escala: mismas figuras del video, reducidas y con materiales propios -------------------------------
def persona_(pose, fem, pelo, ropa, piel='a', hc='a', pant='Tela_jean', h=1.66, cred=False):
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'video_centro')); import persona as P
    antes = set(bpy.data.objects); P._m.clear(); P._c.clear(); P.person('p', (0, 0, 0), 0, pose, fem, pelo, h=h, detail=1.15); bpy.context.view_layer.update()
    N = dict(torso=ropa, piernas=pant, zapatos='Zapato', piel='Piel_' + piel, manos='Piel_' + piel, pelo='Pelo_' + hc)
    obs = [(o, o.matrix_world.copy()) for o in bpy.data.objects if o not in antes]   # antes de borrar el padre, que lleva la escala
    for o, M in obs:
        if o.type == 'MESH':
            k = o.name.split('_')[-1].split('.')[0]; bm = bmesh.new(); bm.from_mesh(o.data); n = len(bm.faces); bm.free()
            q = bpy.data.objects.new('q', o.data.copy()); bpy.context.collection.objects.link(q)
            if k in N: d = q.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, dict(torso=2300, piernas=1500, zapatos=500, piel=1900, manos=900, pelo=1400)[k] / (n * 2))
            elif n > 200: d = q.modifiers.new('d', 'DECIMATE'); d.ratio = 200 / n
            m = N.get(k) or ('Ojo_blanco' if k.startswith(('ojo', 'brillo')) else 'Labio' if k == 'labios' else 'Pelo_a')
            me = bpy.data.meshes.new_from_object(q.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(q); me.materials.clear()
            if k.startswith('ceja'):
                for v in me.vertices: u = (abs(v.co.x) - .0378) / .024; v.co.z += .001 + .0045 * u * u + .0030 * u   # cejas serenas
            bm = bmesh.new(); bm.from_mesh(me); add(bm, m, M)
        bpy.data.objects.remove(o)
    if cred: tube('Cian', [(-.055, -.055, 1.40), (0, -.120, 1.13), (.055, -.055, 1.40)], .004); box('Papel', (.06, .005, .085), (0, -.122, 1.085), .002)
def _p(n, *a, **k):
    def f(): persona_(*a, **k)
    f.__name__ = 'persona_' + n; return f
PERSONAS = [_p('publico1', 'sentado', True, 'largo', 'Tela_arena', 'a', 'b'), _p('publico2', 'sentado2', False, 'corto', 'Ropa_grafito', 'b', 'a', 'Ropa_noche', h=1.74), _p('publico3', 'sentado', True, 'mono', 'Ropa_burdeo', 'a', 'a'), _p('publico4', 'sentado2', False, 'corto', 'Ropa_gris', 'c', 'c', h=1.72),
    _p('publico5', 'sentado2', True, 'cola', 'Tela_salvia', 'd', 'a', 'Ropa_noche'), _p('publico6', 'sentado', False, 'corto', 'Ropa_noche', 'a', 'a', 'Tela_jean', h=1.76), _p('laptop1', 'teclado', True, 'largo', 'Papel', 'a', 'c'), _p('laptop2', 'teclado', False, 'corto', 'Ropa_bosque', 'b', 'a', h=1.72),
    _p('panel1', 'sentado2', False, 'corto', 'Ropa_noche', 'a', 'a', 'Ropa_grafito', h=1.75), _p('panel2', 'sentado', True, 'largo', 'Papel', 'b', 'a'), _p('panel3', 'sentado2', True, 'mono', 'Ropa_ocre', 'c', 'b', 'Ropa_noche'), _p('panel4', 'sentado', False, 'corto', 'Ropa_bosque', 'd', 'a', 'Ropa_noche', h=1.74),
    _p('recepcion', 'teclado0', True, 'mono', 'Ropa_turquesa', 'a', 'a', 'Ropa_noche', h=1.68, cred=True), _p('visita1', 'pie', True, 'cola', 'Ropa_noche', 'b', 'b', h=1.66), _p('visita2', 'pie', False, 'corto', 'Ropa_bosque', 'a', 'c', 'Ropa_noche', h=1.75), _p('guia', 'senalar', True, 'largo', 'Ropa_turquesa', 'a', 'a', 'Ropa_noche', h=1.70, cred=True)]

MODELOS = [silla_trabajo, silla_trabajo_b, silla_gamer, mesa_equipo, mesa_equipo_b, puesto_aula, puesto_gamer, puesto_gamer_b, sofa_modular, butaca, mesa_centro, puff, puff_b, taburete, taburete_alto, mesa_robotica, pantalla_movil, soporte_vr, estante_visores, mesa_tablets, biombo, banco_maker, banco_maker_b, impresora, cortadora, gabinete, carro, jardinera, luminaria, gradas, gradas_b,
    silla_visita, silla_visita_b, silla_visita_c, silla_visita_d, sillon_charla, mesa_auxiliar, mesa_cafe, mesa_cafe_b, escenario, panel_escenario, panel_pantalla, panel_pantalla_b, atril, cercha, foco_cilindro, foco_colgante, macetero_colgante, macetero_colgante_b, ducto,
    pilar_madera, pilar_madera_b, exhibidor, exhibidor_b, exhibidor_c, alfombra_redonda, meson_recepcion, panel_recepcion, totem_directorio] + PERSONAS
os.makedirs(OUT, exist_ok=True); lay = 0
for fn in MODELOS:
    if ONLY and fn.__name__ not in ONLY: continue
    if not lay: bpy.ops.wm.read_factory_settings(use_empty=True)
    parts = []; fn(); bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = o.data.name = fn.__name__
    o.data.set_sharp_from_angle(angle=math.radians(40)); o.modifiers.new('n', 'WEIGHTED_NORMAL').keep_sharp = True
    o.modifiers.new('t', 'TRIANGULATE').keep_custom_normals = True; bpy.ops.object.convert(target='MESH')
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, fn.__name__ + '.fbx'), use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', use_tspace=False, bake_anim=False, path_mode='STRIP')
    d = o.dimensions; print('MODELO %-18s tris %6d  %.2f x %.2f x %.2f  mats %d' % (fn.__name__, len(o.data.polygons), d.x, d.y, d.z, len(o.data.materials)))
    o.location = ((lay % 7) * 3.2, -(lay // 7) * 3.0, 0); lay += 1
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.environ.get('VISTA', OUT), 'mobiliario_moderno.blend')) if os.environ.get('VISTA') else None
