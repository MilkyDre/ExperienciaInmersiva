"""Convierte la escena de Unity en geometria lista para el video: une mallas por material, subdivide y hornea la luz global.
python3 prepara.py bajo|alto salida.npz [muestras]"""
import sys, os, re, json, subprocess, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
import escena as E
from PIL import Image
G = E.guids(); TMP = os.environ.get('TMPV', '/tmp'); SCENE = E.ROOT + '/Assets/_Project/Scenes/Centro_Planos.unity'
lin = lambda c: np.where(np.asarray(c) <= .04045, np.asarray(c) / 12.92, ((np.asarray(c) + .055) / 1.055) ** 2.4)
_media = {}
def media(p):
    if p not in _media: a = np.asarray(Image.open(p).convert('RGBA').resize((32, 32)), float) / 255; _media[p] = lin(a[..., :3])[a[..., 3] > .3].mean(0) if (a[..., 3] > .3).any() else np.full(3, .3)
    return _media[p]
FIJOS = {'Barco_Horizonte': (1, (.035, .065, .10)), 'Barco_Agua': (2, (.03, .07, .09)), 'Barco_Estrellas': (3, (.02, .024, .05)), 'Ref_Oceano': (4, (.05, .33, .42)), 'Ref_Causticas': (4, (.03, .18, .23)), 'Ref_Constelaciones': (5, (.012, .018, .04))}
def material(g, nombre=None, src=None):
    p = G.get(g); n = os.path.basename(p)[:-4] if p else '?'
    d = dict(nombre=n, modo=0, col=[.7, .7, .7, 1], metal=0., suave=.2, emi=[0, 0, 0], tex=None, tex_e=None, nor=None, esc=[1, 1, 0, 0], corte=0, transp=0, doble=0)
    if not p: return d
    t = open(p, encoding='utf8').read(); f = lambda k, z=0.: float((re.findall(r'- ' + k + r': (.*)', t) or [z])[0]); co = lambda k, z: [float(x) for x in re.findall(r'[rgba]: ([-\d.eE]+)', (re.findall(r'- ' + k + r': (\{.*\})', t) or [''])[0])] or z
    tx = {a: (G.get(E.guid(b)), sc, of) for a, b, sc, of in re.findall(r'- (\w+):\n\s+m_Texture: (\{.*\})\n\s+m_Scale: (.*)\n\s+m_Offset: (.*)', t)}
    c = co('_BaseColor', [1, 1, 1, 1]); d['col'] = [float(x) for x in lin(c[:3])] + [c[3]]; d['metal'] = f('_Metallic'); d['suave'] = f('_Smoothness', .5)
    b = tx.get('_BaseMap', (None,))
    if b[0]: d['tex'] = b[0]; d['esc'] = [float(x) for x in re.findall(r'[xy]: ([-\d.eE]+)', b[1])] + [float(x) for x in re.findall(r'[xy]: ([-\d.eE]+)', b[2])]
    if tx.get('_BumpMap', (None,))[0]: d['nor'] = tx['_BumpMap'][0]
    if tx.get('_MetallicGlossMap', (None,))[0]: d['metal'], d['suave'] = 0., .3
    if '_EMISSION' in t: d['emi'] = co('_EmissionColor', [0, 0, 0, 1])[:3]; d['tex_e'] = tx.get('_EmissionMap', (None,))[0]
    sh = G.get(E.guid(re.search(r'm_Shader: .*', t).group(0))) or ''
    d['corte'] = f('_Cutoff', .5) if f('_AlphaClip') > .5 else 0; d['transp'] = int(f('_Surface') > .5); d['doble'] = int(f('_Cull', 2) < .5)
    if 'unlit' in t[:0].lower(): pass
    if n in FIJOS: d['modo'] = FIJOS[n][0]; d['suelo'] = int(f('_Floor')); d['brillo'] = f('_Brightness', 1)
    elif sh.endswith('InmersivoBrillo.shader'): d['modo'] = 6; d['transp'] = 1
    if 'Vidrio' in n and 'visual' in n.lower() or n.startswith(('Mod_Vidrio', 'Vidrio')): d['transp'] = 1
    return d
