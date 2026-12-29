"""Maqueta de mesa, liviana y pintada por vertice, a partir de la geometria preparada para los videos (tools/planos/video/prepara.py).
Corta el techo, simplifica cada objeto y guarda un .npz por piso. Uso: python3 maqueta.py HORNEADO SALIDA bajo|alto"""
import os, sys, json, re, multiprocessing as mp, numpy as np, fast_simplification as fs
from scipy.spatial import cKDTree
from PIL import Image
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import escena as E
B = -3.55; FUERA = re.compile(r'cielo|cable|luminaria|foco|rayo|proyector|cercha|ducto|viga|vela|obenque|difusor|plafon|horizonte|estrellado|rejilla|carril|acento|optica|soporte proy|lente|_dirt|suspendido|hastial|macetero|linea_de_luz', re.I)
LISTON = re.compile(r'liston|panel_recepcion', re.I)      # los listones se quiebran al simplificar: pasan a una placa de roble
FIJO = [('Oceano', (.05, .42, .50)), ('Constelaciones', (.03, .05, .22)), ('Barco_Horizonte', (.03, .13, .28)), ('Agua', (.04, .30, .42)), ('Causticas', (.05, .42, .50)), ('Estrellas', (.03, .05, .22)), ('Vidrio', (.55, .68, .72))]
def corte(x, piso): return B + 2.2 if piso == 'bajo' else np.where(x > 25.6, 2.85, 2.25)
def color(m, uv):
    for k, c in FIJO:
        if k.lower() in m['nombre'].lower(): return np.tile(np.array(c), (len(uv), 1))
    c = np.tile(np.array(m['col'][:3], float), (len(uv), 1)); t = m['tex'] or m['tex_e']
    if t:
        a = np.asarray(Image.open(t).convert('RGB').resize((32, 32), Image.BOX)).astype(float) / 255; a = a ** 2.2; e = m['esc']; u = uv[:, 0] * e[0] + e[2]; v = uv[:, 1] * e[1] + e[3]; s = a[((1 - v % 1) * 31.99).astype(int).clip(0, 31), (u % 1 * 31.99).astype(int).clip(0, 31)]
        if not m['tex']: return s * .9
        c = c * (.5 * s + .5 * a.mean((0, 1)))
    return np.maximum(c, np.minimum(np.array(m['emi'][:3], float), 1.) * .9)
def reduce(a):
    P, N, C, T, meta = a; q = np.round(P, 4); _, i, inv = np.unique(q, axis=0, return_index=True, return_inverse=True); V = P[i].astype(np.float32); F = inv.reshape(-1)[T]; F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]
    if not len(F): return None
    if len(F) > meta: V, F = fs.simplify(V, F.astype(np.uint32), target_count=int(meta), agg=5); V, F = np.asarray(V), np.asarray(F)
    for celda in (.015, .03, .05, .08, .12, .18):      # mallas con uniones en T: el simplificador se atasca y se agrupan vertices
        if len(F) <= 1.4 * meta: break
        _, i, inv = np.unique(np.round(V / celda), axis=0, return_index=True, return_inverse=True); V = V[i]; F = inv.reshape(-1)[F]; F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]
        if not len(F): return None
        F = F[np.unique(np.sort(F, 1), axis=0, return_index=True)[1]]
        if len(F) > meta: V, F = fs.simplify(V.astype(np.float32), F.astype(np.uint32), target_count=int(meta), agg=7); V, F = np.asarray(V), np.asarray(F)
    K = V[F]; n = np.cross(K[:, 1] - K[:, 0], K[:, 2] - K[:, 0]); l = np.linalg.norm(n, axis=1); k = l > 1e-9; K, n = K[k], n[k] / l[k, None]
    if not len(K): return None
    X = K.reshape(-1, 3); nn = np.repeat(n, 3, 0); kk = min(12, len(P)); d, j = cKDTree(P).query(X, k=kk); d, j = d.reshape(len(X), kk), j.reshape(len(X), kk); s = np.abs((N[j] * nn[:, None]).sum(2)) - 4 * d; c = C[j[np.arange(len(X)), s.argmax(1)]]
    return X.astype(np.float32), nn.astype(np.float32), c.astype(np.float32)
def recorta(K, eje, lim, s):      # triangulos (n,3,3) contra un semiespacio s*(x-lim) <= 0
    d = s * (K[:, :, eje] - lim); den = (d <= 1e-9); o = [K[den.all(1)]]; parte = K[den.any(1) & ~den.all(1)]; dp = d[den.any(1) & ~den.all(1)]; ex = []
    for q, e in zip(parte, dp):
        poli = []
        for a in range(3):
            b = (a + 1) % 3
            if e[a] <= 1e-9: poli.append(q[a])
            if (e[a] <= 1e-9) != (e[b] <= 1e-9): poli.append(q[a] + (q[b] - q[a]) * e[a] / (e[a] - e[b]))
        ex += [(poli[0], poli[a], poli[a + 1]) for a in range(1, len(poli) - 1)]
    return np.concatenate(o + ([np.array(ex)] if ex else []))
