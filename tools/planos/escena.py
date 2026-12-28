"""Lector de escenas de Unity (YAML): devuelve todas las mallas con su matriz de mundo y materiales, igual que se ven en el editor."""
import re, os, sys, glob, functools, json
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
import fbx_unity
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))

@functools.lru_cache(None)
def guids():
    d = {}
    for p in glob.glob(ROOT + '/Assets/**/*.meta', recursive=True):
        m = re.search(r'^guid: (\w+)', open(p, encoding='utf8').read(400), re.M)
        if m: d[m.group(1)] = p[:-5]
    return d
@functools.lru_cache(None)
def guid_of(): return {os.path.relpath(p, ROOT).replace('\\', '/'): g for g, p in guids().items()}

HEAD = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?\n', re.M)
def blocks(path):
    t = open(path, encoding='utf8', newline='').read().replace('\r\n', '\n'); m = list(HEAD.finditer(t)); out = {}
    pre = t[:m[0].start()]
    for i, h in enumerate(m):
        out[int(h.group(2))] = dict(cls=int(h.group(1)), id=int(h.group(2)), stripped=bool(h.group(3)), body=t[h.end():m[i + 1].start() if i + 1 < len(m) else len(t)])
    return pre, out
def field(b, name, d=None):
    m = re.search(r'^\s*(?:- )?' + re.escape(name) + r': ?(.*)$', b, re.M); return m.group(1) if m else d
def vec(s): return np.array([float(x) for x in re.findall(r'[xyzwrgba]: (-?[\d.eE+-]+)', s)])
def fid(s):
    m = re.search(r'fileID: (-?\d+)', s or ''); return int(m.group(1)) if m else 0
def guid(s):
    m = re.search(r'guid: (\w+)', s or ''); return m.group(1) if m else None
def quat(q):
    x, y, z, w = np.array(q) / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def trs(t, q, s):
    M = np.eye(4); M[:3, :3] = quat(q) @ np.diag(s); M[:3, 3] = t; return M
def decomp(M):
    s = np.linalg.norm(M[:3, :3], axis=0); 
    if np.linalg.det(M[:3, :3]) < 0: s[0] *= -1
    R = M[:3, :3] / s; tr = np.trace(R)
    K = np.array([[R[0, 0] - R[1, 1] - R[2, 2], 0, 0, 0], [R[0, 1] + R[1, 0], R[1, 1] - R[0, 0] - R[2, 2], 0, 0], [R[0, 2] + R[2, 0], R[1, 2] + R[2, 1], R[2, 2] - R[0, 0] - R[1, 1], 0], [R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1], tr]]) / 3
    w, v = np.linalg.eigh(K); q = v[:, np.argmax(w)]; return M[:3, 3].copy(), q * (1 if q[3] >= 0 else -1), s

MODEL_ROOT_T, MODEL_ROOT_GO = -8679921383154817045, 919132149155446097

def model_nodes(path):
    """Un solo nodo raiz: Unity lo usa como raiz del modelo; varios: raiz vacia con hijos."""
    ns = fbx_unity.load(path); tops = [i for i, n in enumerate(ns) if n['parent'] is None]
    return ns, tops

class Item(dict): pass

@functools.lru_cache(None)
def asset_meshes(path):
    pre, bl = blocks(path); return {i: parse_mesh(b['body']) for i, b in bl.items() if b['cls'] == 43}
