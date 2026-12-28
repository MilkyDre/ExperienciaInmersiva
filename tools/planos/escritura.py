"""Editor de escenas de Unity (YAML) sin abrir el editor: quitar, mover y agregar objetos cuidando todas las referencias."""
import re, os, copy, numpy as np
import escena as E
Z = '{fileID: 0}'
CAB = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
def n(v):
    s = repr(round(float(v), 7)); return s[:-2] if s.endswith('.0') else ('0' if s == '-0' else s)
def v3(p): return '{x: %s, y: %s, z: %s}' % tuple(n(a) for a in p)
def q4(q): return '{x: %s, y: %s, z: %s, w: %s}' % tuple(n(a) for a in q)
def qyaw(d): a = np.radians(d) / 2; return np.array([0, np.sin(a), 0, np.cos(a)])
def qmul(a, b):
    x, y, z, w = a; X, Y, Z_, W = b
    return np.array([w * X + x * W + y * Z_ - z * Y, w * Y - x * Z_ + y * W + z * X, w * Z_ + x * Y - y * X + z * W, w * W - x * X - y * Y - z * Z_])
def yq(s): return '"%s"' % ''.join(c if ord(c) < 127 and c not in '"\\' else ('\\x%02X' % ord(c) if ord(c) < 256 else '\\u%04X' % ord(c)) if c != '\n' else '\\n' for c in s) if any(ord(c) > 126 or c in ':"\\#\n\'{}[]' for c in s) else s

