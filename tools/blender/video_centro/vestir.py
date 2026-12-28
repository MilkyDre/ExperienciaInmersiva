"""Viste, ilumina, puebla y renderiza una o varias tomas del video.
blender -b centro.blend --factory-startup --python vestir.py -- SALIDA VOCES ANCHO MUESTRAS MODO toma[,toma]   (MODO: foto | anim)"""
import bpy, bmesh, sys, os, json, math, random, time, wave
from mathutils import Vector as V, Matrix, Quaternion
AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
import persona as P
from tomas import TOMAS
OUT, VOC, W, SPP, MODO, CUALES = sys.argv[sys.argv.index('--') + 1:][:6]; W, SPP = int(W), int(SPP); FPS = 24
sc = bpy.context.scene; col = sc.collection; Z1, Z2, Z3 = -3.55, 0.0, 0.6
GUION = {g['id']: g for g in json.load(open(os.path.join(AQ, 'guion.json'), encoding='utf8'))}
# ---------- sombreadores
class NT:
    def __init__(s, name):
        s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.t = s.m.node_tree; s.t.nodes.clear(); s.out = s.n('OutputMaterial')
    def n(s, k): return s.t.nodes.new('ShaderNode' + k)
    def put(s, sock, v):
        if isinstance(v, bpy.types.NodeSocket): s.t.links.new(v, sock)
        elif isinstance(v, (int, float)): sock.default_value = v
        else: sock.default_value = (*v, 1) if sock.type == 'RGBA' and len(v) == 3 else v
    def M(s, op, *a, clamp=False):
        n = s.n('Math'); n.operation = op; n.use_clamp = clamp
        for i, q in enumerate(a): s.put(n.inputs[i], q)
        return n.outputs[0]
    def pos(s):
        g = s.n('NewGeometry'); x = s.n('SeparateXYZ'); s.t.links.new(g.outputs['Position'], x.inputs[0]); return g.outputs['Position'], x.outputs
    def time(s, k=1.0):
        n = s.n('Value'); d = n.outputs[0].driver_add('default_value').driver; d.expression = f'frame*{k / FPS:.6f}'; return n.outputs[0]
    def mix(s, f, a, b, mode='MIX'):
        n = s.n('Mix'); n.data_type = 'RGBA'; n.blend_type = mode; s.put(n.inputs[0], f); i = [q for q in n.inputs if q.type == 'RGBA']; s.put(i[0], a); s.put(i[1], b); return next(q for q in n.outputs if q.type == 'RGBA')
    def ss(s, v, a, b):
        n = s.n('MapRange'); n.interpolation_type = 'SMOOTHSTEP'; s.put(n.inputs[0], v); n.inputs[1].default_value = a; n.inputs[2].default_value = b; return n.outputs[0]
    def noise(s, vec, scale, w=None, detail=3):
        n = s.n('TexNoise'); n.noise_dimensions = '4D' if w is not None else '3D'; s.put(n.inputs['Vector'], vec); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail
        if w is not None: s.put(n.inputs['W'], w)
        return n.outputs[0], n.outputs[1]
    def emit(s, c, k=1.0):
        e = s.n('Emission'); s.put(e.inputs[0], c); s.put(e.inputs[1], k); s.t.links.new(e.outputs[0], s.out.inputs[0]); return e
    def stars(s, p, scale=7.0, size=.075, k=2.2):
        v = s.n('TexVoronoi'); s.put(v.inputs['Vector'], p); v.inputs['Scale'].default_value = scale; x = s.n('SeparateColor'); s.t.links.new(v.outputs['Color'], x.inputs[0])
        r = s.M('MULTIPLY', s.M('POWER', x.outputs[0], 3.0), size); d = s.M('SUBTRACT', 1.0, s.M('DIVIDE', v.outputs['Distance'], s.M('ADD', r, .004)), clamp=True)
        tw = s.M('ADD', .75, s.M('MULTIPLY', .25, s.M('SINE', s.M('ADD', s.time(2.0), s.M('MULTIPLY', x.outputs[1], 40))))); return s.M('MULTIPLY', s.M('MULTIPLY', d, tw), k)
def addv(a, v, k): 
    n = a.n('VectorMath'); n.operation = 'MULTIPLY_ADD'; a.put(n.inputs[0], v); n.inputs[1].default_value = (k,) * 3; return n
def warp(a, p, k, w):
    nz = a.noise(p, 1.1, w, 2)[1]; n = addv(a, nz, k); a.put(n.inputs[2], p); return n.outputs[0]
def caustic(a, p, t, scale=1.7):
    q = warp(a, p, .55, t); v = a.n('TexVoronoi'); v.voronoi_dimensions = '4D'; v.feature = 'SMOOTH_F1'; a.put(v.inputs['Vector'], q); a.put(v.inputs['W'], t); v.inputs['Scale'].default_value = scale; v.inputs['Smoothness'].default_value = .35
    return a.M('POWER', a.M('MAXIMUM', a.M('MULTIPLY', v.outputs['Distance'], 1.12), 0.0), 4.2)
def m_oceano(piso):
    a = NT('v_oceano_' + str(piso)); p, x = a.pos(); t = a.time(.35); c = caustic(a, p, t, 1.55 if piso else 1.0)
    if piso: b = a.mix(a.noise(p, .6)[0], (.0, .045, .11), (.0, .13, .22)); a.emit(a.mix(a.M('MULTIPLY', a.ss(c, .02, .55), .55), b, (.16, .62, .74)), 1.0)
    else:
        g = a.ss(x[2], Z1, -.9); b = a.mix(g, (.0, .025, .085), (.015, .30, .46))
        q = a.n('CombineXYZ'); a.put(q.inputs[0], a.M('ADD', x[0], x[1])); a.put(q.inputs[1], a.M('MULTIPLY', x[2], .16)); r = a.ss(a.noise(q.outputs[0], 1.6, t, 2)[0], .5, .78)   # rayos de luz
        b = a.mix(a.M('MULTIPLY', a.M('MULTIPLY', r, g), .55), b, (.35, .9, 1.0)); b = a.mix(a.M('MULTIPLY', a.M('MULTIPLY', c, a.M('SUBTRACT', 1.0, g)), .5, clamp=True), b, (.1, .6, .7))
        roca = a.M('ADD', -3.35, a.M('MULTIPLY', a.noise(p, 1.3, None, 4)[0], .95)); b = a.mix(a.M('LESS_THAN', x[2], roca), b, a.mix(a.noise(p, 9)[0], (.0, .012, .035), (.004, .05, .09))); a.emit(b, 1.5)
    return a.m