def refina(P, T, L):
    """Parte las aristas mas largas que L. P: pos+normal+uv por vertice, T: triangulos; conserva el orden de los triangulos"""
    org = np.arange(len(T))
    for _ in range(12):
        e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); l = np.linalg.norm(P[e[:, 0], :3] - P[e[:, 1], :3], axis=1).reshape(3, -1).T; lk = l > (L[org][:, None]); k = lk.any(1)
        if not k.any(): break
        es = np.sort(e, 1); key = es[:, 0].astype(np.int64) * len(P) + es[:, 1]; fl = lk.T.reshape(-1); uk, ix = np.unique(key[fl], return_index=True); ee = es[fl][ix]; M = (P[ee[:, 0]] + P[ee[:, 1]]) / 2
        nl = np.linalg.norm(M[:, 3:6], axis=1, keepdims=True); M[:, 3:6] /= np.where(nl > 1e-6, nl, 1); base = len(P); P = np.concatenate([P, M]); mid = np.full(len(key), -1); mid[fl] = base + np.searchsorted(uk, key[fl]); mid = mid.reshape(3, -1).T
        # una arista marcada por un triangulo tambien se parte en su vecino
        pos = np.searchsorted(uk, key); pos[pos == len(uk)] = 0; hit = uk[pos] == key; mid = np.where(hit, base + pos, -1).reshape(3, -1).T
        c = (mid >= 0).sum(1); out, oo = [T[c == 0]], [org[c == 0]]; a, b, d = T.T; m0, m1, m2 = mid.T
        q = c == 3; out += [np.stack(z, 1)[q] for z in ((a, m0, m2), (m0, b, m1), (m2, m1, d), (m0, m1, m2))]; oo += [org[q]] * 4
        for r in range(3):
            A, B_, C = T[:, r], T[:, (r + 1) % 3], T[:, (r + 2) % 3]; x, y, z = mid[:, r], mid[:, (r + 1) % 3], mid[:, (r + 2) % 3]
            q = (c == 1) & (x >= 0); out += [np.stack(w, 1)[q] for w in ((A, x, C), (x, B_, C))]; oo += [org[q]] * 2
            q = (c == 2) & (z < 0); out += [np.stack(w, 1)[q] for w in ((x, B_, y), (A, x, y), (A, y, C))]; oo += [org[q]] * 3
        T = np.concatenate(out); org = np.concatenate(oo)
    return P, T, org
