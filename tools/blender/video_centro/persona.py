"""Personas estilizadas para el video: prendas organicas (union de volumenes + remallado). Miran hacia -Y, pies en z=0."""
import bpy, bmesh, math, random
from mathutils import Vector as V, Matrix
_m = {}
def mat(name, col=None, rough=.6, objcol=False, emis=0):
    if name in _m: return _m[name]
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    p.inputs['Roughness'].default_value = rough
    if objcol: i = nt.nodes.new('ShaderNodeObjectInfo'); nt.links.new(i.outputs['Color'], p.inputs['Base Color'])
    else: p.inputs['Base Color'].default_value = (*col, 1)
    if emis: p.inputs['Emission Color'].default_value = (*col, 1); p.inputs['Emission Strength'].default_value = emis
    _m[name] = m; return m
HS, HP = 1.20, V((0, .01, 1.47))   # cabeza algo mayor: estilo ilustrado
def hd(q):
    f = lambda c: tuple(HP + (V(c) - HP) * HS)
    return ('e', f(q[1]), tuple(x * HS for x in q[2]), *q[3:]) if q[0] == 'e' else ('c', f(q[1]), f(q[2]), q[3] * HS, q[4] * HS, *q[5:])
def blob(name, parts, vox=.012, smooth=6):
    """parts: ('c',p0,p1,r0,r1[,aplastado_y]) capsula conica | ('e',centro,radios[,rot_x]) elipsoide"""
    bm = bmesh.new()
    def ball(c, r, rx=0):
        r = (r,) * 3 if not hasattr(r, '__len__') else r
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1, matrix=Matrix.Translation(V(c)) @ Matrix.Rotation(rx, 4, 'X') @ Matrix.Diagonal((*r, 1)))
    for q in parts:
        if q[0] == 'e': ball(q[1], q[2], q[3] if len(q) > 3 else 0)
        else:
            a, b = V(q[1]), V(q[2]); f = q[5] if len(q) > 5 else 1; n = max(3, int((a - b).length / (min(q[3], q[4]) * .45)))
            for i in range(n + 1):
                t = i / n; r = q[3] + (q[4] - q[3]) * t; ball(a.lerp(b, t), (r, r * f, r))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    r = o.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = vox
    s = o.modifiers.new('s', 'SMOOTH'); s.factor = .5; s.iterations = smooth
    dg = bpy.context.evaluated_depsgraph_get(); out = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); out.name = name
    bpy.data.objects.remove(o); bpy.data.meshes.remove(me); out.shade_smooth(); return out
POSES = {
 'pie': dict(), 'tomar': dict(d=((-.23, .0, 1.13), (-.09, -.27, 1.08)), i=((.23, .0, 1.13), (.09, -.27, 1.08))),
 'senalar': dict(d=((-.27, -.20, 1.36), (-.33, -.42, 1.55))), 'tocar': dict(d=((-.24, -.14, 1.17), (-.14, -.42, 1.24))),
 'caminar': dict(piernas=(((-.09, -.10, .50), (-.09, -.22, .09)), ((.09, .02, .50), (.09, .27, .15))), d=((-.24, .10, 1.14), (-.23, .10, .90)), i=((.24, -.06, 1.14), (.22, -.22, .97))),
 'sentado': dict(sentado=1, d=((-.22, -.05, 1.12), (-.10, -.32, 1.02)), i=((.22, -.05, 1.12), (.10, -.32, 1.02))),
 'sentado2': dict(sentado=1, d=((-.22, -.02, 1.12), (-.03, -.24, 1.0)), i=((.22, -.02, 1.12), (.06, -.27, 1.0))),
 'teclado': dict(sentado=1, d=((-.23, -.08, 1.14), (-.12, -.38, 1.13)), i=((.23, -.08, 1.14), (.12, -.38, 1.13))),
 'teclado0': dict(d=((-.23, -.08, 1.14), (-.12, -.38, 1.13)), i=((.23, -.08, 1.14), (.12, -.38, 1.13))),
}
def joints(pose):
    P = POSES[pose]; J = dict(hR=V((-.085, 0, .92)), hL=V((.085, 0, .92)), kR=V((-.09, -.015, .50)), kL=V((.09, -.015, .50)), aR=V((-.095, .01, .09)), aL=V((.095, .01, .09)),
        sR=V((-.150, .008, 1.375)), sL=V((.150, .008, 1.375)), eR=V((-.225, .03, 1.13)), eL=V((.225, .03, 1.13)), wR=V((-.235, -.05, .89)), wL=V((.235, -.05, .89)))
    if 'd' in P: J['eR'], J['wR'] = V(P['d'][0]), V(P['d'][1])
    if 'i' in P: J['eL'], J['wL'] = V(P['i'][0]), V(P['i'][1])
    if 'piernas' in P: (J['kR'], J['aR']), (J['kL'], J['aL']) = [tuple(V(x) for x in q) for q in P['piernas']]
    dz = 0
    if P.get('sentado'):
        dz = -.40
        for k in ('sR', 'sL', 'eR', 'eL', 'wR', 'wL', 'hR', 'hL'): J[k] = J[k] + V((0, 0, dz))
        J.update(kR=V((-.10, -.43, .52)), kL=V((.10, -.43, .52)), aR=V((-.10, -.40, .09)), aL=V((.10, -.44, .09)))
    return J, dz