def m_cielo(nombre, base=(.003, .006, .022), via=(.05, .045, .12), k=1.0, escala=6.0):
    a = NT(nombre); p, x = a.pos(); band = a.M('ADD', a.M('MULTIPLY', x[0], .45), a.M('ADD', x[1], x[2])); n1 = a.noise(p, .9, None, 5)[0]
    b = a.mix(a.M('MULTIPLY', a.ss(n1, .42, .72), .9), base, via); b = a.mix(a.M('MULTIPLY', a.ss(a.noise(p, 2.3, None, 6)[0], .5, .8), .35), b, (.16, .11, .16))
    s = a.M('ADD', a.stars(p, escala, .13, 4.5), a.stars(p, escala * 2.1, .15, 2.0)); b = a.mix(1.0, b, a.mix(s, (0, 0, 0), (.8, .9, 1.0)), 'ADD'); a.emit(b, k); return a.m
def m_mar(nombre, hz, luna=(37, 1.0), k=1.0):
    """horizonte nocturno: cielo con estrellas, resplandor de luna, costa y mar"""
    a = NT(nombre); p, x = a.pos(); t = a.time(.5); up = a.ss(x[2], hz, hz + 1.7); cielo = a.mix(up, (.05, .11, .20), (.004, .010, .035)); cielo = a.mix(1.0, cielo, a.mix(a.stars(p, 6.5, .085, 2.4), (0, 0, 0), (.8, .9, 1)), 'ADD')
    dx = a.M('SUBTRACT', x[0], luna[0]); dy = a.M('SUBTRACT', x[1], luna[1]); dz = a.M('SUBTRACT', x[2], hz + .85); d = a.M('SQRT', a.M('ADD', a.M('MULTIPLY', dx, dx), a.M('ADD', a.M('MULTIPLY', dy, dy), a.M('MULTIPLY', dz, dz))))
    cielo = a.mix(a.M('MULTIPLY', a.M('SUBTRACT', 1.0, a.ss(d, .1, 1.5)), .45), cielo, (.25, .38, .55)); cielo = a.mix(a.M('SUBTRACT', 1.0, a.ss(d, .150, .165)), cielo, (1.7, 1.65, 1.45))
    q = a.n('CombineXYZ'); a.put(q.inputs[0], a.M('ADD', x[0], x[1])); cerro = a.M('ADD', hz - .10, a.M('MULTIPLY', a.noise(q.outputs[0], 1.1, None, 4)[0], .42)); cielo = a.mix(a.M('LESS_THAN', x[2], cerro), cielo, (.004, .009, .016))
    w = a.n('CombineXYZ'); a.put(w.inputs[0], a.M('ADD', x[0], x[1])); a.put(w.inputs[1], a.M('MULTIPLY', x[2], 9.0)); o = a.noise(w.outputs[0], 1.6, t, 4)[0]; mar = a.mix(a.ss(o, .45, .72), (.003, .018, .04), (.03, .12, .19))
    ref = a.M('MULTIPLY', a.M('SUBTRACT', 1.0, a.ss(a.M('SQRT', a.M('ADD', a.M('MULTIPLY', dx, dx), a.M('MULTIPLY', dy, dy))), .1, 1.0)), a.ss(o, .5, .6)); mar = a.mix(ref, mar, (.75, .80, .75))
    a.emit(a.mix(a.M('GREATER_THAN', x[2], hz), mar, cielo), k); return a.m
def m_aguapiso():
    a = NT('v_agua'); p, x = a.pos(); t = a.time(.45); n = a.noise(warp(a, p, .4, t), 2.2, t, 4)[0]; c = a.mix(a.ss(n, .45, .75), (.002, .018, .038), (.02, .12, .18)); c = a.mix(a.M('MULTIPLY', caustic(a, p, t, 1.2), .5, clamp=True), c, (.25, .55, .65))
    b = a.n('BsdfPrincipled'); a.put(b.inputs['Base Color'], (.002, .01, .02)); b.inputs['Roughness'].default_value = .12; a.put(b.inputs['Emission Color'], c); b.inputs['Emission Strength'].default_value = .9; a.t.links.new(b.outputs[0], a.out.inputs[0]); return a.m
def m_holo(c=(.05, .62, 1.0), k=1.0):
    a = NT('v_holo'); p, x = a.pos(); lw = a.n('LayerWeight'); lw.inputs[0].default_value = .45; s = a.M('ADD', .78, a.M('MULTIPLY', .22, a.M('SINE', a.M('SUBTRACT', a.M('MULTIPLY', x[2], 330.0), a.time(5.0)))))
    b = a.M('MULTIPLY', a.M('ADD', .10, a.M('MULTIPLY', a.M('POWER', lw.outputs['Facing'], 1.5), 1.15)), a.M('MULTIPLY', s, k)); e = a.n('Emission'); a.put(e.inputs[0], c); a.put(e.inputs[1], b); tr = a.n('BsdfTransparent'); ad = a.n('AddShader')
    a.t.links.new(e.outputs[0], ad.inputs[0]); a.t.links.new(tr.outputs[0], ad.inputs[1]); a.t.links.new(ad.outputs[0], a.out.inputs[0]); a.m.surface_render_method = 'BLENDED'; a.m.use_backface_culling = True; return a.m
def m_haz(c=(.05, .5, .9), z0=-2.54, h=1.3, k=.10):
    a = NT('v_haz'); p, x = a.pos(); f = a.M('SUBTRACT', 1.0, a.ss(x[2], z0, z0 + h)); e = a.n('Emission'); a.put(e.inputs[0], c); a.put(e.inputs[1], a.M('MULTIPLY', f, k)); tr = a.n('BsdfTransparent'); ad = a.n('AddShader')
    a.t.links.new(e.outputs[0], ad.inputs[0]); a.t.links.new(tr.outputs[0], ad.inputs[1]); a.t.links.new(ad.outputs[0], a.out.inputs[0]); a.m.surface_render_method = 'BLENDED'; return a.m
