"""Lee un FBX binario con la misma conversion que hace el importador de Unity (metros, X invertida)."""
import os, sys, math, functools
import numpy as np
import bpy
sys.path.append(os.path.join(os.path.dirname(bpy.__file__), '%d.%d' % bpy.app.version[:2], 'scripts', 'addons_core'))
from io_scene_fbx import parse_fbx

def euler(deg):
    x, y, z = [math.radians(a) for a in deg]
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    X = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]); Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); Z = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return Z @ Y @ X

F = np.diag([-1., 1, 1])

def kids(e, name): return [c for c in e.elems if c.id == name]
def kid(e, name):
    k = kids(e, name); return k[0] if k else None
def props70(e):
    p = kid(e, b'Properties70'); return {c.props[0].decode(): c.props[4:] for c in p.elems} if p else {}

@functools.lru_cache(None)
def load(path):
    """-> lista de nodos: {name, parent, local(4x4), mesh:{name, v, n, uv, tri, sub}, mats:[nombres]}"""
    root, ver = parse_fbx.parse(path)
    gs = props70(kid(root, b'GlobalSettings')); unit = gs.get('UnitScaleFactor', [1.0])[0] * .01
    objs = {}; order = []
    for e in kid(root, b'Objects').elems:
        objs[e.props[0]] = e; order.append(e.props[0])
    par, ch = {}, {}
    for c in kid(root, b'Connections').elems:
        if c.props[0] == b'OO': ch.setdefault(c.props[2], []).append(c.props[1]); par.setdefault(c.props[1], []).append(c.props[2])
    clean = lambda e: e.props[1].split(b'\x00')[0].decode('utf8')
    nodes = {}
    for i in order:
        e = objs[i]
        if e.id != b'Model': continue
        p = props70(e); t = np.array(p.get('Lcl Translation', [0, 0, 0]), float) * unit; r = p.get('Lcl Rotation', [0, 0, 0]); s = np.array(p.get('Lcl Scaling', [1, 1, 1]), float)
        R = euler(p.get('PreRotation', [0, 0, 0])) @ euler(r)
        M = np.eye(4); M[:3, :3] = F @ R @ F @ np.diag(s); M[:3, 3] = F @ t
        n = dict(id=i, name=clean(e), local=M, parent=next((q for q in par.get(i, []) if q in objs and objs[q].id == b'Model'), None), mesh=None, mats=[clean(objs[c]) for c in ch.get(i, []) if c in objs and objs[c].id == b'Material'])
        g = next((objs[c] for c in ch.get(i, []) if c in objs and objs[c].id == b'Geometry'), None)
        if g is not None and e.props[2] == b'Mesh': n['mesh'] = geometry(g, unit, clean(g))
        nodes[i] = n
    out = list(nodes.values()); idx = {n['id']: k for k, n in enumerate(out)}
    for n in out: n['parent'] = idx[n['parent']] if n['parent'] in idx else None
    return out

def layer(g, name, arr, iarr, comp, nl, poly, vi):
    L = kid(g, name)
    if L is None: return None
    a = np.array(kid(L, arr).props[0], float).reshape(-1, comp); mp = kid(L, b'MappingInformationType').props[0]; ref = kid(L, b'ReferenceInformationType').props[0]
    if ref != b'Direct' and kid(L, iarr) is not None: a = a[np.array(kid(L, iarr).props[0])]
    if mp in (b'ByVertice', b'ByVertex'): a = a[vi]
    elif mp == b'ByPolygon': a = a[poly]
    return a

def geometry(g, unit, name):
    if kid(g, b'PolygonVertexIndex') is None or len(kid(g, b'PolygonVertexIndex').props[0]) == 0: return None
    v = np.array(kid(g, b'Vertices').props[0], float).reshape(-1, 3) * unit; ix = np.array(kid(g, b'PolygonVertexIndex').props[0], np.int64)
    end = ix < 0; vi = np.where(end, -ix - 1, ix); poly = np.concatenate([[0], np.cumsum(end)[:-1]]); npoly = poly[-1] + 1
    n = layer(g, b'LayerElementNormal', b'Normals', b'NormalsIndex', 3, 0, poly, vi); uv = layer(g, b'LayerElementUV', b'UV', b'UVIndex', 2, 0, poly, vi)
    m = np.zeros(npoly, int); L = kid(g, b'LayerElementMaterial')
    if L is not None:
        a = np.array(kid(L, b'Materials').props[0]); m = np.full(npoly, a[0]) if len(a) == 1 or kid(L, b'MappingInformationType').props[0] == b'AllSame' else a.astype(int)
    start = np.concatenate([[0], np.nonzero(end)[0][:-1] + 1]); cnt = np.nonzero(end)[0] - start + 1; tris = []; tm = []
    for k in range(1, cnt.max() - 1):
        q = cnt > k + 1; s = start[q]; tris.append(np.stack([s, s + k, s + k + 1], 1)); tm.append(m[q])
    t = np.concatenate(tris); tm = np.concatenate(tm); V = v[vi] * [-1, 1, 1]
    if n is None: raise ValueError(name)
    return dict(name=name, v=V, n=n * [-1, 1, 1], uv=uv if uv is not None else np.zeros((len(V), 2)), tri=t[:, [0, 2, 1]], sub=tm)