_c = {}
def garments(pose, fem, hair, detail=1.0):
    k = (pose, fem, hair, detail)
    if k in _c: return _c[k]
    J, dz = joints(pose); z = lambda x, y, h: (x, y, h + dz); G = {}
    w = 1 if fem else 1.1
    torso = [('c', z(0, .005, 1.36), z(0, 0, 1.18), .098 * w, .092 * w, .82), ('c', z(-.07 * w, .005, 1.35), z(.07 * w, .005, 1.35), .088, .088, .88),
             ('c', z(-.035, 0, 1.18), z(.035, 0, 1.18), .085, .085, .9), ('c', z(-.05, 0, 1.08), z(.05, 0, 1.08), .078 * w, .078 * w, 1), ('c', z(-.055, .005, .96), z(.055, .005, .96), .092, .092, .98)]
    torso += [('e', z(0, -.012, 1.27), (.125 * w, .092, .13)), ('e', z(0, 0, 1.12), (.118 * w, .088, .16))]
    for s in 'RL': torso += [('c', J['s' + s], J['e' + s], .047, .040), ('c', J['e' + s], J['w' + s].lerp(J['e' + s], .08), .040, .034)]
    G['torso'] = blob('torso', torso, .012 * detail, 12)
    legs = [('c', z(-.06, .012, .93), z(.06, .012, .93), .098, .098, .98)]
    for s in 'RL': legs += [('c', J['h' + s], J['k' + s], .086, .060), ('c', J['k' + s], J['a' + s], .060, .046)]
    G['piernas'] = blob('piernas', legs, .013 * detail)
    G['zapatos'] = blob('zapatos', [q for s in 'RL' for q in (('c', J['a' + s] + V((0, .025, -.045)), J['a' + s] + V((0, -.12, -.055)), .040, .034, 1.0),)], .010 * detail, 3)
    K = lambda *q: hd(q)
    off = lambda q: q if not dz else (q[0], *[(c[0], c[1], c[2] + dz) if hasattr(c, '__len__') and i < (1 if q[0] == 'e' else 2) else c for i, c in enumerate(q[1:])])
    skin = [K('e', (0, .004, 1.622), (.075, .088, .094)), K('e', (0, -.026, 1.572), (.058 if fem else .064, .058, .060)), K('e', (0, -.050, 1.530), (.026, .024, .020)),
            K('e', (0, -.090, 1.585), (.0095, .012, .0090)), K('e', (-.075, .012, 1.598), (.010, .017, .024)), K('e', (.075, .012, 1.598), (.010, .017, .024)), ('c', (0, .018, 1.56), (0, .010, 1.41), .040 if fem else .050, .046)]
    skin = [off(q) for q in skin]
    G['piel'] = blob('piel', skin, .0062 * detail, 3)
    hands = []
    for s in 'RL':
        d = (J['w' + s] - J['e' + s]).normalized(); a = J['w' + s]; hands += [('c', a - d * .03, a + d * .02, .024, .026), ('c', a + d * .02, a + d * .085, .030, .021, .75), ('c', a + d * .085, a + d * .135, .019, .011, .75)]
        side = V((0, -1, 0)).cross(d); side = side.normalized() if side.length > .1 else V((1, 0, 0)); side = side if (side.x > 0) == (s == 'R') else -side
        hands.append(('c', a + d * .02 + side * .015, a + d * .07 + side * .04, .012, .009))
    G['manos'] = blob('manos', hands, .007 * detail, 3)
    hz = [K('e', (0, .024, 1.645), (.087, .089, .093))]
    if hair == 'corto': hz += [K('c', (-.040, -.040, 1.706), (.045, -.046, 1.704), .022, .024)]
    else:
        hz += [K('c', (.012, -.050, 1.709), (-.070, -.034, 1.655), .017, .015), K('c', (.012, -.050, 1.709), (.072, -.034, 1.655), .017, .015)]
        if hair == 'largo': hz += [K('c', (-.074, .010, 1.655), (-.082, .012, 1.50), .024, .026), K('c', (.074, .010, 1.655), (.082, .012, 1.50), .024, .026), K('c', (-.082, .012, 1.50), (-.070, .030, 1.41), .026, .016), K('c', (.082, .012, 1.50), (.070, .030, 1.41), .026, .016), K('c', (-.03, .060, 1.62), (-.045, .075, 1.42), .060, .034), K('c', (.03, .060, 1.62), (.045, .075, 1.42), .060, .034)]
        if hair == 'mono': hz += [K('e', (0, .125, 1.675), (.045, .042, .045))]
        if hair == 'cola': hz += [K('c', (0, .105, 1.66), (0, .150, 1.45), .034, .018)]
    G['pelo'] = blob('pelo', [off(q) for q in hz], .0075 * detail, 7)
    _c[k] = G; return G