def m_vidrio():
    a = NT('v_vidrio'); tr = a.n('BsdfTransparent'); a.put(tr.inputs[0], (.95, .985, .985)); g = a.n('BsdfGlossy'); g.inputs['Roughness'].default_value = .03; a.put(g.inputs[0], (.8, .9, .95)); lw = a.n('LayerWeight'); lw.inputs[0].default_value = .15
    m = a.n('MixShader'); a.put(m.inputs[0], a.M('ADD', .02, a.M('MULTIPLY', lw.outputs['Fresnel'], .35))); a.t.links.new(tr.outputs[0], m.inputs[1]); a.t.links.new(g.outputs[0], m.inputs[2]); a.t.links.new(m.outputs[0], a.out.inputs[0]); a.m.surface_render_method = 'BLENDED'; a.m.use_transparent_shadow = True; return a.m
def m_luz(n, c, k): a = NT(n); a.emit(c, k); return a.m
def m_liso(n, c, r=.6, metal=0, em=0):
    a = NT(n); b = a.n('BsdfPrincipled'); a.put(b.inputs['Base Color'], c); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = metal
    if em: a.put(b.inputs['Emission Color'], c); b.inputs['Emission Strength'].default_value = em
    a.t.links.new(b.outputs[0], a.out.inputs[0]); return a.m
def m_arena():
    a = NT('v_arena'); p, x = a.pos(); t = a.time(.12); n = a.noise(p, 1.5, t, 3)[0]; r = a.n('ValToRGB'); a.t.links.new(n, r.inputs[0]); e = r.color_ramp.elements; e[0].position, e[0].color = .36, (.01, .10, .35, 1); e[1].position, e[1].color = .72, (.75, .35, .10, 1)
    for q, c in ((.45, (.02, .35, .50, 1)), (.50, (.75, .65, .30, 1)), (.58, (.12, .42, .12, 1))): z = e.new(q); z.color = c
    l = a.M('LESS_THAN', a.M('ABSOLUTE', a.M('SUBTRACT', a.M('FRACT', a.M('MULTIPLY', n, 22.0)), .5)), .06); b = a.n('BsdfPrincipled'); k = a.mix(a.M('MULTIPLY', l, .6), r.outputs[0], (.02, .03, .03)); a.put(b.inputs['Base Color'], k); a.put(b.inputs['Emission Color'], k); b.inputs['Emission Strength'].default_value = .9; b.inputs['Roughness'].default_value = .95; a.t.links.new(b.outputs[0], a.out.inputs[0]); return a.m
R = {}
def mats():
    R.update(vid=m_vidrio(), oc=m_oceano(False), ocp=m_oceano(True), cie=m_cielo('v_cielo'), holo=m_holo(), neg=m_liso('v_negro', (.006, .007, .010), .75), agua=m_aguapiso(), hor=m_mar('v_hor', -2.25, (38.6, 3.4), 1.25), costa=m_mar('v_costa', -2.45, (28.6, .45), 1.2), est=m_cielo('v_cielo_barco', (.004, .010, .035), (.02, .03, .07), 1.0, 5.0),
        oro=m_liso('v_oro', (.95, .55, .12), .25, 1, .15), cian=m_luz('v_cian', (.05, .75, 1.0), 6), cal=m_luz('v_calida', (1.0, .62, .28), 5), blanca=m_luz('v_blanca', (1.0, .93, .82), 6), estrella=m_luz('v_estrella', (.75, .9, 1.0), 9), linea=m_luz('v_linea', (.15, .5, .9), 2.2), arena=m_arena())
    rep = {'Vidrio': 'vid', 'Ref_Causticas': 'ocp', 'Ref_Oceano': 'oc', 'Fondo_Marino': 'ocp', 'Ref_Constelaciones': 'cie', 'Inmersivo_Fantasma': 'holo', 'Barco_Agua': 'agua', 'Barco_Horizonte': 'hor', 'Barco_Estrellas': 'est', 'Ref_AroCian': 'cian', 'Luz_lineal_calida': 'cal', 'Ref_LuzCalida': 'cal', 'Panel_Luz': 'blanca', 'Inmersivo_Brillo': 'estrella', 'Util_Arena': 'arena', 'Panel_oscuro': 'neg', 'Barco_Farol': 'cal'}
    for o in bpy.data.objects:
        if o.type == 'MESH':
            for s in o.material_slots:
                if s.material and s.material.name in rep: s.material = R[rep[s.material.name]]
    def pr(n): m = bpy.data.materials.get(n); return next((q for q in m.node_tree.nodes if q.type == 'BSDF_PRINCIPLED'), None) if m else None
    for n, k in (('Util_Pantalla_azul', 2.2), ('Util_Pantalla_verde', 2.0), ('Util_Cian', .7), ('Pantalla_Led_0', 5), ('Pantalla_Led_1', 5), ('Pantalla_Led_3', 5), ('Pantalla_Led_4', 5), ('Pantalla_Fondo', 1.0), ('classic_laptop_screen', 1.0), ('Maqueta_Agua', .35)):
        q = pr(n)
        if q:
            q.inputs['Emission Strength'].default_value = k
            if not q.inputs['Emission Color'].is_linked: q.inputs['Emission Color'].default_value = q.inputs['Base Color'].default_value
    q = pr('Maqueta_Vela')
    for n in ('Hormigon',):
        q = pr(n)
        if q: q.inputs['Roughness'].default_value = .45
# ---------- utilidades
def bb(o): p = [o.matrix_world @ V(c) for c in o.bound_box]; return [f(q[i] for q in p) for i in range(3) for f in (min, max)]
def box(n, a, b, m):
    me = bpy.data.meshes.new(n); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.to_mesh(me); bm.free(); me.materials.append(m); o = bpy.data.objects.new(n, me); o.location = (V(a) + V(b)) / 2; o.scale = V(b) - V(a); col.objects.link(o); return o
def luz(p, e, s=1.0, c=(1, .88, .72), t=None, sy=None, spot=0):
    l = bpy.data.lights.new('L', 'SPOT' if spot else 'AREA'); l.energy = e; l.color = c
    if spot: l.spot_size = spot; l.spot_blend = .7; l.shadow_soft_size = .15
    else:
        l.size = s
        if sy: l.shape = 'RECTANGLE'; l.size_y = sy
    o = bpy.data.objects.new('L', l); o.location = p; col.objects.link(o)
    if t: o.rotation_euler = (V(t) - V(p)).to_track_quat('-Z', 'Y').to_euler()
    return o