class Escena:
    def __init__(s, base, plantillas=()):
        s.pre, s.bl = E.blocks(base); s.orden = list(s.bl); s.sig = 1900000001; s.G = E.guids(); s.quitados = set(); s.nuevos = []; s.molde = {}
        s.raices_borradas = set()
        for k, p in enumerate((base,) + tuple(plantillas)):
            bl = s.bl if k == 0 else E.blocks(p)[1]
            for b in bl.values():
                if b['cls'] == 1001:
                    src = s.G.get(E.guid(E.field(b['body'], 'm_SourcePrefab')))
                    if src: s.molde.setdefault(os.path.basename(src).split('.fbx')[0].split('.prefab')[0], b['body'])
        s._hijos()
    def _hijos(s):
        s.goT, s.comp = {}, {}
        for i, b in s.bl.items():
            if b['stripped']: continue
            if b['cls'] == 4: s.goT[E.fid(E.field(b['body'], 'm_GameObject'))] = i
            g = re.search(r'^  m_GameObject: \{fileID: (-?\d+)\}', b['body'], re.M)
            if g: s.comp.setdefault(int(g.group(1)), []).append(i)
    def nid(s):
        while s.sig in s.bl: s.sig += 1
        s.sig += 1; return s.sig - 1
    def agrega(s, cls, body, i=None, stripped=False):
        i = i or s.nid(); s.bl[i] = dict(cls=cls, id=i, stripped=stripped, body=body); s.orden.append(i); return i
    # ---- jerarquia
    def hijos(s, t):
        """ids de los Transform hijos y de las PrefabInstance colgadas de t"""
        T = [i for i, b in s.bl.items() if b['cls'] == 4 and not b['stripped'] and E.fid(E.field(b['body'], 'm_Father')) == t]
        P = [i for i, b in s.bl.items() if b['cls'] == 1001 and E.fid(E.field(b['body'], 'm_TransformParent')) == t]
        return T, P
    def quita_prefab(s, pi):
        str_ = [i for i, b in s.bl.items() if b['stripped'] and E.fid(E.field(b['body'], 'm_PrefabInstance')) == pi]
        for i in str_:
            for j in list(s.comp.get(i, [])): s._x(j)
            if s.bl.get(i, {}).get('cls') == 4:
                T, P = s.hijos(i)
                for a in T: s.quita(a)
                for a in P: s.quita_prefab(a)
            s._x(i)
        s._x(pi)
    def _x(s, i):
        if i in s.bl: del s.bl[i]; s.quitados.add(i)
    def quita(s, t):
        T, P = s.hijos(t)
        for a in T: s.quita(a)
        for a in P: s.quita_prefab(a)
        g = E.fid(E.field(s.bl[t]['body'], 'm_GameObject'))
        for c in list(s.comp.get(g, [])): s._x(c)
        s._x(t); s._x(g)
    def vacia(s, t):
        T, P = s.hijos(t)
        for a in T: s.quita(a)
        for a in P: s.quita_prefab(a)
    # ---- cambios
    def pon(s, i, campo, valor):
        b = s.bl[i]; nuevo, k = re.subn(r'^(\s*)' + re.escape(campo) + r': .*$', lambda m: f'{m.group(1)}{campo}: {valor}', b['body'], count=1, flags=re.M); assert k, (i, campo); b['body'] = nuevo
    def pos(s, t): return E.vec(E.field(s.bl[t]['body'], 'm_LocalPosition'))
    def corre(s, t, dx=0, dt=0, dy=0): s.pon(t, 'm_LocalPosition', v3(s.pos(t) + np.array([dx, dy, -dt])))
    def coloca(s, t, x=None, y=None, pt=None, yaw=None, esc=None):
        p = s.pos(t)
        if x is not None: p[0] = x
        if y is not None: p[1] = y
        if pt is not None: p[2] = -pt
        s.pon(t, 'm_LocalPosition', v3(p))
        if yaw is not None: s.pon(t, 'm_LocalRotation', q4(qyaw(yaw)))
        if esc is not None: s.pon(t, 'm_LocalScale', v3(esc))
    def corre_prefab(s, pi, dx=0, dt=0, dy=0):
        b = s.bl[pi]
        for a, d in (('x', dx), ('y', dy), ('z', -dt)):
            b['body'] = re.sub(r'(propertyPath: m_LocalPosition\.' + a + r'\n\s+value: )(.*)', lambda m: m.group(1) + n(float(m.group(2)) + d), b['body'], count=1)
    # ---- altas
    def _go(s, nombre, comps, act=1, estatico=0):
        g = s.nid(); ids = [s.nid() for _ in comps]
        s.agrega(1, 'GameObject:\n' + CAB + '  serializedVersion: 6\n  m_Component:\n' + ''.join('  - component: {fileID: %d}\n' % i for i in ids) + f'  m_Layer: 0\n  m_Name: {yq(nombre)}\n  m_TagString: Untagged\n  m_Icon: {Z}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: {estatico}\n  m_IsActive: {act}\n', g)
        for i, (c, f) in zip(ids, comps): s.agrega(c, f(g), i)
        return g, ids
    def _tr(s, p, q, e, padre):
        return (4, lambda g: 'Transform:\n' + CAB + '  m_GameObject: {fileID: %d}\n  serializedVersion: 2\n  m_LocalRotation: %s\n  m_LocalPosition: %s\n  m_LocalScale: %s\n  m_ConstrainProportionsScale: 0\n  m_Children: []\n  m_Father: {fileID: %d}\n  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}\n' % (g, q4(q), v3(p), v3(e), padre))
    def grupo(s, nombre, padre=0): return s._go(nombre, [s._tr((0, 0, 0), (0, 0, 0, 1), (1, 1, 1), padre)])[1][0]
    def _mf(s, ref): return (33, lambda g: 'MeshFilter:\n' + CAB + '  m_GameObject: {fileID: %d}\n  m_Mesh: %s\n' % (g, ref))
    def _mr(s, mats, sombras=1):
        ref = s.bl_mr
        def f(g):
            b = re.sub(r'm_GameObject: .*', 'm_GameObject: {fileID: %d}' % g, ref, count=1); b = re.sub(r'm_CastShadows: \d', f'm_CastShadows: {sombras}', b)
            return re.sub(r'  m_Materials:\n(?:  - .*\n)+', '  m_Materials:\n' + ''.join('  - {fileID: 2100000, guid: %s, type: 2}\n' % m for m in mats), b)
        return (23, f)
    @property
    def bl_mr(s):
        if not hasattr(s, '_mrb'): s._mrb = E.blocks(E.ROOT + '/Assets/_Project/Scenes/Centro_Tour.unity')[1][1299893271]['body']
        return s._mrb
    def _bc(s, tam=(1, 1, 1), c=(0, 0, 0)):
        return (65, lambda g: 'BoxCollider:\n' + CAB + '  m_GameObject: {fileID: %d}\n  m_Material: %s\n  m_IncludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n  m_ExcludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n  m_LayerOverridePriority: 0\n  m_IsTrigger: 0\n  m_ProvidesContacts: 0\n  m_Enabled: 1\n  serializedVersion: 3\n  m_Size: %s\n  m_Center: %s\n' % (g, Z, v3(tam), v3(c)))
    def mat(s, nombre):
        if not hasattr(s, '_m'): s._m = {os.path.basename(p)[:-4]: g for g, p in s.G.items() if p.endswith('.mat')}
        return s._m[nombre]
    def caja(s, nombre, x0, x1, y0, y1, t0, t1, mat, padre, choca=True, sombras=1):
        c = [s._tr(((x0 + x1) / 2, (y0 + y1) / 2, -(t0 + t1) / 2), (0, 0, 0, 1), (x1 - x0, y1 - y0, t1 - t0), padre), s._mf('{fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}'), s._mr([s.mat(mat)], sombras)]
        return s._go(nombre, c + ([s._bc()] if choca else []))[1][0]
    def malla(s, nombre, ref, mat, padre, p=(0, 0, 0), sombras=1): return s._go(nombre, [s._tr(p, (0, 0, 0, 1), (1, 1, 1), padre), s._mf(ref), s._mr([s.mat(m) for m in ([mat] if isinstance(mat, str) else mat)], sombras)])[1][0]
    def choque(s, nombre, x0, x1, y0, y1, t0, t1, padre): return s._go(nombre, [s._tr(((x0 + x1) / 2, (y0 + y1) / 2, -(t0 + t1) / 2), (0, 0, 0, 1), (1, 1, 1), padre), s._bc((x1 - x0, y1 - y0, t1 - t0))])[1][0]
    def rotulo(s, texto, x, y, t, yaw, padre, alto=.03, color=(158, 238, 255)):
        o = E.blocks(E.ROOT + '/Assets/_Project/Scenes/Centro_Tour.unity')[1]; mr, tm = o[231724374]['body'], o[231724373]['body']; g0 = lambda b: lambda g: re.sub(r'm_GameObject: .*', 'm_GameObject: {fileID: %d}' % g, b, count=1)
        tm = re.sub(r'm_Text: .*', lambda m: 'm_Text: ' + yq(texto), tm); tm = re.sub(r'm_CharacterSize: .*', 'm_CharacterSize: ' + n(alto), tm); tm = re.sub(r'rgba: .*', 'rgba: %d' % (0xff000000 | color[2] << 16 | color[1] << 8 | color[0]), tm)
        return s._go(texto.replace('\n', ' '), [s._tr((x, y, -t), qyaw(yaw), (1, 1, 1), padre), (23, g0(mr)), (102, g0(tm))])[1][0]
    def luz(s, nombre, x, y, t, color, inten, alcance, padre):
        o = E.blocks(E.ROOT + '/Assets/_Project/Scenes/Centro_Tour.unity')[1]; l, a = o[142639948]['body'], o[142639949]['body']; g0 = lambda b: lambda g: re.sub(r'm_GameObject: .*', 'm_GameObject: {fileID: %d}' % g, b, count=1)
        l = re.sub(r'm_Color: .*', 'm_Color: {r: %s, g: %s, b: %s, a: 1}' % tuple(n(c) for c in color), l); l = re.sub(r'm_Intensity: .*', 'm_Intensity: ' + n(inten), l, count=1); l = re.sub(r'm_Range: .*', 'm_Range: ' + n(alcance), l, count=1)
        g, ids = s._go(nombre, [s._tr((x, y, -t), (0, 0, 0, 1), (1, 1, 1), padre), (108, g0(l)), (114, g0(a))]); return ids[1]
    def modelo(s, clave, x, y, t, yaw, padre, esc=1, mats=None, nombre=None):
        """Copia del prefab/modelo 'clave' con los materiales que ya usa en el proyecto."""
        b = s.molde[clave]; src = s.G[E.guid(E.field(b, 'm_SourcePrefab'))]
        root = next(m.group(1) for m in re.finditer(r'- target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n\s+propertyPath: m_LocalPosition\.x', b))
        if src.lower().endswith('.fbx'):
            ns, tops = E.model_nodes(src); base = ns[tops[0]]['local'] if len(tops) == 1 else np.eye(4); _, q0, s0 = E.decomp(base)
        else:
            rb = E.blocks(src)[1][int(root)]['body']; q0, s0 = E.vec(E.field(rb, 'm_LocalRotation')), E.vec(E.field(rb, 'm_LocalScale'))
        q = qmul(qyaw(yaw), q0); g = E.guid(E.field(b, 'm_SourcePrefab'))
        mods = re.findall(r'    - target: .*\n(?:      .*\n)+', b); keep = []
        for m in mods:
            pp = re.search(r"propertyPath: '?(.*?)'?\n", m).group(1); tg = re.search(r'fileID: (-?\d+)', m).group(1)
            if pp.startswith('m_ProbeAnchor') or pp.startswith('m_ConnectedAnchor'): continue
            if tg == root and pp.startswith(('m_LocalPosition', 'm_LocalRotation', 'm_LocalScale', 'm_LocalEuler', 'm_RootOrder')): continue
            if pp == 'm_Name': m = re.sub(r'value: .*', lambda _: 'value: ' + yq(nombre or clave), m)
            mm = re.match(r'm_Materials\.Array\.data\[(\d+)\]', pp)
            if mm and mats and int(mm.group(1)) in mats: m = re.sub(r'objectReference: .*', 'objectReference: {fileID: 2100000, guid: %s, type: 2}' % s.mat(mats[int(mm.group(1))]), m)
            if 'objectReference: {fileID: 0}' not in m and 'guid' not in m.split('objectReference')[1]: continue   # apunta a algo de otra escena
            keep.append(m)
        def mod(p, val): return '    - target: {fileID: %s, guid: %s, type: 3}\n      propertyPath: %s\n      value: %s\n      objectReference: {fileID: 0}\n' % (root, g, p, n(val))
        T = ''.join(mod('m_LocalPosition.' + a, c) for a, c in zip('xyz', (x_ for x_ in (x, y, -t)))) + ''.join(mod('m_LocalRotation.' + a, c) for a, c in zip('wxyz', (q[3], q[0], q[1], q[2]))) + ''.join(mod('m_LocalEulerAnglesHint.' + a, 0) for a in 'xyz')
        if esc != 1 or not np.allclose(s0, 1): T += ''.join(mod('m_LocalScale.' + a, c * (esc if np.isscalar(esc) else esc[k])) for k, (a, c) in enumerate(zip('xyz', s0)))
        rem = re.search(r'    m_RemovedComponents:.*?(?=    m_RemovedGameObjects)', b, re.S).group(0)
        body = 'PrefabInstance:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Modification:\n    serializedVersion: 3\n    m_TransformParent: {fileID: %d}\n    m_Modifications:\n%s%s%s    m_RemovedGameObjects: []\n    m_AddedGameObjects: []\n    m_AddedComponents: []\n  m_SourcePrefab: {fileID: 100100000, guid: %s, type: 3}\n' % (padre, T, ''.join(keep), rem, g)
        pi = s.agrega(1001, body)
        s.agrega(4, 'Transform:\n  m_CorrespondingSourceObject: {fileID: %s, guid: %s, type: 3}\n  m_PrefabInstance: {fileID: %d}\n  m_PrefabAsset: {fileID: 0}\n' % (root, g, pi), stripped=True)
        return pi
    # ---- cierre
    def guarda(s, ruta):
        # referencias a objetos quitados: las entradas de listas se eliminan, los campos sueltos quedan en 0
        if s.quitados:
            pat = re.compile(r'\{fileID: (-?\d+)\}')
            for b in s.bl.values():
                if not any(int(m) in s.quitados for m in pat.findall(b['body'])): continue
                b['body'] = '\n'.join(('' if False else l) for l in b['body'].split('\n') if not (re.match(r'^\s*- (?:component: )?\{fileID: (-?\d+)\}$', l) and int(pat.search(l).group(1)) in s.quitados))
                b['body'] = pat.sub(lambda m: '{fileID: 0}' if int(m.group(1)) in s.quitados else m.group(0), b['body'])
                b['body'] = re.sub(r'^(\s*)(\w+):\n(?=\s*\w+: |\Z)', lambda m: m.group(0) if m.group(2) not in ('lights', 'lower', 'upper', 'm_Children') else f'{m.group(1)}{m.group(2)}: []\n', b['body'], flags=re.M)
        # m_Children se rehace desde m_Father para que nunca discrepe
        orden_prev, hij = {}, {}
        for i, b in s.bl.items():
            if b['cls'] == 4 and not b['stripped']: orden_prev[i] = [int(x) for x in re.findall(r'^  - \{fileID: (-?\d+)\}', b['body'], re.M)]; hij.setdefault(E.fid(E.field(b['body'], 'm_Father')), []).append(i)
        for i, b in s.bl.items():
            if b['cls'] == 1001:
                st = [j for j, c in s.bl.items() if c['cls'] == 4 and c['stripped'] and E.fid(E.field(c['body'], 'm_PrefabInstance')) == i]
                if st: hij.setdefault(E.fid(E.field(b['body'], 'm_TransformParent')), []).append((st, i))
        rootsP = []
        for p, l in list(hij.items()):
            pr = set(orden_prev.get(p, [])); hij[p] = [x if isinstance(x, int) else next((j for j in x[0] if j in pr), x[0][-1]) for x in l]
        for i, b in s.bl.items():
            if b['cls'] != 4 or b['stripped']: continue
            l = hij.get(i, []); k = {c: j for j, c in enumerate(orden_prev[i])}; l.sort(key=lambda c: k.get(c, 10 ** 6))
            txt = '  m_Children: []\n' if not l else '  m_Children:\n' + ''.join('  - {fileID: %d}\n' % c for c in l)
            b['body'] = re.sub(r'  m_Children:(?: \[\]\n|\n(?:  - .*\n)*)', txt, b['body'], count=1)
        for b in s.bl.values():
            if b['cls'] == 1660057539:
                l = [int(x) for x in re.findall(r'  - \{fileID: (-?\d+)\}', b['body'])]; l = [x for x in l if x in s.bl] + [x for x in hij.get(0, []) if x not in l]
                b['body'] = 'SceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n' + ''.join('  - {fileID: %d}\n' % x for x in l)
        ord_ = [i for i in s.orden if i in s.bl and s.bl[i]['cls'] != 1660057539] + [i for i in s.bl if s.bl[i]['cls'] == 1660057539]
        out = s.pre + ''.join('--- !u!%d &%d%s\n%s' % (s.bl[i]['cls'], i, ' stripped' if s.bl[i]['stripped'] else '', s.bl[i]['body']) for i in ord_)
        open(ruta, 'w', encoding='utf8', newline='\n').write(out)