def caja(a, b): c = np.array([(x, y, z) for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])]); return c[np.array([(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)])]
def edificio(piso, mats, lo):      # la malla original del edificio ya es liviana: se corta con planos; puertas y vidrios pasan a placas
    out = []; nm = {m['nombre']: m for m in mats}; suf = 'P1' if piso == 'bajo' else 'P2'
    for it in E.read(E.ROOT + '/Assets/_Project/Scenes/Centro_Planos.unity')['items']:
        n = it['name']
        if not it['path'].startswith('Edificio') or not it['on'] or 'Cielo' in n or not (n.endswith(suf) or (n == 'Piso_superior' and suf == 'P2')): continue
        V = it['mesh']['v'] @ it['M'][:3, :3].T + it['M'][:3, 3]; T = it['mesh']['tri']; K = V[T]; mt = nm.get(os.path.basename(E.guids().get(it['matg'][0], ''))[:-4])
        if 'Puertas' in n or 'Vidrio' in n:
            _, iv = np.unique(V.round(3), axis=0, return_inverse=True); iv = iv.reshape(-1); F = iv[T]; k, lab = connected_components(coo_matrix((np.ones(len(F) * 2), (np.r_[F[:, 0], F[:, 1]], np.r_[F[:, 1], F[:, 2]])), (iv.max() + 1,) * 2), directed=False); lv = lab[iv]; L = []
            for q in np.unique(lv):
                w = V[lv == q]; a, b = w.min(0), w.max(0)
                if np.sort(b - a)[1] > .22: L.append(caja(a, b))
            K = np.concatenate(L)
        for eje, lim, s in ((0, -.1, -1), (0, 49.9, 1), (2, -13.9, -1), (2, .1, 1), (1, lo, -1)): K = recorta(K, eje, lim, s)
        if piso == 'bajo': K = recorta(K, 1, corte(0, piso), 1)
        else: K = np.concatenate([recorta(recorta(K, 0, 25.6, 1), 1, 2.25, 1), recorta(recorta(K, 0, 25.6, -1), 1, 2.85, 1)])
        N = np.cross(K[:, 1] - K[:, 0], K[:, 2] - K[:, 0]); l = np.linalg.norm(N, axis=1); K, N = K[l > 1e-8], N[l > 1e-8] / l[l > 1e-8, None]
        c = color(mt, np.zeros((1, 2)))[0] if mt else np.array((.7, .7, .7)); c = c * .92 * (.80 + .20 * N[:, 1] + .07 * N[:, 0] + .05 * N[:, 2])[:, None]; print('  ', n, len(K)); out.append((K.reshape(-1, 3), np.repeat(N, 3, 0), np.repeat(c, 3, 0)))
    return out