def face(parent_fn, dz, brow):
    """ojos, cejas y sonrisa; devuelve los objetos por nombre"""
    out = {}
    def ell(n, c, r, m, rot=(0, 0, 0)):
        me = bpy.data.meshes.new(n); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1); bm.to_mesh(me); bm.free(); me.shade_smooth(); me.materials.append(m)
        o = bpy.data.objects.new(n, me); c = HP + (V(c) - HP) * HS; o.location = (c.x, c.y, c.z + dz); o.scale = [x * HS for x in r]; o.rotation_euler = rot; parent_fn(o); out[n] = o
    def arc(n, pts, r, m):
        me = bpy.data.meshes.new(n); bm = bmesh.new()
        for c, k in pts: bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r * HS * k, matrix=Matrix.Translation((V(c) - HP) * HS + HP + V((0, 0, dz))))
        bm.to_mesh(me); bm.free(); me.shade_smooth(); me.materials.append(m); o = bpy.data.objects.new(n, me); parent_fn(o); out[n] = o
    for s in (-1, 1):
        t = 'RL'[s > 0]; e = (s * .0315, -.0700, 1.6165)
        ell('ojo' + t, e, (.0170, .0130, .0140), mat('p_ojo', (.82, .82, .80), .2)); ell('iris' + t, (s * .0305, -.0800, 1.6165), (.0100, .0048, .0110), mat('p_iris', (.055, .022, .010), .2)); ell('pupila' + t, (s * .0303, -.0832, 1.6165), (.0052, .0026, .0060), mat('p_pupila', (.004, .003, .003), .1))
        ell('brillo' + t, (s * .0303 - .0035, -.0852, 1.6210), (.0020, .0012, .0022), mat('p_brillo', (1, 1, 1), .1, emis=1))
        arc('pestana' + t, [((s * (.0315 + .0185 * u), -.0800 + .012 * u * u + .004 * max(u, 0), 1.6165 + .0140 * math.sqrt(max(0, 1 - .92 * u * u)) - .001), 1) for u in [i / 9 - 1 for i in range(19)]], .0018, mat('p_pestana', (.012, .008, .006), .6))
        arc('ceja' + t, [((s * (.0315 + .020 * u), -.0820 + .010 * u * u + .006 * max(u, 0), 1.6460 + .004 * (1 - u * u) - .0015 * u), 1.15 - .35 * abs(u)) for u in [i / 9 - 1 for i in range(19)]], .0023, brow)
    arc('labios', [((.0225 * u, -.0855 + .012 * u * u, 1.5510 + .0078 * u * u), 1.1 - .45 * abs(u)) for u in [i / 10 - 1 for i in range(21)]], .0031, mat('p_labio', (.45, .12, .11), .4))
    return out
