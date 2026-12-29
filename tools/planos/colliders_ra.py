"""Genera Scenes/Centro_RA.unity: Centro_Planos mas una caja de colision, orientada y del tamano real, para cada objeto que no la tenia.
Van en la capa ColisionRA (8): el recorrido y el NavMesh no las ven. Uso: python3 tools/planos/colliders_ra.py [lista]"""
import os, sys, re, hashlib, collections, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import escena as E, escritura as W
A = E.ROOT + '/Assets/_Project/Scenes/'; ORIGEN, DESTINO = A + 'Centro_Planos.unity', A + 'Centro_RA.unity'; CAPA = 8
OMITE = re.compile(r'alfombra|luminaria|foco|cercha|ducto|macetero|viga|luz|perfil|led|cable|l.mpara|cielo|piso|tablas|listones|proyecci|horizonte|agua|friso|aro|fondo|muro c|constel|estrella|obenque|sombra|_dirt|difusor|plafon|proyector|carril|acento|terminaciones|z.calo|hastial', re.I)
r = E.read(ORIGEN); s = W.Escena(ORIGEN); bl = r['bl']; con = {E.fid(E.field(b['body'], 'm_GameObject')) for b in bl.values() if b['cls'] in (64, 65, 135, 136) and not b['stripped']}
cajas = []      # volumenes que ya tiene la escena, alineados a los ejes
for b in bl.values():
    if b['cls'] == 65 and not b['stripped']:
        g = E.fid(E.field(b['body'], 'm_GameObject'))
        if g not in r['goT']: continue
        M = r['W'](r['goT'][g]); c, t = E.vec(E.field(b['body'], 'm_Center')), E.vec(E.field(b['body'], 'm_Size')); P = np.array([(M @ np.append(c + t * k, 1))[:3] for k in np.array(np.meshgrid(*[(-.5, .5)] * 3)).T.reshape(-1, 3)]); cajas.append((P.min(0), P.max(0)))
def cubierto(lo, hi):
    v = max(np.prod(np.maximum(hi - lo, .02)), 1e-9); return any(np.prod(np.maximum(np.minimum(hi, b) - np.maximum(lo, a), 0) + (np.maximum(hi - lo, .02) - (hi - lo))) > .6 * v and (np.minimum(hi, b) > np.maximum(lo, a) - 1e-3).all() for a, b in cajas)
hechas, cubre, fuera = collections.Counter(), collections.Counter(), collections.Counter(); G = s.grupo('Colisiones RA'); vistos = set()
for it in r['items']:
    n = it['name']
    if not it['on'] or it['path'].startswith('Edificio'): continue
    V, M = it['mesh']['v'], it['M']; lo, hi = V.min(0), V.max(0); Q = V @ M[:3, :3].T + M[:3, 3]; a, b = Q.min(0), Q.max(0)
    if OMITE.search(n) or (b - a).max() < .25: fuera[n] += 1; continue
    if it.get('go') in con or cubierto(a, b): cubre[n] += 1; continue
    k = tuple(np.round(np.append(a, b), 2))
    if k in vistos: continue
    vistos.add(k); p, q, e = E.decomp(M); assert np.allclose(E.trs(p, q, e), M, atol=2e-3), n
    s._go('RA ' + n, [s._tr(p, q, e, G), s._bc(np.maximum(hi - lo, .02 / np.maximum(np.abs(e), 1e-6)), (lo + hi) / 2)]); hechas[n] += 1
if 'lista' in sys.argv: print('CUBIERTO', cubre.most_common(200)); print('OMITIDO', fuera.most_common(200))
print('NUEVAS', sum(hechas.values()), hechas.most_common(200))
for b in s.bl.values():
    if b['cls'] == 1 and re.search(r'm_Name: "?RA ', b['body']): b['body'] = b['body'].replace('m_Layer: 0', f'm_Layer: {CAPA}', 1)
s.guarda(DESTINO); open(DESTINO + '.meta', 'w', newline='\n').write('fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % hashlib.md5(b'Centro_RA.unity').hexdigest())
E.guids.cache_clear(); print('referencias rotas', W.revisa(DESTINO))