def revisa(ruta):
    """Falla si queda una referencia local a algo inexistente, un componente sin objeto o un guid sin archivo."""
    pre, bl = E.blocks(ruta); G = E.guids(); malos = []
    for i, b in bl.items():
        for m in re.finditer(r'\{fileID: (-?\d+)(?:, guid: (\w+), type: \d)?\}', b['body']):
            f, g = int(m.group(1)), m.group(2)
            if g:
                if g not in G and not g.startswith('0000000000000000') and g not in PAQUETES: malos.append((i, 'guid', g))
            elif f and f not in bl: malos.append((i, 'id', f))
        if b['cls'] == 1:
            for c in re.findall(r'component: \{fileID: (-?\d+)', b['body']):
                if int(c) not in bl or E.fid(re.search(r'm_GameObject: .*', bl[int(c)]['body']).group(0)) != i: malos.append((i, 'componente', c))
    return malos
PAQUETES = {'ca9f5fa95ffab41fb9a615ab714db018', '76c392e42b5098c458856cdf6ecaaaa1', '474bcb49853aa07438625e644c072ee6', 'a79441f348de89743a2939f4d699eac1', '01614664b831546d2ae94a42149d80ac', '172515602e62fb746b5d573b38a5fe58', '31321ba15b8f8eb4c954353edc038b1d'}   # scripts de URP, uGUI y Cinemachine