SKIN = [(.62, .36, .24), (.50, .27, .17), (.70, .44, .32), (.40, .21, .13)]
HAIR = [(.02, .012, .008), (.045, .022, .012), (.10, .05, .025), (.012, .01, .01)]
def person(name, loc, rot, pose='pie', fem=True, hair='largo', shirt=(.2, .3, .4), pants=(.03, .045, .09), skin=0, hc=0, h=1.66, col=None, shoes=(.05, .045, .04), detail=1.35):
    G = garments(pose, fem, hair, detail); J, dz = joints(pose); link = (col or bpy.context.scene.collection).objects.link
    root = bpy.data.objects.new(name, None); link(root); root.location = loc; root.rotation_euler = (0, 0, rot); root.scale = (h / 1.74,) * 3
    for k, me in G.items():
        o = bpy.data.objects.new(f'{name}_{k}', me); link(o); o.parent = root
        c = dict(torso=shirt, piernas=pants, zapatos=shoes, piel=SKIN[skin], manos=SKIN[skin], pelo=HAIR[hc])[k]; o.color = (*c, 1)
        if not me.materials: me.materials.append(mat('p_tela', rough=.85, objcol=True) if k in ('torso', 'piernas') else mat('p_piel', rough=.5, objcol=True) if k in ('piel', 'manos') else mat('p_pelo', rough=.45, objcol=True))
    def par(o): link(o); o.parent = root
    face(par, dz, mat('p_ceja', (.02, .012, .008), .7)); return root