def texto(s, p, rot, size, m, ali='CENTER', f=None):
    c = bpy.data.curves.new('T', 'FONT'); c.body = s; c.size = size; c.align_x = ali; c.align_y = 'CENTER'; c.font = f or FUENTE; c.materials.append(m); o = bpy.data.objects.new('T', c); o.location = p; o.rotation_euler = rot; col.objects.link(o); return o
def esfera(p, r, m, n='S'):
    me = bpy.data.meshes.new(n); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r); bm.to_mesh(me); bm.free(); me.materials.append(m); o = bpy.data.objects.new(n, me); o.location = p; col.objects.link(o); return o
def linea(a, b, r, m):
    c = bpy.data.curves.new('l', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; s = c.splines.new('POLY'); s.points.add(1); s.points[0].co = (*a, 1); s.points[1].co = (*b, 1); c.materials.append(m); o = bpy.data.objects.new('l', c); col.objects.link(o); return o
def en(o, *t): return any(k in o.get('path', '') for k in t)
def osc(o, attr, i, base, amp, per, fase=0):
    d = o.driver_add(attr, i).driver; d.expression = f'{base:.4f}+{amp:.4f}*sin(frame*{2 * math.pi / per / FPS:.5f}+{fase:.3f})'
def drake(p, rot, h):
    f = os.path.join(AQ, '../../../Assets/_Project/Art/Models/DrakeOriginal/V3/Drake_Holograma_V3.blend')
    with bpy.data.libraries.load(f) as (a, b): b.objects = a.objects
    ms = [o for o in b.objects if o and o.type == 'MESH']; e = bpy.data.objects.new('drake', None); col.objects.link(e)
    for o in ms:
        if len(o.data.polygons) > 15000: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = .25
        col.objects.link(o)
        for s in o.material_slots: s.material = R['holo']
        if o.parent is None: o.parent = e
    e.scale = (h / 1.85,) * 3; e.location = p; e.rotation_euler = (0, 0, rot); osc(e, 'rotation_euler', 2, rot, .22, 7); return e
# ---------- guia
def voz_env(i, n, ini):
    w = wave.open(os.path.join(VOC, i + '.wav')); r = w.getframerate(); import array
    a = array.array('h', w.readframes(w.getnframes())); k = r // FPS; e = [math.sqrt(sum(x * x for x in a[j:j + k:4]) / max(1, len(a[j:j + k:4]))) for j in range(0, len(a), k)]; mx = sorted(e)[int(len(e) * .95)]
    return [min(1, e[f - ini] / mx) if 0 <= f - ini < len(e) else 0 for f in range(n + 1)]
GESTOS = {'reposo': {'R': ((-.20, .10, -1), (.42, -.80, .02)), 'L': ((.20, .10, -1), (-.42, -.80, .02))}, 'izq': {'L': ((.50, -.12, -.85), (.85, -.35, .38))}, 'der': {'R': ((-.50, -.12, -.85), (-.85, -.35, .38))},
          'abrir': {'R': ((-.34, .02, -1), (-.42, -.85, .20)), 'L': ((.34, .02, -1), (.42, -.85, .20))}, 'saludo': {'R': ((-.60, -.12, -.62), (-.28, -.22, 1.0))}}
def pon(A, f, g, cab=(0, 0), tor=0):
    pb = A.pose.bones; dl = {}
    def key(b, D, par):
        R3 = A.data.bones[b].matrix_local.to_3x3(); Pm = dl.get(par, Matrix.Identity(3)); dl[b] = D; q = (R3.inverted() @ Pm.inverted() @ D @ R3).to_quaternion(); pb[b].rotation_mode = 'QUATERNION'
        if pb[b].get('u'): 
            u = Quaternion(pb[b]['u']); q = -q if u.dot(q) < 0 else q
        pb[b]['u'] = tuple(q); pb[b].rotation_quaternion = q; pb[b].keyframe_insert('rotation_quaternion', frame=f)
    T = Matrix.Rotation(tor, 3, 'Y'); key('torso', T, None); key('cabeza', T @ Matrix.Rotation(cab[0], 3, 'Z') @ Matrix.Rotation(cab[1], 3, 'X'), 'torso')
    for s in 'RL':
        a, b = GESTOS[g].get(s, GESTOS['reposo'][s])
        for bn, d, par in (('brazo' + s, a, 'torso'), ('ante' + s, b, 'brazo' + s), ('mano' + s, b, 'ante' + s)):
            r0 = (A.data.bones[bn].tail_local - A.data.bones[bn].head_local).normalized(); key(bn, r0.rotation_difference(V(d).normalized()).to_matrix(), par)
    for s in 'RL':
        for b, par in (('muslo' + s, 'torso'), ('pierna' + s, 'muslo' + s)): key(b, Matrix.Identity(3), par)
def guia(T, n, ini):
    A = P.guide(col); x, y, z = T['guia'][:3]; A.location = (x, y, z); cam = V(T['cam'][0]).lerp(V(T['cam'][1]), .5); base = math.atan2(cam.x - x, -(cam.y - y)) + T.get('giro', 0); A.rotation_euler = (0, 0, base)
    ox, oy = T.get('obj', T['mira'][0][:2]); lado = 'izq' if (ox - x) * math.cos(base) + (oy - y) * math.sin(base) > 0 else 'der'; T['gestos'] = [lado if g == 'ver' else g for g in T['gestos']]
    rg = random.Random(T['id']); mira = -T.get('giro', 0); f = 1; pon(A, 1, T['gestos'][0], (mira, 0), 0); seq = T['gestos']; k = 0
    paso = max(40, n // len(seq))
    for k, g in enumerate(seq):
        a = 1 + k * paso; b = a + 15; lado = {'izq': .30, 'der': -.30}.get(g, 0)
        pon(A, b if k else 1, g, (mira + lado, .02), rg.uniform(-.015, .015)); m = a + int(paso * .55); pon(A, m, g, (mira + lado * .1, -.03), rg.uniform(-.02, .02)); pon(A, a + paso - 4, g, (mira, .015), rg.uniform(-.015, .015))
    env = voz_env(T['id'], n, ini); bo = bpy.data.objects['boca']; s0 = bo.scale.copy(); la = bpy.data.objects['labios']; prev = 0
    for q in range(n):
        v = .45 * prev + .55 * env[q]; prev = v; bo.scale = (s0.x * (1 - .18 * v), s0.y, .0006 + .0100 * v); bo.keyframe_insert('scale', frame=q + 1)
    q = 20
    while q < n:
        for t in 'RL':
            for nm in ('ojo', 'iris', 'pupila', 'brillo'):
                o = bpy.data.objects.get(nm + t)
                if not o: continue
                z0 = o.get('z0') or o.scale.z; o['z0'] = z0
                for df, kf in ((-2, 1), (0, .08), (3, 1)): o.scale.z = z0 * kf; o.keyframe_insert('scale', index=2, frame=q + df)
        q += rg.randint(60, 105)
    h = V((x, y, z + 1.5)); d = (cam - h).normalized(); luz(h + d * 1.5 + V((-d.y, d.x, 0)) * .7 + V((0, 0, .35)), T.get('luzguia', 34), .5, (1, .93, .85), h)
    return A
# ---------- salas
def tab(a, b, m='neg'): return box('Tabique_video', a, b, R[m])
def const(O, S, L, f, r=.022):
    q = [f(*p) for p in S]
    for p, k in zip(q, [1.5 if i in O else 1 for i in range(len(q))]): esfera(p, r * k, R['estrella'])
    for a, b in L: linea(q[a], q[b], .004, R['linea'])
ORION = ([(5.919, 7.4), (5.418, 6.35), (5.679, -1.94), (5.603, -1.2), (5.533, -.3), (5.796, -9.67), (5.242, -8.2), (5.585, 9.93)], [(7, 0), (7, 1), (0, 2), (1, 4), (2, 3), (3, 4), (2, 5), (4, 6)])
CRUZ = ([(12.443, -63.1), (12.795, -59.69), (12.519, -57.11), (12.252, -58.75), (12.356, -60.4)], [(0, 2), (1, 3)])
def sala_galeria():
    for o in list(bpy.data.objects):
        if en(o, 'Holograma holo_drake', 'Holograma holo_guia'): bpy.data.objects.remove(o)
        elif en(o, 'Holograma holo_galeon'): osc(o, 'rotation_euler', 2, o.rotation_euler.z, .5, 11); o.scale = o.scale * 1.25
    drake((11.2, 8.5, -2.53), 0, 1.35)
    for x in (11.2, 12.5, 13.8):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, segments=40, radius1=.30, radius2=.42, depth=1.4); me = bpy.data.meshes.new('haz'); bm.to_mesh(me); bm.free(); me.materials.append(m_haz()); o = bpy.data.objects.new('haz', me); o.location = (x, 8.5, -1.84); col.objects.link(o); luz((x, 7.7, -1.6), 4, .5, (.1, .6, 1.0), (x, 8.9, -2.2))
    o = texto('BAHÍA DE\nCOQUIMBO', (12.5, 8.5, -1.75), (math.pi / 2, 0, 0), .15, R['cian']); osc(o, 'location', 2, -1.75, .02, 4)
    luz((14.2, 5.5, -.95), 28, .5, (1, .9, .75), (14.2, 5.5, -3.3))
    for x in (10.2, 13.0, 16.4): luz((x, 6.9, -.45), 20, 1.0)
    tab((9.45, 12.2, Z1), (18.6, 12.3, -.35))
def sala_astro():
    tab((14.95, .3, Z1), (15.05, 4.75, -.3)); tab((20.62, .3, Z1), (20.72, 4.75, -.3)); tab((15, 4.86, Z1), (20.7, 4.92, -.3)); box('muro_estelar', (15.06, .55, -3.4), (15.08, 4.5, -.45), R['cie']); box('muro_estelar', (20.59, .55, -3.4), (20.61, 4.5, -.45), R['cie'])
    for o in list(bpy.data.objects):
        if en(o, 'Cielo de Elqui/'): bpy.data.objects.remove(o)
    const({0, 6}, *ORION, lambda ra, d: (16.55 + (ra - 5.58) * 15 * .105, .56, -1.72 - d * .075)); const({0, 1}, *CRUZ, lambda ra, d: (19.35 - (ra - 12.5) * 7.5 * .17, .56, -1.62 + (d + 60) * .17))
    texto('ORIÓN', (16.55, .57, -.86), (math.pi / 2, 0, math.pi), .13, R['cian']); texto('CRUZ DEL SUR', (19.35, .57, -.86), (math.pi / 2, 0, math.pi), .13, R['cian'])
    luz((17.8, 2.6, -.5), 24, 2.5, (.50, .60, 1.0)); luz((18.0, 1.6, -.6), 9, .4, (1, .7, .4), (18, .8, -2.4))
    for i in range(12): a = i * math.pi / 6; linea((17.8 + .5 * math.cos(a), 2.6 + .5 * math.sin(a), -3.52), (17.8 + 1.35 * math.cos(a), 2.6 + 1.35 * math.sin(a), -3.52), .006, R['cal'])
    for r in (.5, 1.1, 1.35):
        for i in range(48): a, b = i * math.pi / 24, (i + 1) * math.pi / 24; linea((17.8 + r * math.cos(a), 2.6 + r * math.sin(a), -3.52), (17.8 + r * math.cos(b), 2.6 + r * math.sin(b), -3.52), .007, R['cal'])
def sala_oceano():
    for o in list(bpy.data.objects):
        if o.name.startswith('Cáusticas'): bpy.data.objects.remove(o)
    tab((15.0, .3, Z1), (15.1, 4.75, -.3)); box('proy', (9.83, .5, Z1), (9.86, 4.6, -.75), R['oc']); box('proy', (9.83, 4.66, Z1), (14.98, 4.72, -.75), R['oc']); box('proy', (14.95, .5, Z1), (14.99, 4.7, -.75), R['oc']); box('proy', (9.83, .54, Z1), (14.98, .56, -.75), R['oc'])
    cu = [o for o in bpy.data.objects if en(o, 'Bajo el mar/Pez_') and not o.name.startswith('Cola')]; ct = [o for o in bpy.data.objects if en(o, 'Bajo el mar/Pez_') and o.name.startswith('Cola')]; C = V((12.3, 2.5, 0)); rg = random.Random(4)
    for o in cu:
        mw = o.matrix_world.copy(); c = mw.translation.copy(); near = min(ct, key=lambda q: (q.matrix_world.translation - c).length) if ct else None; mc = near.matrix_world.copy() if near else None
        if near: ct.remove(near)
        r = V((c.x - C.x, c.y - C.y)); k = max(1, r.length / 1.75) ; tail = (mc.translation - c) if near else V((1, 0, 0)); sg = -1 if (r.x * tail.y - r.y * tail.x) > 0 else 1
        e = bpy.data.objects.new('orb', None); col.objects.link(e); e.location = C; nc = V((r.x / k, r.y / k, c.z)); g = rg.uniform(1.2, 1.7); mv = Matrix.Translation(nc) @ Matrix.Scale(g, 4) @ Matrix.Translation(-c)
        o.parent = e; o.matrix_parent_inverse = Matrix.Identity(4); o.matrix_basis = mv @ mw
        if near:
            near.parent = o; near.matrix_parent_inverse = Matrix.Identity(4); near.matrix_basis = mw.inverted() @ mc
        w = sg * rg.uniform(.16, .34) / max(.6, r.length / k / 1.2); d = e.driver_add('rotation_euler', 2).driver; d.expression = f'frame*{w / FPS:.6f}'; osc(e, 'location', 2, 0, .06, rg.uniform(3, 6), rg.uniform(0, 6))
    luz((12.4, 2.4, -.5), 30, 2.6, (.35, .8, 1.0)); luz((13.6, 3.2, -.6), 10, .8, (.7, .9, 1.0))
def sala_maqueta():
    for i, o in enumerate([q for q in bpy.data.objects if en(q, 'Maqueta viva/Bote')]): osc(o, 'location', 0, o.location.x, .16, 14, int(o.get('path').split('Bote ')[1][0]) * 2.0); osc(o, 'location', 2, o.location.z + .004, .004, 2.5, i // 2)
    luz((20.3, 10.4, -.6), 34, .9, (1, .86, .68), (20.3, 10.4, -2.6)); luz((22, 12.6, -.6), 14, 1.2, (.6, .8, 1)); box('proy_mapa', (18.65, 9.385, -3.1), (23.35, 9.40, -.95), R['costa2'])
    for x in (17.8, 20, 22): luz((x, 12.6, -.45), 22, 1)
def sala_bahia():
    box('proy', (26.0, .55, Z1), (26.04, 4.6, -.6), R['costa']); box('proy', (26.05, .54, Z1), (31.3, .56, -.6), R['costa']); box('agua', (26.05, .55, -3.535), (31.5, 5.2, -3.53), R['agua']); tab((31.45, .3, Z1), (31.55, 5, -.3)); tab((26, 5.3, Z1), (31.5, 5.36, -.3)); box('cielo', (26, .5, -.40), (31.5, 5.3, -.38), R['est'])
    drake((26.85, 2.55, -3.02), 1.15, 1.45); rg = random.Random(2); luz((26.95, 2.6, -2.6), 10, .3, (.15, .65, 1.0), (28.2, 3, -3)); luz((27.4, 3.0, -2.2), 12, .3, (1, .62, .25), (27.1, 3.6, -3)); luz((28.6, 2.6, -.6), 22, 2.0, (.45, .6, 1.0))
    for i in range(60):
        me = bpy.data.meshes.get('moneda')
        if not me: me = bpy.data.meshes.new('moneda'); bm = bmesh.new(); bmesh.ops.create_cone(bm, segments=20, radius1=.028, radius2=.028, depth=.006, cap_ends=True); bm.to_mesh(me); bm.free(); me.materials.append(R['oro'])
        o = bpy.data.objects.new('moneda', me); a = rg.uniform(-1.2, 1.3); r = .35 + abs(rg.gauss(0, .38)); o.location = (26.95 + r * math.cos(a), 2.75 + r * math.sin(a), -3.525 + rg.uniform(0, .015)); o.rotation_euler = (rg.uniform(-.2, .2), rg.uniform(-.2, .2), 0); col.objects.link(o)
def sala_barco():
    luz((36.3, 4.5, -.6), 20, 2.0, (.5, .65, 1.0)); l = bpy.data.lights.new('farol', 'POINT'); l.energy = 16; l.color = (1, .6, .25); l.shadow_soft_size = .08; o = bpy.data.objects.new('farol', l); o.location = (36.95, 4.42, -1.65); col.objects.link(o); osc(o, 'location', 1, 4.42, .05, 4)
    for o in bpy.data.objects:
        if o.name in ('Aro', 'Tapa', 'Eje') or o.name.startswith('Rayo'): pass
    ej = V((36.05, 4.5, -2.45)); e = bpy.data.objects.new('timon', None); e.location = ej; col.objects.link(e); osc(e, 'rotation_euler', 0, 0, .45, 6)
    for o in bpy.data.objects:
        if o.name == 'Aro' or o.name.startswith('Rayo'): mw = o.matrix_world.copy(); o.parent = e; o.matrix_parent_inverse = Matrix.Translation(-ej); o.matrix_basis = mw
def sala_agora():
    for o in bpy.data.objects:
        if en(o, 'Sala 2/gradas', 'Sala 2/Luz indirecta'): o.location.y -= 1.30
        elif en(o, 'modern_arm_chair'):
            if not o.parent: o.location.x -= 4.0
        elif en(o, 'modern_coffee_table'):
            if not o.parent: o.location.x -= 5.2
    for x in (10.5, 13.0, 15.8): luz((x, 6.3, 3.1), 75, 1.4, sy=1.4)
def sala_aprende():
    for x in (10.6, 13.2): luz((x, 2.5, 3.1), 85, 1.4)
def sala_cowork():
    for o in list(bpy.data.objects):
        if en(o, 'Alfombra cowork', 'Madera cowork'): bpy.data.objects.remove(o)
        elif en(o, 'Piso 2 · Cowork', 'Macetero cowork', 'Panel acústico cowork', 'Luz indirecta cowork'):
            if o.parent: continue
            if en(o, 'Panel ac'): o.data.materials[0] = bpy.data.materials['Acab_Listones']
            d = 8.22 if en(o, 'Panel ac', 'Luz ind') else 2.1 if en(o, 'Macetero', 'pachira') else 3.35; o.location.y += d
            if d == 3.35: bpy.context.view_layer.update(); o.location.y -= max(0, bb(o)[3] - 13.4)
    texto('COWORK · IDEAS EN COMÚN', (20.3, 13.36, 2.2), (math.pi / 2, 0, 0), .26, m_luz('v_tcow', (1, .95, .85), 2.0)); luz((20.5, 12.2, 3.0), 60, 3, t=(20.5, 13.4, 1.2), sy=.6)
    q = bpy.data.materials.get('Acab_Acustico'); box('alfombra', (16.6, 9.45, .0), (22.9, 13.3, .012), q)
    for x in (17.0, 20.0, 23.0): luz((x, 10.6, 3.1), 85, 1.5)
def sala_juegos():
    for x in (28, 31.4, 34.8): luz((x, 2.6, 3.7), 60, 1.3, (.85, .82, 1.0))
    luz((29, .9, 1.4), 12, 1.5, (.5, .3, 1.0), (30, 3.5, 1.2)); luz((33.6, .9, 1.4), 12, 1.5, (.2, .6, 1.0), (33, 3.5, 1.2))
def sala_rv():
    for x in (28, 31, 34): luz((x, 9.8, 3.7), 80, 1.4)
def sala_taller():
    for x in (40.8, 43.8, 46.8): luz((x, 2.6, 3.7), 85, 1.3)
def entorno(fuera=False):
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND')
    if not fuera:
        bg.inputs[0].default_value = (.62, .74, .88, 1); lp = nt.nodes.new('ShaderNodeLightPath'); m = nt.nodes.new('ShaderNodeMapRange'); nt.links.new(lp.outputs['Is Camera Ray'], m.inputs[0]); k = T_.get('mundo', .02); m.inputs[3].default_value = k; m.inputs[4].default_value = T_.get('fondo', 1.15 if k > .2 else k); nt.links.new(m.outputs[0], bg.inputs[1]); return
    tc = nt.nodes.new('ShaderNodeTexCoord'); x = nt.nodes.new('ShaderNodeSeparateXYZ'); r = nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(tc.outputs['Generated'], x.inputs[0]); nt.links.new(x.outputs[2], r.inputs[0]); nt.links.new(r.outputs[0], bg.inputs[0]); e = r.color_ramp.elements
    e[0].position, e[0].color = 0, (.95, .48, .24, 1); e[1].position, e[1].color = .55, (.03, .08, .22, 1); z = e.new(.14); z.color = (.42, .34, .42, 1); bg.inputs[1].default_value = T_.get('mundo', .6)
ETQ1 = [('Galería holográfica', 13, 7.6), ('Cielo de Elqui', 17.8, 2.4), ('Bajo el mar', 12.1, 2.4), ('Maqueta viva', 20.6, 11), ('Bahía pirata', 28.6, 2.6), ('Navega en barco', 36.3, 4.6)]
ETQ2 = [('Ágora', 13, 6.4), ('Innovación y aprendizaje', 12, 2.2), ('Cowork', 20, 11), ('Videojuegos', 31.5, 2.6), ('Realidad virtual', 31, 10), ('Taller de creación', 44, 2.6)]
def corte(p):
    fuera = []
    for o in list(bpy.data.objects):
        if o.type != 'MESH' or 'Edif' not in o.get('path', '') and not o.name.startswith('Ifc'): 
            if o.type == 'MESH' and p == 1 and bb(o)[4] > -1.0: fuera.append(o)
            continue
        b = bb(o)
        if (p == 1 and (b[5] > .05 or b[4] > -1.05)) or (p == 2 and (b[4] > 2.9 or b[5] > 4.5)): fuera.append(o)
    bpy.data.batch_remove(fuera)
    m = m_luz('v_etq', (1, 1, 1), 1.6); f = m_liso('v_etqf', (.004, .05, .06), .6, 0, .3); z = Z1 + 3.1 if p == 1 else 3.9
    for s, x, y in (ETQ1 if p == 1 else ETQ2):
        o = texto(s, (x, y, z), (0, 0, 0), .85, m); c = o.constraints.new('COPY_ROTATION'); c.target = sc.camera; linea((x, y, z - .45), (x, y, z - 1.9), .02, f); bpy.context.view_layer.update(); d = o.dimensions
        q = box('placa', (-d.x / 2 - .35, -.60, -.05), (d.x / 2 + .35, .60, -.03), f); q.parent = o
def sala_corte1():
    for q in ('galeria', 'astro', 'oceano', 'maqueta', 'bahia', 'barco'): globals()['sala_' + q]()
    corte(1); poblar(1)
    for x in range(5, 48, 7): luz((x, 6.8, 3.5), 150, 5, (.6, .75, 1.0))
def sala_corte2():
    for q in ('agora', 'aprende', 'cowork', 'juegos', 'rv', 'taller'): globals()['sala_' + q]()
    corte(2); poblar(2)
    l = bpy.data.lights.new('sol', 'SUN'); l.energy = 2.0; l.angle = .1; l.color = (1, .9, .76); o = bpy.data.objects.new('sol', l); o.rotation_euler = (.6, .35, 0); col.objects.link(o)
def poblar(p):
    L = [g for t in TOMAS if '02' <= t['id'][:2] <= '07' and p == 1 or '09' <= t['id'][:2] <= '14' and p == 2 for g in t['gente']]; gente(L)
def sala_fachada():
    for y in (2.5, 6, 9.5, 12):
        for z, e in ((-1.6, 90), (2.2, 260)):
            l = bpy.data.lights.new('int', 'POINT'); l.energy = e; l.color = (1, .70, .38); l.shadow_soft_size = .5; o = bpy.data.objects.new('int', l); o.location = (47.2, y, z); col.objects.link(o)
    texto('CENTRO DE INNOVACIÓN', (49.86, 6.9, 4.05), (math.pi / 2, 0, math.pi / 2), 1.0, m_luz('v_letrero', (1, .93, .8), 3.2), f=bpy.data.fonts.load('C:/Windows/Fonts/segoeuib.ttf')); luz((56, 2, 4), 500, 3, (1, .85, .7), (49.8, 7, 0))
    box('vereda', (49.8, -40, -3.80), (90, 60, -3.73), m_liso('v_calle', (.045, .048, .055), .35)); box('terreno', (-60, -40, -4.4), (49.8, 60, -3.95), m_liso('v_ter', (.05, .05, .05), .9))
def sala_aldunate():
    import fachada; fachada.construir(globals())
# ---------- programa
def gente(L):
    for i, g in enumerate(L):
        (x, y, z), (tx, ty), pose, fem, pelo, ropa, h = g; rt = P.person(f'v{i}', (x, y, z), math.atan2(tx - x, -(ty - y)), pose, fem, pelo, ropa, [(.03, .045, .09), (.05, .05, .055), (.16, .12, .08), (.02, .03, .05)][i % 4], (i * 7 + 1) % 4, (i * 5) % 4, h, col); r = rt; visor(r) if i in T_.get('visor', ()) else None
        osc(r, 'rotation_euler', 2, r.rotation_euler.z, .05, 5 + i % 3, i * 1.7); osc(r, 'rotation_euler', 1, 0, .010, 3.4 + i % 4 * .5, i)
def visor(r):
    for a, b, m in (((-.092, -.175, 1.592), (.092, -.075, 1.700), m_liso('v_visor', (.75, .76, .78), .35)), ((-.080, -.180, 1.602), (.080, -.174, 1.690), m_liso('v_lente', (.01, .012, .02), .1)), ((-.108, -.085, 1.630), (.108, .135, 1.660), R['neg'])):
        o = box('visor', a, b, m); o.parent = r; bv = o.modifiers.new('b', 'BEVEL'); bv.width = .02; bv.segments = 3
def textos(T):
    m = m_liso('v_texto', (.9, .92, .92), .5, 0, .8)
    for t in json.loads(sc.get('textos', '[]')):
        s = t['text']; x, y, z = t['pos'][0], -t['pos'][2], t['pos'][1]
        if any(k in s for k in ('Plaza Melg', 'Bahía pirata', 'Astronomía', 'Océano', 'Navegación', 'COWORK')): continue
        s = s.replace('EXPLORADORES DEL PACÍFICO', 'EXPLORADORES DEL PACÍFICO'); n = V((t['fwd'][0], -t['fwd'][2], t['fwd'][1])); n = -n; n.z = 0
        if n.length < .1: continue
        texto(s, V((x, y, z)) + n.normalized() * .012, (math.pi / 2, 0, math.atan2(n.x, -n.y)), t['size'] * T.get('ktxt', 1.0), m)
def montar(T):
    global T_, FUENTE; T_ = T; n = duracion(T['id']); ini = 10
    FUENTE = bpy.data.fonts.load('C:/Windows/Fonts/segoeui.ttf')
    reg = T.get('reg')
    if reg:
        fuera = []
        for o in list(bpy.data.objects):
            if o.type != 'MESH': continue
            b = bb(o)
            if b[1] < reg[0] or b[0] > reg[1] or b[3] < reg[2] or b[2] > reg[3] or b[5] < reg[4] or b[4] > reg[5]: fuera.append(o)
        bpy.data.batch_remove(fuera)
    mats(); R['costa2'] = m_mar('v_costa2', -2.0, (22.6, 9.4), 1.0)
    c = bpy.data.cameras.new('cam'); c.lens = T.get('lente', 20); c.clip_start = .05; c.clip_end = 400; cam = bpy.data.objects.new('cam', c); col.objects.link(cam); sc.camera = cam; ant = None
    for i in range(0, n + 12, 12):
        k = min(1, i / n); k = k * .8 + .2 * (k * k * (3 - 2 * k)); p = V(T['cam'][0]).lerp(V(T['cam'][1]), k); t = V(T['mira'][0]).lerp(V(T['mira'][-1]), k); cam.location = p; e = (t - p).to_track_quat('-Z', 'Y').to_euler('XYZ', ant) if ant else (t - p).to_track_quat('-Z', 'Y').to_euler(); ant = e.copy(); cam.rotation_euler = e
        cam.keyframe_insert('location', frame=i + 1); cam.keyframe_insert('rotation_euler', frame=i + 1)
    entorno(T.get('fuera', False)); globals()['sala_' + T['sala']]()
    if not T.get('fuera'): textos(T)
    gente(T.get('gente', []))
    if T.get('guia'): guia(T, n, ini)
    sc.frame_start, sc.frame_end = 1, n; sc.render.fps = FPS; sc.render.resolution_x, sc.render.resolution_y = W, W * 9 // 16; sc.render.engine = 'BLENDER_EEVEE_NEXT'; ev = sc.eevee; ev.taa_render_samples = SPP; ev.use_raytracing = T.get('rt', False); ev.use_fast_gi = True; ev.ray_tracing_options.resolution_scale = '2'; ev.shadow_ray_count = 1; ev.shadow_step_count = 4
    ev.use_shadow_jitter_viewport = False; sc.render.use_persistent_data = True; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = T.get('exp', 0); sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 94; sc.render.use_motion_blur = False
    return n
def duracion(i):
    w = wave.open(os.path.join(VOC, i + '.wav')); return int(math.ceil((w.getnframes() / w.getframerate() + 10 / FPS + .75) * FPS))
if __name__ == '__main__':
    base = bpy.data.filepath
    for k, i in enumerate(CUALES.split(',')):
        if k: bpy.ops.wm.open_mainfile(filepath=base); sc = bpy.context.scene; col = sc.collection; P._m.clear(); P._c.clear(); R.clear()
        T = next(t for t in TOMAS if t['id'] == i); t0 = time.time()
        try: n = montar(T)
        except Exception: import traceback; traceback.print_exc(); print('FALLO', i, flush=True); continue
        t1 = time.time()
        if MODO == 'foto':
            sc.frame_set(int(n * .45)); sc.render.filepath = f'{OUT}/{i}.jpg'; bpy.ops.render.render(write_still=True)
        else:
            os.makedirs(f'{OUT}/{i}', exist_ok=True)
            for f in range(1, n + 1):
                fp = f'{OUT}/{i}/{f:04d}.jpg'
                if os.path.exists(fp) and os.path.getsize(fp) > 5000: continue
                sc.frame_set(f); sc.render.filepath = fp; bpy.ops.render.render(write_still=True)
        print('TOMA', i, 'cuadros', n, 'montaje', round(t1 - t0, 1), 'render', round(time.time() - t1, 1), flush=True)