FMT = {0: ('<f4', 4), 1: ('<f2', 2), 2: ('u1', 1), 3: ('i1', 1), 4: ('<u2', 2), 5: ('<i2', 2)}
def parse_mesh(b):
    name = field(b, 'm_Name'); ix = bytes.fromhex(field(b, 'm_IndexBuffer').rstrip('y')); n = int(field(b, 'm_VertexCount')); data = bytes.fromhex(field(b, '_typelessdata'))
    I = np.frombuffer(ix, '<u4' if field(b, 'm_IndexFormat') == '1' else '<u2').astype(int)
    ch = [tuple(map(int, m)) for m in re.findall(r'- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)', b)]
    stride = {}
    for s, o, f, d in ch:
        if d & 15: stride[s] = max(stride.get(s, 0), o + FMT[f][1] * (d & 15))
    base = {}; pos = 0
    for s in sorted(stride): stride[s] = (stride[s] + 3) & ~3; base[s] = pos; pos += stride[s] * n; pos = (pos + 15) & ~15
    raw = np.frombuffer(data, 'u1')
    def get(k):
        s, o, f, d = ch[k]; d &= 15
        if not d: return None
        w = FMT[f][1] * d; a = raw[base[s] + o + np.arange(n)[:, None] * stride[s] + np.arange(w)]; a = np.frombuffer(a.tobytes(), FMT[f][0]).reshape(n, d).astype(float)
        return a / {2: 255, 3: 127, 4: 65535, 5: 32767}.get(f, 1)
    tri, sub = [], []
    for k, m in enumerate(re.finditer(r'firstByte: (\d+)\n\s+indexCount: (\d+)\n\s+topology: (\d+)\n\s+baseVertex: (\d+)', b)):
        fb, ic, tp, bv = map(int, m.groups()); a = I[fb // (4 if field(b, 'm_IndexFormat') == '1' else 2):][:ic].reshape(-1, 3) + bv; tri.append(a); sub.append(np.full(len(a), k))
    v = get(0); nn = get(1); uv = get(4)
    return dict(name=name, v=v, n=nn if nn is not None else np.tile([0., 1, 0], (n, 1)), uv=uv[:, :2] if uv is not None else np.zeros((n, 2)), uvraw=uv, col=get(3), tri=np.concatenate(tri), sub=np.concatenate(sub))

@functools.lru_cache(None)
def builtin(i):
    if i == 10202:   # cubo
        V, N, U, T = [], [], [], []
        for ax in range(3):
            for s in (-1, 1):
                n = np.zeros(3); n[ax] = s; u = np.zeros(3); u[(ax + 1) % 3] = 1; w = np.cross(n, u); k = len(V)
                for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)): V.append((n + a * u + b * w) / 2); N.append(n); U.append(((a + 1) / 2, (b + 1) / 2))
                T += [[k, k + 2, k + 1], [k, k + 3, k + 2]]
        return dict(name='Cube', v=np.array(V), n=np.array(N), uv=np.array(U), tri=np.array(T), sub=np.zeros(len(T), int))
    if i in (10206, 10207, 10208):   # cilindro, esfera, capsula
        m, nr = 32, {10206: 0, 10207: 16, 10208: 16}[i]; V, N, U, T = [], [], [], []
        if i == 10206:
            for y in (-1, 1):
                for a in range(m + 1): t = 2 * np.pi * a / m; V.append((np.cos(t) / 2, y, np.sin(t) / 2)); N.append((np.cos(t), 0, np.sin(t))); U.append((a / m, (y + 1) / 2))
            for a in range(m): b = a + m + 1; T += [[a, b, a + 1], [a + 1, b, b + 1]]
            for y in (-1, 1):
                k = len(V); V.append((0, y, 0)); N.append((0, y, 0)); U.append((.5, .5))
                for a in range(m + 1): t = 2 * np.pi * a / m; V.append((np.cos(t) / 2, y, np.sin(t) / 2)); N.append((0, y, 0)); U.append((.5 + np.cos(t) / 2, .5 + np.sin(t) / 2))
                for a in range(m): T.append([k, k + 2 + a, k + 1 + a] if y > 0 else [k, k + 1 + a, k + 2 + a])
        else:
            for r in range(nr + 1):
                p = np.pi * r / nr
                for a in range(m + 1):
                    t = 2 * np.pi * a / m; n = np.array((np.sin(p) * np.cos(t), np.cos(p), np.sin(p) * np.sin(t))); V.append(n / 2 + (np.array((0, .5 if r <= nr / 2 else -.5, 0)) if i == 10208 else 0)); N.append(n); U.append((a / m, 1 - r / nr))
            for r in range(nr):
                for a in range(m): k = r * (m + 1) + a; j = k + m + 1; T += [[k, k + 1, j], [k + 1, j + 1, j]]
        return dict(name='prim', v=np.array(V), n=np.array(N), uv=np.array(U), tri=np.array(T), sub=np.zeros(len(T), int))
    if i in (10209, 10210):  # plano, quad
        if i == 10210: V = [(-.5, -.5, 0), (.5, -.5, 0), (-.5, .5, 0), (.5, .5, 0)]; n = (0, 0, -1); U = [(0, 0), (1, 0), (0, 1), (1, 1)]; T = [[0, 3, 1], [3, 0, 2]]
        else: V = [(-5, 0, -5), (5, 0, -5), (-5, 0, 5), (5, 0, 5)]; n = (0, 1, 0); U = [(1, 1), (0, 1), (1, 0), (0, 0)]; T = [[0, 3, 1], [3, 0, 2]]
        return dict(name='quad', v=np.array(V, float), n=np.tile(np.array(n, float), (4, 1)), uv=np.array(U, float), tri=np.array(T), sub=np.zeros(2, int))
    raise KeyError(i)