def principal(piso, salida, muestras=160):
    r = E.read(SCENE); its = [i for i in r['items'] if i['on']]; Ps, Ts, Ms, Is, Ls = [], [], [], [], []; mats, mid, info = [], {}, []; off = 0; sold = {}
    for it in its:
        if it['name'] in ('PantallaHorizonte',) and 0: continue
        m = it['mesh']; V = m['v'] @ it['M'][:3, :3].T + it['M'][:3, 3]; lo, hi = V.min(0), V.max(0)
        if piso == 'bajo' and lo[1] > -.04: continue
        if piso == 'alto' and hi[1] < -.4: continue
        if id(m) not in sold:
            K = np.concatenate([m['v'].round(5), m['n'].round(2), m['uv'].round(4)], 1); _, a, b = np.unique(K, axis=0, return_index=True, return_inverse=True); sold[id(m)] = (a, b.reshape(-1)[m['tri']], m)
        a, T, _ = sold[id(m)]; T = T.copy(); Nn = m['n'][a] @ np.linalg.inv(it['M'][:3, :3]); Nn /= np.maximum(np.linalg.norm(Nn, axis=1, keepdims=True), 1e-9)
        if np.linalg.det(it['M'][:3, :3]) < 0: T = T[:, [0, 2, 1]]
        P = np.concatenate([V[a], Nn, m['uv'][a]], 1).astype(np.float32); sub = m['sub']; G_ = []
        src = it.get('src'); 
        for k in range(int(sub.max()) + 1):
            g = it['matg'][k] if k < len(it['matg']) else it['matg'][-1]
            if not g and src: g = E.meta_remap(E.ROOT + '/' + src).get((it['matn'] + [None] * 9)[k])
            key = g or it['name']
            if key not in mid: mid[key] = len(mats); mats.append(material(g))
            G_.append(mid[key])
        edif = it['path'].startswith(('Edificio', 'Mobiliario_moderno/Term')) or it.get('go') and (hi - lo).max() > 1.5
        nn = np.abs(np.cross(P[T[:, 1], :3] - P[T[:, 0], :3], P[T[:, 2], :3] - P[T[:, 0], :3])); hor = nn[:, 1] > .9 * np.linalg.norm(nn, axis=1)
        fuera = (P[T, 1].min(1) > .08) if piso == 'bajo' else (P[T, 1].max(1) < -.5)
        fuera |= (P[T, 0].max(1) < -1) | (P[T, 0].min(1) > 51); T, sub, hor = T[~fuera], sub[~fuera], hor[~fuera]
        if not len(T): continue
        L = np.where(hor, .13, .2) if edif else np.full(len(T), .22 if not any(q in it['name'] for q in ('plant', 'pachira', 'persona')) else 9.)
        if any(q in it['name'] for q in ('Luminaria', 'Marco', 'Perfil', 'Carril', 'Rejilla')): L[:] = .6
        if 'Cielo' in it['name']: L[:] = .3
        c_ = P[T, :3].mean(1); y0, y1 = (-3.62, .06) if piso == 'bajo' else (-.12, 7.3)
        if it['path'].startswith('Edificio'):      # caras que no se ven desde adentro
            nz = P[T[:, 0], 3:6]; ext = (c_[:, 0] < -.02) | (c_[:, 0] > 49.82) | (c_[:, 2] > -.28) | (c_[:, 2] < -13.52) | (c_[:, 1] < y0) | (c_[:, 1] > y1); L[ext] = 99.
        if it['path'].startswith('Edificio'):      # normales suavizadas de mas en el IFC: se separan esas caras
            fn = np.cross(P[T[:, 1], :3] - P[T[:, 0], :3], P[T[:, 2], :3] - P[T[:, 0], :3]); fn /= np.maximum(np.linalg.norm(fn, axis=1, keepdims=True), 1e-12); mal = ((P[T, 3:6] * fn[:, None]).sum(2) < .85).any(1) & (np.abs(fn).sum(1) > .5)
            Pn = P[T[mal].reshape(-1)].copy(); sg = np.sign((P[T[mal], 3:6].sum(1) * fn[mal]).sum(1)); sg[sg == 0] = 1; Pn[:, 3:6] = np.repeat(fn[mal] * sg[:, None], 3, 0); T = T.copy(); T[mal] = len(P) + np.arange(len(Pn)).reshape(-1, 3); P = np.concatenate([P, Pn])
        P, T2, org = refina(P, T, L); mt = np.array(G_)[sub][org]
        o = np.argsort(mt, kind='stable'); T2, mt = T2[o], mt[o]
        Ps.append(P); Ts.append(T2 + off); Ms.append(mt); Is.append(np.full(len(T2), len(info))); info.append((it['path'] + '|' + it['name'], [float(x) for x in np.concatenate([lo, hi])])); off += len(P)
    P = np.concatenate(Ps); T = np.concatenate(Ts); M = np.concatenate(Ms); I = np.concatenate(Is); print('vertices', len(P), 'triangulos', len(T), 'materiales', len(mats), flush=True)
    alb = np.array([np.clip(np.array(m['col'][:3]) * (media(m['tex']) if m['tex'] else 1), 0, .82) * (1 - .5 * m['metal']) for m in mats]); emi = np.array([np.array(m['emi'][:3]) * (media(m['tex_e']) if m['tex_e'] else 1) for m in mats])
    for i, m in enumerate(mats):
        if m['nombre'] in FIJOS: emi[i] = FIJOS[m['nombre']][1]; alb[i] = 0
    tr = np.array([m['transp'] for m in mats], bool); o = np.argsort(tr[M], kind='stable'); T, M, I = T[o], M[o], I[o]; nb = int((~tr[M]).sum())
    cen = P[T, :3].mean(1); Q = np.zeros((len(P), 3)); cn = np.zeros(len(P)); [np.add.at(Q, T[:, k], cen) for k in range(3)]; [np.add.at(cn, T[:, k], 1) for k in range(3)]; Q /= np.maximum(cn, 1)[:, None]; d = Q - P[:, :3]; dl = np.linalg.norm(d, axis=1, keepdims=True); Q = P[:, :3] + d * np.minimum(.12, .015 / np.maximum(dl, 1e-6)) + P[:, 3:6] * .004
    luces = []
    for b in r['bl'].values():
        if b['cls'] != 108 or b['stripped'] or E.field(b['body'], 'm_Enabled') != '1': continue
        t = r['goT'].get(E.fid(E.field(b['body'], 'm_GameObject'))); W = r['W'](t); f = lambda k: E.field(b['body'], k); y = W[1, 3]; tp = int(f('m_Type'))
        if (y < -.3) != (piso == 'bajo') : continue
        c = lin(E.vec(f('m_Color'))[:3]) * float(f('m_Intensity')); az = E.vec(f('m_AreaSize')); X, Y, Z = W[:3, 0], W[:3, 1], W[:3, 2]; ar = 0; u, v = X * 0, X * 0
        if tp == 3: u, v = X * az[0] / 2, Y * az[1] / 2; ar = az[0] * az[1]
        if tp == 4: u, v = X * az[0], Y * az[0]; ar = np.pi * az[0] ** 2
        if tp == 0: a_ = np.radians(float(f('m_SpotAngle')) / 2); bi = np.radians(float(f('m_InnerSpotAngle')) / 2); u = np.array([np.cos(a_), np.cos(bi), 0])
        luces.append([tp, *W[:3, 3], *u, *v, *Z, *c, float(f('m_Range')), ar])
    luces = np.array(luces, '<f4').reshape(-1, 18); cielo = (0, 0, 0) if piso == 'bajo' else (1.0, 1.15, 1.35); cielo = (.5, .56, .66) if piso == 'bajo' else cielo
    with open(TMP + f'/gi_{piso}.in', 'wb') as f:
        np.array([len(P), len(T), len(luces), nb], '<i4').tofile(f); np.array(cielo, '<f4').tofile(f)
        for a in (P[:, :3], P[:, 3:6], Q): a.astype('<f4').tofile(f)
        T.astype('<i4').tofile(f); alb[M].astype('<f4').tofile(f); emi[M].astype('<f4').tofile(f); luces.tofile(f)
    subprocess.run([os.environ['GI'], TMP + f'/gi_{piso}.in', TMP + f'/gi_{piso}.out', str(muestras), '4'], check=True); gi = np.fromfile(TMP + f'/gi_{piso}.out', '<f4').reshape(-1, 3); gi = np.nan_to_num(gi)
    os.remove(TMP + f'/gi_{piso}.in')
    # suaviza el ruido entre vecinos de la misma superficie
    for _ in range(2):
        ac = gi * 1.0; c = np.ones(len(P))
        for a, b in ((0, 1), (1, 2), (2, 0)):
            for x, y in ((a, b), (b, a)): np.add.at(ac, T[:, x], gi[T[:, y]] * .5); np.add.at(c, T[:, x], .5)
        gi = ac / c[:, None]
    np.savez(salida, P=P, gi=gi.astype(np.float16), T=T.astype(np.uint32), M=M.astype(np.int16), I=I.astype(np.int32), luces=luces); json.dump(dict(mats=mats, info=info), open(salida[:-4] + '.json', 'w'))
if __name__ == '__main__': principal(sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 160)
