"""Importa a Blender la escena Centro_IFC exportada de Unity (scene.json + meshes.bin).
Uso: blender -b --factory-startup --python importar.py -- CARPETA_EXPORT SALIDA.blend
Ejes: Blender = (x, -z, y) de Unity, que equivale a (IFC X + 24,85; IFC Y + 6,52; IFC Z): la orientacion real del IFC.
(La escena de Unity esta en espejo respecto del IFC.)"""
import bpy, bmesh, json, sys, os, math
import numpy as np
from mathutils import Matrix
src, out = sys.argv[sys.argv.index('--') + 1:][:2]
d = json.load(open(os.path.join(src, 'scene.json'), encoding='utf8'))
raw = open(os.path.join(src, 'meshes.bin'), 'rb').read()
bpy.ops.wm.read_factory_settings(use_empty=True)
imgs = {}
def image(p, data=False):
    if p not in imgs:
        imgs[p] = bpy.data.images.load(p) if os.path.exists(p) else None
        if imgs[p] and data: imgs[p].colorspace_settings.name = 'Non-Color'
    return imgs[p]
mats = []
for m in d['mats']:
    b = bpy.data.materials.new(m['name']); b.use_nodes = True
    nt = b.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    c = [((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in m['base'][:3]]
    p.inputs['Base Color'].default_value = (*c, 1); p.inputs['Roughness'].default_value = max(.12, 1 - m['smooth']); p.inputs['Metallic'].default_value = m['metal']
    def tex(e, data=False):
        im = image(e['path'], data)
        if im is None: return None
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = im
        u = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (e['sx'], e['sy'], 1)
        nt.links.new(u.outputs['UV'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], t.inputs['Vector']); return t
    if m['map']:
        t = tex(m['map'])
        if t:
            mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1
            mix.inputs[7].default_value = (*c, 1); nt.links.new(t.outputs['Color'], mix.inputs[6]); nt.links.new(mix.outputs[2], p.inputs['Base Color'])
            if m['clip']: nt.links.new(t.outputs['Alpha'], p.inputs['Alpha'])
            if m['shader'].endswith('Unlit'):
                nt.links.new(mix.outputs[2], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = .5
    if m['bump']:
        t = tex(m['bump'], True)
        if t: nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(t.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], p.inputs['Normal'])
    e = m['emis']
    if max(e[:3]) > 0: p.inputs['Emission Color'].default_value = (*e[:3], 1); p.inputs['Emission Strength'].default_value = 1
    b['shader'] = m['shader']; mats.append(b)
cache = {}
def mesh(i, mids):
    key = (i, tuple(mids))
    if key in cache: return cache[key]
    e = d['meshes'][i]; n = e['nv']; o = e['off']
    v = np.frombuffer(raw, '<f4', n * 3, o).reshape(-1, 3); uv = np.frombuffer(raw, '<f4', n * 2, o + n * 12).reshape(-1, 2)
    ix = np.frombuffer(raw, '<i4', sum(e['subs']), o + n * 20).reshape(-1, 3)
    mi = np.concatenate([np.full(s // 3, k) for k, s in enumerate(e['subs'])])
    me = bpy.data.meshes.new(e['name']); me.from_pydata(v.tolist(), [], ix.tolist())
    me.uv_layers.new(name='UV').data.foreach_set('uv', uv[ix.ravel()].ravel())
    me.polygons.foreach_set('material_index', np.minimum(mi, max(0, len(mids) - 1)).astype(int))
    for k in mids: me.materials.append(mats[k] if k >= 0 else None)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(me); bm.free()
    me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(38)); cache[key] = me; return me
S = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
cols = {}
for o in d['objs']:
    parts = o['path'].split('/'); g = parts[1] if parts[0] == 'Distribucion_por_pisos' else parts[0]
    if g not in cols: cols[g] = bpy.data.collections.new(g); bpy.context.scene.collection.children.link(cols[g])
    ob = bpy.data.objects.new(parts[-1], mesh(o['mesh'], o['mats'])); ob.matrix_world = S @ Matrix([o['m'][k:k + 4] for k in (0, 4, 8, 12)])
    ob['path'] = o['path']; ob.hide_render = ob.hide_viewport = not o['on']; cols[g].objects.link(ob)
bpy.context.scene['textos'] = json.dumps(d['texts'], ensure_ascii=False); bpy.context.scene['luces'] = json.dumps(d['lights'], ensure_ascii=False)
bpy.ops.wm.save_as_mainfile(filepath=out)
print('COLECCIONES', {k: len(c.objects) for k, c in cols.items()})
