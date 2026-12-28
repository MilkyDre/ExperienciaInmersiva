"""Fachada art déco de calle Aldunate sobre el edificio del IFC (x = 0, y 0..13,8, vereda en z = -0,8), según el render exterior entregado.
Los vanos son los del IFC; molduras, pendones, letrero, vecinos y mobiliario urbano se agregan aquí."""
import bpy, bmesh, math, os, random
from mathutils import Vector as V
IMG = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fachada_img')
def construir(v):
    box, luz, liso, NT, linea, esfera, bb = (v[k] for k in ('box', 'luz', 'm_liso', 'NT', 'linea', 'esfera', 'bb')); col = v['col']
    def estuco(n, c, k=.06):
        a = NT(n); p, _ = a.pos(); q = a.noise(p, 1.3, None, 6)[0]; b = a.n('BsdfPrincipled'); a.put(b.inputs['Base Color'], a.mix(q, tuple(x * (1 - 2 * k) for x in c), tuple(min(1, x * (1 + k)) for x in c))); b.inputs['Roughness'].default_value = .85; a.t.links.new(b.outputs[0], a.out.inputs[0]); return a.m
    crema, celeste, rosa = estuco('f_crema', (.68, .60, .48)), estuco('f_celeste', (.15, .44, .60)), estuco('f_rosa', (.52, .41, .36)); blanco = liso('f_blanco', (.74, .72, .67), .7); zoc = estuco('f_zocalo', (.22, .54, .72))
    madera, azul, hierro = liso('f_madera', (.50, .33, .20), .6), liso('f_azul', (.012, .10, .22), .4, .3), liso('f_hierro', (.018, .02, .022), .5, .4); verde = liso('f_verde', (.03, .09, .07), .4, .3); porton = liso('f_porton', (.17, .16, .16), .7); zinc = liso('f_zinc', (.09, .075, .06), .35, .8)
    acera, asfalto, solera = estuco('f_acera', (.36, .33, .30), .12), estuco('f_asfalto', (.075, .075, .08), .18), liso('f_solera', (.62, .42, .06), .8); a = NT('f_vidrio'); b = a.n('BsdfPrincipled'); a.put(b.inputs['Base Color'], (.03, .05, .07)); b.inputs['Roughness'].default_value = .06; a.t.links.new(b.outputs[0], a.out.inputs[0]); vidrio = a.m
    # materiales del edificio, solo en esta toma
    for o in bpy.data.objects:
        if o.type != 'MESH' or not o.name.startswith('Ifc'): continue
        c = bb(o)
        if 'Railing' in o.name and c[1] < .5:
            for s in o.material_slots: s.material = azul
        elif 'Wall' in o.name and c[0] < .05:
            for s in o.material_slots: s.material = crema
        elif 'Slab' in o.name and c[1] < .02:
            for s in o.material_slots: s.material = acera
        elif 'Door' in o.name and c[0] < .2:
            for s in o.material_slots: s.material = madera
    # ---- muro: remates, pilastras acanaladas y aguja
    box('cornisa', (-.10, 0, 8.45), (.30, 13.8, 8.72), crema); box('remate_izq', (-.12, 11.95, 8.45), (.30, 13.8, 9.0), crema)
    for y in (11.75, 9.40, 7.06, 4.62):
        for w, d, h in ((.98, .07, 8.86), (.62, .14, 8.95), (.26, .20, 9.02)): box('pilastra', (-d, y - w / 2, 4.62), (.05, y + w / 2, h), crema)
    box('borde_der', (-.10, 0, 4.72), (.05, .42, 9.0), crema); box('borde_der2', (-.16, 0, 4.72), (.05, .2, 9.12), crema)
    for w, d, h in ((1.30, .08, 9.0), (1.02, .15, 9.35), (.70, .22, 9.7), (.36, .28, 10.05), (.14, .33, 10.4)): box('aguja', (-d, 2.36 - w / 2, 4.85), (.30, 2.36 + w / 2, h), crema)
    for k in range(9):
        z = 5.35 + k * .42
        for s in (-1, 1):
            o = box('espiga', (-.36, -.22, -.035), (-.20, .22, .035), crema); o.location = (-.25, 2.36 + s * .20, z); o.rotation_euler.x = s * .75
    # ---- ventanas altas y bajas
    def ventana(y0, y1, z0, z1, marco=madera, n=2, x=-.02):
        box('vid', (x + .10, y0, z0), (x + .12, y1, z1), vidrio)
        for a, b2 in (((y0, z0), (y0 + .07, z1)), ((y1 - .07, z0), (y1, z1)), ((y0, z0), (y1, z0 + .07)), ((y0, z1 - .07), (y1, z1)), ((y0, z1 - (z1 - z0) * .27), (y1, z1 - (z1 - z0) * .27 + .06))): box('marco', (x - .03, *a), (x + .09, *b2), marco)
        for k in range(1, n): c = y0 + (y1 - y0) * k / n; box('marco', (x - .03, c - .035, z0), (x + .09, c + .035, z1), marco)
        c = z0 + (z1 - z0) * .36; box('marco', (x, y0, c), (x + .09, y1, c + .035), marco); box('alfeizar', (x - .12, y0 - .08, z0 - .10), (x + .10, y1 + .08, z0), crema)
    for y0, y1 in ((12.31, 13.11), (10.08, 11.18), (7.7, 8.8), (5.33, 6.43), (3.1, 3.9), (.82, 1.62)): ventana(y0, y1, 4.77, 6.6)
    for y0, y1 in ((9.9, 11.5), (7.5, 9.1), (5.03, 6.63)):
        ventana(y0, y1, .17, 2.3, blanco, 3, .03); ventana(y0, y1, 2.37, 3.0, blanco, 3, .03)
    for k in range(9): linea((-.06, 12.2 + k * .131, -.75), (-.06, 12.2 + k * .131, 2.2), .013, blanco)
    # ---- balcón
    box('balcon_losa', (-.75, 11.98, 4.28), (0, 13.45, 4.46), crema); box('balcon_alero', (-.70, 11.98, 6.95), (0, 13.45, 7.10), crema); box('alero2', (-.45, 12.15, 6.80), (0, 13.28, 6.95), crema)
    box('balcon_f', (-.75, 11.98, 4.46), (-.68, 13.45, 5.42), crema); [box('balcon_l', (-.75, y, 4.46), (0, y + .07, 5.42), crema) for y in (11.98, 13.38)]; box('balcon_p', (-.80, 11.93, 5.42), (0, 13.50, 5.50), crema)
    for k in range(11): box('acan', (-.785, 12.06 + k * .125, 4.55), (-.74, 12.13 + k * .125, 5.36), crema); box('persiana', (-.05, 12.0 + k * .13, 7.5), (.02, 12.07 + k * .13, 7.95), blanco)
    # ---- zócalo celeste
    box('zocalo', (-.05, 4.30, -.42), (.02, 12.08, .10), zoc)
    for y0, y1 in ((4.30, 4.95), (6.45, 7.30), (8.95, 9.50), (11.14, 12.08)): box('zocalo', (-.05, y0, -.95), (.02, y1, -.42), zoc)
    box('zoc_d', (-.05, 13.36, -.95), (.02, 13.8, .10), zoc); box('murete', (-1.30, 2.45, -1.0), (-1.16, 11.25, -.55), zoc)
    for k in range(6): y = 2.5 + k * 1.745; box('poste', (-1.27, y - .05, -.8), (-1.17, y + .05, .22), azul); esfera((-1.22, y, .28), .075, azul)
    # ---- acceso: ochavas, marquesina, letrero y focos
    for y0, s in ((.30, 1), (4.27, -1)):
        me = bpy.data.meshes.new('ochava'); bm = bmesh.new(); P = [(y0, 2.62), (y0 + s * .75, 2.62), (y0, 1.65)]; f = [bm.verts.new((-.03, *p)) for p in P]; g = [bm.verts.new((.30, *p)) for p in P]; bm.faces.new(f); bm.faces.new(g); [bm.faces.new((f[i], f[(i + 1) % 3], g[(i + 1) % 3], g[i])) for i in range(3)]; bm.to_mesh(me); bm.free(); me.materials.append(crema); col.objects.link(bpy.data.objects.new('ochava', me))
    box('dintel', (-.02, .28, 2.55), (.30, 4.30, 3.7), crema); box('marquesina', (-.75, .02, 2.50), (0, 4.62, 2.66), blanco); box('marquesina2', (-.62, .10, 2.40), (0, 4.54, 2.50), crema)
    def cartel(n, y0, y1, z0, z1, x, onda=0):
        a = NT('f_' + n); t = a.n('TexImage'); t.image = bpy.data.images.load(f'{IMG}/{n}.png'); b = a.n('BsdfPrincipled'); a.put(b.inputs['Base Color'], t.outputs[0]); a.put(b.inputs['Emission Color'], t.outputs[0]); b.inputs['Emission Strength'].default_value = .12; b.inputs['Roughness'].default_value = .7; a.t.links.new(b.outputs[0], a.out.inputs[0])
        N = 24; me = bpy.data.meshes.new(n); vs, fs = [], []
        for k in range(N + 1):
            z = z0 + (z1 - z0) * k / N; q = x - onda * math.sin(k / N * math.pi * 2.2) * (1 - k / N); vs += [(q, y1, z), (q, y0, z)]
        fs = [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(N)]; me.from_pydata(vs, [], fs); uv = me.uv_layers.new()
        for l in me.loops: i = l.vertex_index; uv.data[l.index].uv = (i % 2, (i // 2) / N)
        me.materials.append(a.m); o = bpy.data.objects.new(n, me); col.objects.link(o); return o
    box('letrero_caja', (-.30, .08, 2.72), (-.02, 4.52, 4.70), liso('f_let', (.004, .045, .055), .5)); cartel('letrero', .10, 4.50, 2.74, 4.68, -.305)
    for k, y in enumerate((3.9, 2.3, .75)):
        linea((-.02, y, 4.95), (-.35, y, 5.22), .022, hierro); linea((-.35, y, 5.22), (-.72, y, 5.10), .022, hierro); linea((-.72, y, 5.10), (-.74, y, 4.95), .022, hierro)
        me = bpy.data.meshes.new('campana'); bm = bmesh.new(); bmesh.ops.create_cone(bm, segments=24, radius1=.24, radius2=.06, depth=.22); bm.to_mesh(me); bm.free(); me.materials.append(zinc); o = bpy.data.objects.new('campana', me); o.location = (-.74, y, 4.88); col.objects.link(o)
    for n, y in (('pendon_1', 10.70), ('pendon_2', 8.30), ('pendon_3', 5.83)):
        cartel(n, y - .69, y + .69, .28, 4.66, -.20, .035); linea((-.21, y - .74, 4.67), (-.21, y + .74, 4.67), .022, hierro); linea((-.21, y - .72, .27), (-.21, y + .72, .27), .018, hierro)
        for s in (-1, 1): linea((-.21, y + s * .66, 4.67), (-.02, y + s * .74, 4.85), .008, hierro)
    # reja del vano izquierdo y hoja azul abierta
    for k in range(13): linea((-.02, 2.42 + k * .15, -.78), (-.02, 2.42 + k * .15, 2.5), .012, hierro)
    for z in (-.1, .75, 1.6, 2.35): linea((-.02, 2.42, z), (-.02, 4.22, z), .012, hierro)
    box('hoja', (-.72, .30, -.78), (.02, .345, 1.55), azul)
    # interior del acceso, cálido y legible desde la calle
    for y, z, e in ((1.2, 2.2, 45), (3.3, 2.2, 45), (6, 3.0, 60), (10.5, 3.0, 60)): luz((2.2, y, z), e, 1.0, (1, .90, .74), (2.2, y, 0))
    # ---- vecinos
    box('vec_der', (0, -7.4, -1.0), (6, -.04, 7.6), celeste); box('v_base', (-.06, -7.45, -1.0), (0, -.04, .25), zoc)
    for x, z0, z1 in ((-.35, 7.5, 7.75), (-.55, 7.75, 7.95), (-.12, 6.7, 6.85)): box('v_corn', (x, -7.6, z0), (6, .0, z1), blanco)
    for k in range(9): box('mensula', (-.30, -7.2 + k * .85, 7.1), (0, -7.0 + k * .85, 7.5), blanco)
    box('v_m1', (-.10, -4.0, 4.05), (0, -1.95, 6.55), blanco); ventana(-3.68, -2.27, 4.35, 6.2, madera, 2, -.22); box('v_m2', (-.12, -5.2, .05), (0, -1.2, 3.25), blanco); ventana(-4.85, -1.55, .35, 2.95, madera, 4, -.24); box('v_fr', (-.22, -5.35, 3.2), (0, -1.05, 3.42), blanco); box('v_fr2', (-.14, -4.4, 3.42), (0, -2.0, 3.72), blanco); box('v_fr3', (-.12, -3.8, 3.72), (0, -2.6, 3.95), blanco)
    for k in range(19): linea((-.31, -4.8 + k * .18, .38), (-.31, -4.8 + k * .18, 2.92), .013, blanco)
    for z in (.5, 1.4, 2.0, 2.8): linea((-.31, -4.85, z), (-.31, -1.55, z), .013, blanco)
    box('vec_izq', (0, 13.84, -1.0), (6, 21.5, 6.6), rosa); box('vi_c', (-.10, 13.84, 6.45), (6, 21.5, 6.7), blanco); box('vi_c2', (-.08, 13.84, 2.55), (0, 21.5, 2.75), blanco); ventana(14.6, 17.6, 3.6, 5.3, hierro, 6, -.12)
    box('porton', (-.05, 14.3, -1.0), (0, 18.2, 2.4), porton); [linea((-.08, 14.4 + k * .2, -.9), (-.08, 14.4 + k * .2, 2.35), .02, hierro) for k in range(19)]; box('lejos_i', (1.5, 21.5, -1), (8, 34, 5.4), crema); box('lejos_d', (1.5, -22, -1), (8, -7.6, 6.2), rosa)
    # ---- calle
    box('acera_i', (-2.5, 19.4, -1.2), (0, 60, -.80), acera); box('acera_d', (-2.5, -50, -1.2), (0, -5.4, -.80), acera); box('solera', (-2.66, -50, -1.1), (-2.5, 60, -.81), solera); box('calle', (-60, -50, -1.2), (-2.66, 60, -.97), asfalto); box('base', (-60, -60, -4.4), (60, 80, -3.9), asfalto)
    for k in range(34): box('junta', (-2.5, -16 + k * 1.2, -.80), (-1.3 if 1.5 < -16 + k * 1.2 < 11.4 else 0, -15.985 + k * 1.2, -.796), porton)
    box('farol_p', (-1.95, 7.02, -.8), (-1.75, 7.22, -.35), verde); linea((-1.85, 7.12, -.4), (-1.85, 7.12, 2.55), .05, verde); box('farol', (-1.99, 6.98, 2.6), (-1.71, 7.26, 3.05), liso('f_farol', (.75, .74, .66), .3)); box('farol_t', (-2.05, 6.92, 3.05), (-1.65, 7.32, 3.14), verde); esfera((-1.85, 7.12, 3.2), .08, verde)
    rg = random.Random(4); hoja = liso('f_hoja', (.07, .17, .035), .7); hoja2 = liso('f_hoja2', (.13, .25, .05), .7); maceta = liso('f_maceta', (.42, .39, .35), .85)
    for x, y, e in ((-1.75, 12.1, 1.0), (-1.55, 13.0, .85), (-1.5, -.65, 1.0), (-1.4, -6.6, .9)):
        me = bpy.data.meshes.new('maceta'); bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=28, radius1=.19 * e, radius2=.27 * e, depth=.55 * e); bm.to_mesh(me); bm.free(); me.materials.append(maceta); o = bpy.data.objects.new('maceta', me); o.location = (x, y, -.8 + .275 * e); col.objects.link(o)
        fs, vs = [], []
        for k in range(260):
            t = rg.uniform(0, 6.283); r = rg.uniform(0, .42) * e; h = rg.uniform(0, .85) * e; r *= 1 - .45 * abs(h / e - .4); c = V((x + r * math.cos(t), y + r * math.sin(t), -.8 + .55 * e + h)); d = V((rg.uniform(-1, 1), rg.uniform(-1, 1), rg.uniform(-.2, 1))).normalized() * .10 * e; q = d.cross(V((rg.random(), rg.random(), .3))).normalized() * .035 * e; n = len(vs); vs += [c - d, c + q, c + d, c - q]; fs.append((n, n + 1, n + 2, n + 3))
        me = bpy.data.meshes.new('follaje'); me.from_pydata([tuple(p) for p in vs], [], fs); me.materials.append(hoja); me.materials.append(hoja2); [setattr(p, 'material_index', i % 2) for i, p in enumerate(me.polygons)]; col.objects.link(bpy.data.objects.new('follaje', me))
    # ---- luz de día y cielo con nubes
    l = bpy.data.lights.new('sol', 'SUN'); l.energy = 3.2; l.angle = .02; l.color = (1, .94, .84); o = bpy.data.objects.new('sol', l); o.rotation_euler = V((.62, -.38, -.70)).to_track_quat('-Z', 'Y').to_euler(); col.objects.link(o)
    w = bpy.data.worlds.new('dia'); v['sc'].world = w; w.use_nodes = True; nt = w.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND'); N = lambda k: nt.nodes.new('ShaderNode' + k)
    tc = N('TexCoord'); sx = N('SeparateXYZ'); nt.links.new(tc.outputs['Generated'], sx.inputs[0]); r = N('ValToRGB'); nt.links.new(sx.outputs[2], r.inputs[0]); e = r.color_ramp.elements; e[0].position, e[0].color = 0, (.55, .72, .90, 1); e[1].position, e[1].color = .6, (.05, .19, .52, 1)
    mp = N('Mapping'); mp.inputs['Scale'].default_value = (1.2, 1.6, 6); nt.links.new(tc.outputs['Generated'], mp.inputs[0]); no = N('TexNoise'); no.inputs['Scale'].default_value = 2.2; no.inputs['Detail'].default_value = 8; no.inputs['Roughness'].default_value = .62; nt.links.new(mp.outputs[0], no.inputs['Vector'])
    mr = N('MapRange'); mr.interpolation_type = 'SMOOTHSTEP'; mr.inputs[1].default_value = .50; mr.inputs[2].default_value = .74; mr.inputs[4].default_value = .85; nt.links.new(no.outputs[0], mr.inputs[0]); mx = N('Mix'); mx.data_type = 'RGBA'; q = [i for i in mx.inputs if i.type == 'RGBA']; nt.links.new(mr.outputs[0], mx.inputs[0]); nt.links.new(r.outputs[0], q[0]); q[1].default_value = (1, 1, 1, 1); nt.links.new(next(o for o in mx.outputs if o.type == 'RGBA'), bg.inputs[0]); bg.inputs[1].default_value = .95