def main(W, S, piso):
    z = np.load(f'{W}/{piso}.npz'); j = json.load(open(f'{W}/{piso}.json')); P, T, M, I = z['P'], z['T'], z['M'], z['I']; gi = z['gi'].astype(np.float32).mean(1); lum = np.clip(gi / np.percentile(gi, 85), 0, 1.5) ** .45
    lo, hi = (B - .06, -.4) if piso == 'bajo' else (-.32, 9); c = P[T, :3].mean(1); k = (c[:, 0] > -.15) & (c[:, 0] < 49.95) & (c[:, 2] > -13.95) & (c[:, 2] < .15) & (c[:, 1] > lo) & (c[:, 1] < hi)
    nom = np.array([bool(FUERA.search(i[0].split('/')[-1])) for i in j['info']]); edi = np.array([i[0].startswith('Edificio') for i in j['info']]); lis = np.array([bool(LISTON.search(i[0].split('/')[-1])) for i in j['info']]); placas = []
    for i in np.unique(I[k & lis[I] & ~nom[I]]):
        if 'ondo' in j['info'][i][0].split('/')[-1]: continue
        q = P[T[k & (I == i)].reshape(-1), :3]; a, b = q.min(0), q.max(0); b[1] = min(b[1], float(np.max(corte(a[0], piso)))); q = caja(a, b); nn = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]); nn = nn / np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9); placas.append((q.reshape(-1, 3), np.repeat(nn, 3, 0), np.tile((.50, .33, .19), (36, 1)) * (.82 + .12 * np.repeat(nn[:, 1:2], 3, 0))))
    k &= ~nom[I] & ~edi[I] & ~lis[I]; y = P[T, 1]; cy = corte(c[:, 0], piso); k &= y.min(1) < cy - .02
    if piso == 'alto': k &= ~((I >= 0) & (c[:, 1] < -.12))
    T, M, I = T[k], M[k], I[k]; o = np.lexsort((M, I)); T, M, I = T[o], M[o], I[o]; g = np.nonzero(np.r_[True, (I[1:] != I[:-1]) | (M[1:] != M[:-1])])[0]; g = np.r_[g, len(T)]; cuenta = np.bincount(I, minlength=len(j['info'])); tr = []
    for a, b in zip(g[:-1], g[1:]):
        t = T[a:b]; u, iv = np.unique(t, return_inverse=True); p = P[u, :3].astype(np.float64); n = P[u, 3:6]; tam = p.max(0) - p.min(0); it = I[a]
        col = color(j['mats'][M[a]], P[u, 6:8]) * (.42 + .5 * np.minimum(lum[u], 1.1))[:, None]; col = col * (.80 + .20 * n[:, 1] + .07 * n[:, 0] + .05 * n[:, 2])[:, None]
        h = corte(p[:, 0], piso); p[:, 1] = np.minimum(p[:, 1], h)
        area = np.linalg.norm(np.cross(p[iv.reshape(-1, 3)[:, 1]] - p[iv.reshape(-1, 3)[:, 0]], p[iv.reshape(-1, 3)[:, 2]] - p[iv.reshape(-1, 3)[:, 0]]), axis=1).sum() / 2; f = (b - a) / cuenta[it]; nm = j['info'][it][0].lower()
        obj = 12 if tam.max() < .05 else (260 if 'persona' in nm else 300 if 'plant' in nm else 170) * f; meta = max(12, obj, area * 9 if tam.max() > 3.5 else 0); tr.append((p, n, col, iv.reshape(-1, 3), min(meta, 26000)))
    with mp.Pool(4) as pool: R = pool.map(reduce, tr, chunksize=8)
    if 'pesos' in sys.argv:
        q = {}
        for a, r, x in zip(g[:-1], R, tr): k_ = j['info'][I[a]][0].split('|')[-1][:28]; e = q.setdefault(k_, [0, 0, 0]); e[0] += 1; e[1] += int(x[4]); e[2] += len(r[0]) // 3 if r else 0
        for k_, e in sorted(q.items(), key=lambda v: -v[1][2])[:16]: print(k_, 'grupos %d meta %d queda %d' % tuple(e))
    R = [r for r in R if r] + placas + edificio(piso, j['mats'], lo)
    X, N, C = (np.concatenate([r[i] for r in R]) for i in range(3)); x0, x1, z0, z1, yb = -.35, 50.15, -14.15, .35, lo - .02; b = []      # base
    for q, nb in (([(x0, yb, z0), (x0, yb, z1), (x1, yb, z1), (x1, yb, z0)], (0, 1, 0)), ([(x0, yb - .5, z1), (x1, yb - .5, z1), (x1, yb, z1), (x0, yb, z1)], (0, 0, 1)), ([(x0, yb - .5, z0), (x0, yb, z0), (x1, yb, z0), (x1, yb - .5, z0)], (0, 0, -1)), ([(x0, yb - .5, z0), (x0, yb - .5, z1), (x0, yb, z1), (x0, yb, z0)], (-1, 0, 0)), ([(x1, yb - .5, z0), (x1, yb, z0), (x1, yb, z1), (x1, yb - .5, z1)], (1, 0, 0))): b.append((np.array([q[i] for i in (0, 1, 2, 0, 2, 3)]), np.tile(nb, (6, 1)), np.tile((.045, .06, .075), (6, 1))))
    X, N, C = np.concatenate([X] + [q[0] for q in b]), np.concatenate([N] + [q[1] for q in b]), np.concatenate([C] + [q[2] for q in b]); X = X - [24.9, yb - .5, -6.9]
    c8 = (np.where(C <= .0031308, C * 12.92, 1.055 * np.clip(C, 0, 1) ** (1 / 2.4) - .055).clip(0, 1) * 255 + .5).astype(np.uint8); K = np.concatenate([(X * 500).round(), c8.astype(float) // 4, (N * 2).round()], 1); _, i, inv = np.unique(K, axis=0, return_index=True, return_inverse=True)
    np.savez_compressed(f'{S}/maqueta_{piso}.npz', V=X[i].astype(np.float32), N=N[i].astype(np.float32), C=c8[i], T=inv.reshape(-1, 3).astype(np.uint32)); print(piso, 'triangulos', len(inv) // 3, 'de', len(z['T']), 'vertices', len(i), 'grupos', len(tr))
if __name__ == '__main__': main(*sys.argv[1:4])