def mods_of(body):
    out = {}
    for m in re.finditer(r'- target: \{fileID: (-?\d+), guid: (\w+), type: \d\}\n\s+propertyPath: (.*)\n\s+value: ?(.*)\n\s+objectReference: (.*)', body):
        out.setdefault(int(m.group(1)), {})[m.group(3).strip("'")] = (m.group(4), m.group(5))
    return out

def model_items(path, mods, parent, name0):
    """Modelo FBX instanciado. mods: modificaciones del prefab."""
    ns, tops = model_nodes(path); rm = dict(mods.get(MODEL_ROOT_T, {})); single = len(tops) == 1
    base = ns[tops[0]]['local'] if single else np.eye(4); t, q, s = decomp(base)
    for k, a in enumerate('xyz'):
        if 'm_LocalPosition.' + a in rm: t[k] = float(rm['m_LocalPosition.' + a][0])
        if 'm_LocalScale.' + a in rm: s[k] = float(rm['m_LocalScale.' + a][0])
    for k, a in enumerate('xyzw'):
        if 'm_LocalRotation.' + a in rm: q[k] = float(rm['m_LocalRotation.' + a][0])
    M0 = parent @ trs(t, q, s); W = {}; out = []; matmods = {}
    for tid, m in mods.items():
        for k, (v, ref) in m.items():
            x = re.match(r'm_Materials\.Array\.data\[(\d+)\]', k)
            if x: matmods.setdefault(tid, {})[int(x.group(1))] = guid(ref)
    def world(i):
        if i not in W: W[i] = M0 if single and i == tops[0] else (world(ns[i]['parent']) if ns[i]['parent'] is not None else M0) @ ns[i]['local']
        return W[i]
    meshes = [i for i, n in enumerate(ns) if n['mesh']]
    for i in meshes:
        n = ns[i]; mats = list(n['mats']); mm = next(iter(matmods.values())) if len(matmods) == 1 and len(meshes) == 1 else None
        g = [None] * max(len(mats), 1)
        if mm:
            for k, v in mm.items():
                if k < len(g): g[k] = v
        # Unity elimina las submallas vacias
        out.append(Item(name=name0 or n['name'], node=n['name'], mesh=n['mesh'], M=world(i), matg=g, matn=mats, src=os.path.relpath(path, ROOT), multi=len(meshes) > 1, matmods=matmods))
    return out, M0

@functools.lru_cache(None)
def meta_remap(path):
    t = open(path + '.meta', encoding='utf8').read(); return dict(re.findall(r'name: (.+)\n\s+second: \{fileID: -?\d+, guid: (\w+)', t))