BONES = [('torso', 'pelvis', 'cuello', None), ('cabeza', 'cuello', 'coronilla', 'torso')] + [(n + s, a + s, b + s, p + (s if p != 'torso' else '')) for s in 'RL' for n, a, b, p in (('brazo', 's', 'e', 'torso'), ('ante', 'e', 'w', 'brazo'), ('mano', 'w', 'f', 'ante'), ('muslo', 'h', 'k', 'torso'), ('pierna', 'k', 'a', 'muslo'))]
def guide(col, h=1.70):
    """La guia: misma construccion con esqueleto, blazer turquesa y credencial."""
    G = garments('pie', True, 'largo', .85); J, _ = joints('pie'); J.update(pelvis=V((0, 0, .93)), cuello=V((0, .01, 1.47)), coronilla=V((0, 0, 1.75)))
    for s in 'RL': J['f' + s] = J['w' + s] + (J['w' + s] - J['e' + s]).normalized() * .13
    ar = bpy.data.armatures.new('Guia'); A = bpy.data.objects.new('GUIA', ar); col.objects.link(A); A.scale = (h / 1.74,) * 3
    bpy.context.view_layer.objects.active = A; bpy.ops.object.mode_set(mode='EDIT')
    for n, a, b, p in BONES:
        e = ar.edit_bones.new(n); e.head, e.tail = J[a], J[b]; e.roll = 0
        if p: e.parent = ar.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    allow = dict(piel=['cabeza', 'torso'], pelo=['cabeza'], manos=['anteR', 'manoR', 'anteL', 'manoL'], zapatos=['piernaR', 'piernaL'], piernas=['torso', 'musloR', 'musloL', 'piernaR', 'piernaL'], torso=['torso', 'brazoR', 'brazoL', 'anteR', 'anteL'])
    seg = {n: (J[a], J[b]) for n, a, b, p in BONES}
    def bind(o, names):
        gs = {n: o.vertex_groups.new(name=n) for n in names}
        for v in o.data.vertices:
            ws = {}
            for n in names:
                a, b = seg[n]; t = max(0, min(1, (v.co - a).dot(b - a) / (b - a).length_squared)); d = (v.co - a.lerp(b, t)).length
                if n == 'torso': d = max(.004, d - .075)
                if (n[-1] == 'R' and v.co.x > .02 or n[-1] == 'L' and v.co.x < -.02) and n not in ('torso',): d += .3
                if o.name == 'guia_torso' and n != 'torso' and abs(v.co.x) < (.150 if v.co.z < 1.16 else .118): d += .3   # la chaqueta no sigue al antebrazo
                ws[n] = 1 / max(d, .004) ** 4
            t = sum(ws.values())
            for n, w in ws.items():
                if w / t > .01: gs[n].add([v.index], w / t, 'REPLACE')
        m = o.modifiers.new('A', 'ARMATURE'); m.object = A; o.parent = A
    C = dict(torso=(.015, .22, .25), piernas=(.018, .022, .035), zapatos=(.02, .018, .018), piel=SKIN[0], manos=SKIN[0], pelo=(.030, .014, .008))
    for k, me in G.items():
        me = me.copy(); o = bpy.data.objects.new('guia_' + k, me); col.objects.link(o); o.color = (*C[k], 1); me.materials.clear()
        me.materials.append(mat('p_tela', rough=.85, objcol=True) if k in ('torso', 'piernas') else mat('p_piel', rough=.5, objcol=True) if k in ('piel', 'manos') else mat('p_pelo', rough=.45, objcol=True)); bind(o, allow[k])
    def tobone(o, bone):
        if o.name not in col.objects: col.objects.link(o)
        bpy.context.view_layer.update(); mw = o.matrix_basis.copy(); o.parent = A; o.parent_type = 'BONE'; o.parent_bone = bone
        b = ar.bones[bone]; o.matrix_parent_inverse = (b.matrix_local @ Matrix.Translation((0, b.length, 0))).inverted(); o.matrix_basis = mw
    face(lambda o: tobone(o, 'cabeza'), 0, mat('p_ceja', (.02, .012, .008), .7))
    bt = bpy.data.objects['guia_torso']; at = bt.data.attributes.new('reposo', 'FLOAT_VECTOR', 'POINT')
    for v in bt.data.vertices: at.data[v.index].vector = v.co
    m = bpy.data.materials.new('guia_blazer'); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; p = next(n for n in N if n.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = .85
    A0 = N.new('ShaderNodeAttribute'); A0.attribute_name = 'reposo'; X = N.new('ShaderNodeSeparateXYZ'); L.new(A0.outputs['Vector'], X.inputs[0]); x, y, zz = X.outputs
    def M(op, a, b=0, c=0):
        n = N.new('ShaderNodeMath'); n.operation = op
        for i, q in enumerate((a, b, c)):
            if isinstance(q, (int, float)): n.inputs[i].default_value = q
            else: L.new(q, n.inputs[i])
        return n.outputs[0]
    ax = M('ABSOLUTE', x); front = M('LESS_THAN', y, -.01); t = M('DIVIDE', M('SUBTRACT', zz, 1.12), .30); w = M('MULTIPLY', t, .052); up = M('GREATER_THAN', t, 0)
    blusa = M('MULTIPLY', M('MULTIPLY', M('LESS_THAN', ax, w), front), up)
    lap = M('MULTIPLY', M('MULTIPLY', M('LESS_THAN', ax, M('ADD', w, M('MULTIPLY', M('SINE', M('MULTIPLY', M('MINIMUM', M('MULTIPLY', t, 1.25), 1), 2.6)), .030))), front), up)
    cor = M('MULTIPLY', M('MULTIPLY', M('LESS_THAN', M('ABSOLUTE', M('SUBTRACT', ax, M('MULTIPLY', M('SUBTRACT', zz, 1.115), .19))), .0042), front), M('GREATER_THAN', zz, 1.115))
    cie = M('MULTIPLY', M('MULTIPLY', M('LESS_THAN', ax, .0014), front), M('LESS_THAN', t, 0))
    col_ = None
    def mix(f, a, b):
        n = N.new('ShaderNodeMix'); n.data_type = 'RGBA'; L.new(f, n.inputs[0]); i = [q for q in n.inputs if q.type == 'RGBA']
        for s_, q in zip(i, (a, b)):
            if isinstance(q, tuple): s_.default_value = (*q, 1)
            else: L.new(q, s_)
        return next(q for q in n.outputs if q.type == 'RGBA')
    k = mix(lap, C['torso'], (.008, .115, .135)); k = mix(cie, k, (.004, .05, .06)); k = mix(blusa, k, (.72, .70, .66)); k = mix(cor, k, (.85, .33, .03)); L.new(k, p.inputs['Base Color'])
    bt.data.materials.clear(); bt.data.materials.append(m)
    me = bpy.data.meshes.new('credencial'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.to_mesh(me); bm.free(); me.materials.append(mat('p_blusa', (.75, .74, .70), .6))
    c = bpy.data.objects.new('credencial', me); c.location = (0, -.112, 1.078); c.scale = (.055, .004, .075); tobone(c, 'torso')
    bpy.ops.mesh.primitive_uv_sphere_add(radius=1); bo = bpy.context.object; bo.name = 'boca'; [cc.objects.unlink(bo) for cc in list(bo.users_collection)]
    bo.data.materials.append(mat('p_boca', (.10, .015, .015), .5)); q = HP + (V((0, -.0842, 1.5500)) - HP) * HS; bo.location = q; bo.scale = (.0135 * HS, .0030 * HS, .0006); tobone(bo, 'cabeza'); return A