def read(path, parent=np.eye(4), rootmods=None, prefix='', name=None):
    """-> items, tf (id de Transform -> matriz de mundo), bl (bloques)"""
    pre, bl = blocks(path); W = {}; act = {}; rootmods = rootmods or {}; G = guids(); items = []
    go = {i: b for i, b in bl.items() if b['cls'] == 1 and not b['stripped']}
    pim = {i: mods_of(b['body']) for i, b in bl.items() if b['cls'] == 1001}
    def inst_world(i): return world(fid(field(bl[i]['body'], 'm_TransformParent')))
    def world(i):
        if i == 0: return parent
        if i in W: return W[i]
        b = bl[i]
        if b['stripped']:
            pi = fid(field(b['body'], 'm_PrefabInstance')); W[i] = place(pi)[1].get(fid(field(b['body'], 'm_CorrespondingSourceObject')), place(pi)[2]); return W[i]
        t = vec(field(b['body'], 'm_LocalPosition')); q = vec(field(b['body'], 'm_LocalRotation')); s = vec(field(b['body'], 'm_LocalScale')); rm = rootmods.get(i, {})
        for k, a in enumerate('xyzw'):
            if k < 3 and 'm_LocalPosition.' + a in rm: t[k] = float(rm['m_LocalPosition.' + a][0])
            if k < 3 and 'm_LocalScale.' + a in rm: s[k] = float(rm['m_LocalScale.' + a][0])
            if 'm_LocalRotation.' + a in rm: q[k] = float(rm['m_LocalRotation.' + a][0])
        W[i] = world(fid(field(b['body'], 'm_Father'))) @ trs(t, q, s); return W[i]
    P = {}
    def place(pi):
        if pi in P: return P[pi]
        b = bl[pi]; g = guid(field(b['body'], 'm_SourcePrefab')); p = G.get(g); par = inst_world(pi); mods = pim[pi]
        nm = next((v[0] for m in mods.values() for k, v in m.items() if k == 'm_Name'), None)
        if p and p.lower().endswith('.fbx'): its, M0 = model_items(p, mods, par, nm); P[pi] = (its, {}, M0)
        elif p and p.endswith('.prefab'):
            r = read(p, par, mods, name=nm); M0 = next((r['W'](i) for i, x in r['bl'].items() if x['cls'] == 4 and not x['stripped'] and fid(field(x['body'], 'm_Father')) == 0), par); P[pi] = (r['items'], {}, M0)
        else: P[pi] = ([], {}, par)
        for it in P[pi][0]: it['pi'] = pi
        return P[pi]
    goT = {fid(field(b['body'], 'm_GameObject')): i for i, b in bl.items() if b['cls'] == 4 and not b['stripped']}
    def pth(ti):
        o = []
        while ti:
            b = bl[ti]
            if b['stripped']: o.append('<prefab>'); ti = fid(field(bl[fid(field(b['body'], 'm_PrefabInstance'))]['body'], 'm_TransformParent')); continue
            g = go.get(fid(field(b['body'], 'm_GameObject'))); o.append(field(g['body'], 'm_Name') if g else '?'); ti = fid(field(b['body'], 'm_Father'))
        return '/'.join(reversed(o))
    def active(ti):
        while ti:
            b = bl[ti]
            if b['stripped']: ti = fid(field(bl[fid(field(b['body'], 'm_PrefabInstance'))]['body'], 'm_TransformParent')); continue
            g = go.get(fid(field(b['body'], 'm_GameObject')))
            if g and field(g['body'], 'm_IsActive') == '0': return False
            ti = fid(field(b['body'], 'm_Father'))
        return True
    mf = {fid(field(b['body'], 'm_GameObject')): b for b in bl.values() if b['cls'] == 33 and not b['stripped']}
    for i, b in bl.items():
        if b['cls'] == 23 and not b['stripped']:
            g = fid(field(b['body'], 'm_GameObject')); f = mf.get(g)
            if f is None or g not in goT: continue
            ref = field(f['body'], 'm_Mesh'); gu = guid(ref); mid = fid(ref)
            if not mid: continue
            if gu and gu.startswith('0000000000000000e'): mesh = builtin(mid)
            elif gu in G and G[gu].lower().endswith('.fbx'):
                ms = [n for n in fbx_unity.load(G[gu]) if n['mesh']]; mesh = ms[0]['mesh'] if len(ms) == 1 else next((n['mesh'] for n in ms if n['name'] == field(go[g]['body'], 'm_Name')), ms[0]['mesh'])
            elif gu in G: mesh = asset_meshes(G[gu]).get(mid)
            else: mesh = None
            if mesh is None: print('sin malla', field(go[g]['body'], 'm_Name'), ref); continue
            mats = [guid(x) for x in re.findall(r'^  - (\{.*\})$', b['body'][b['body'].index('m_Materials:'):].split('m_StaticBatchInfo')[0], re.M)]
            items.append(Item(name=field(go[g]['body'], 'm_Name'), node='', mesh=mesh, M=world(goT[g]), matg=mats, matn=[None] * len(mats), path=pth(goT[g]), go=g, on=field(b['body'], 'm_Enabled') == '1' and active(goT[g])))
    for pi in pim:
        pt = fid(field(bl[pi]['body'], 'm_TransformParent')); its = place(pi)[0]; off = any(k == 'm_IsActive' and v[0] == '0' for m in pim[pi].values() for k, v in m.items())
        for it in its: it['path'] = pth(pt) + '/' + it['name']; it['on'] = it.get('on', True) and not off and active(pt); items.append(it)
    return dict(items=items, W=world, bl=bl, pre=pre, pth=pth, goT=goT, place=place)
