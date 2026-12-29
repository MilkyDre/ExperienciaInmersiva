"""Recorrido guiado de Centro_Planos: salas, paradas y trayectoria sobre la geometria real. python recorrido.py DIR_HORNEADO"""
import sys, os, json, heapq, hashlib, numpy as np
from scipy.ndimage import binary_dilation, distance_transform_edt
R = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..')); D = R + '/Assets/_Project/Data/'; W = sys.argv[1]; B = -3.55; H = .1
# id, nombre, piso, luz, rectangulos (x0, x1, t0, t1), parada (x, t), mirada (x, t, altura sobre el suelo)
S = [(0, 'Recepción', 2, 'natural', [(4.9, 9.2, 6.0, 11.0), (.3, 4.85, 2.2, 9.1)], (7.9, 9.6), (6.4, 7.0, 1.2)), (2, 'Recibidor', 2, 'natural', [(9.2, 14.3, 6.0, 11.0)], (13.0, 6.75), (10.4, 9.6, .9)), (11, 'Realidad aumentada y virtual', 2, 'iluminada', [(4.95, 14.2, 11.0, 13.5)], (12.9, 11.45), (9.4, 12.2, 1.2)),
     (3, 'Sala de aprendizaje', 2, 'iluminada', [(14.55, 25.8, .3, 4.75)], (15.9, 4.2), (21, 1.9, 1.0)), (15, 'Cowork', 2, 'natural', [(14.4, 25.8, 9.1, 13.5)], (15.0, 9.7), (21, 11.8, .9)), (12, 'Taller de fabricación', 2, 'iluminada', [(25.9, 35.35, .3, 4.75)], (29.3, 4.2), (28.0, .9, .9)), (10, 'Sala de innovación', 2, 'iluminada', [(25.9, 35.35, 9.0, 13.5)], (30.45, 9.6), (30.4, 12.6, .9)), (13, 'Escenario de exposición', 2, 'iluminada', [(35.45, 49.5, .3, 13.5)], (37.6, 8.4), (47, 6.8, 1.3)),
     (6, 'Recepción inmersiva y maqueta viva', 1, 'iluminada', [(1.9, 9.65, 2.0, 8.95)], (5.0, 4.45), (6.6, 5.6, .9)), (8, 'Bajo el mar', 1, 'oscura', [(9.8, 14.33, 4.7, 13.5)], (12.0, 8.0), (12.2, 12.4, 1.1)), (7, 'Sala de constelaciones', 1, 'oscura', [(14.47, 22.5, 9.2, 13.5)], (15.6, 11.9), (19.5, 11.4, 2.3)), (1, 'Galería holográfica', 1, 'semioscura', [(14.47, 22.5, 4.7, 9.1)], (18.2, 7.7), (17.3, 5.3, 1.3)), (5, 'Bahía pirata', 1, 'oscura', [(9.8, 13.95, .3, 4.6)], (12.0, 2.9), (11.6, .9, .9)), (4, 'Navega en barco', 1, 'oscura', [(13.95, 22.5, .3, 4.6)], (16.6, 2.3), (21, 2.4, 1.5)), (9, 'Hub de Innovación', 1, 'iluminada', [(22.65, 49.5, .3, 13.5)], (34.6, 6.6), (24, 6.4, 1.2))]
suelo = lambda f, x: B if f == 1 else (0. if x < 18 else min(.6, (x - 18) * .0785))
def libre(f):
    z = np.load(f'{W}/{"bajo" if f == 1 else "alto"}.npz'); P = z['P'][:, :3]; T = z['T']; c = np.concatenate([P[T].mean(1), P[np.unique(T)]]); y0 = B if f == 1 else np.clip((c[:, 0] - 18) * .0785, 0, .6); h = c[:, 1] - y0
    k = (h > .32) & (h < 1.75); G = np.zeros((500, 139), bool); G[np.clip((c[k, 0] / H).astype(int), 0, 499), np.clip((-c[k, 2] / H).astype(int), 0, 138)] = True
    if f == 2:
        for a, b, c_, e in ((26.6, 27.6, 4.5, 5.1), (26.6, 27.6, 8.75, 9.25)): G[int(a / H):int(b / H), int(c_ / H):int(e / H)] = False      # puertas de vidrio que el recorrido original ya cruza
    return distance_transform_edt(~G) * H
def camino(d, a, b, r=.24):
    ia, ib = [tuple(int(v / H) for v in p) for p in (a, b)]; Q = [(0, ia)]; g = {ia: 0}; de = {}
    while Q:
        _, u = heapq.heappop(Q)
        if u == ib: break
        for dx in (-1, 0, 1):
            for dz in (-1, 0, 1):
                v = (u[0] + dx, u[1] + dz)
                if v == u or not (0 <= v[0] < 500 and 0 <= v[1] < 139) or d[v] < r: continue
                c = g[u] + np.hypot(dx, dz) * (1 + 1.2 * max(0, .7 - d[v]))
                if c < g.get(v, 1e9): g[v] = c; de[v] = u; heapq.heappush(Q, (c + np.hypot(v[0] - ib[0], v[1] - ib[1]), v))
    if ib not in de: return None
    L = [ib]
    while L[-1] != ia: L.append(de[L[-1]])
    P = (np.array(L[::-1]) + .5) * H; P[0], P[-1] = a, b
    for _ in range(12): Z = P.copy(); Z[1:-1] = (P[:-2] + 2 * P[1:-1] + P[2:]) / 4; ok = np.array([d[int(x / H), int(t / H)] >= r - .04 for x, t in Z]); P[ok] = Z[ok]
    s = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))]); n = max(2, int(s[-1] / .4) + 1); q = np.linspace(0, s[-1], n); return np.stack([np.interp(q, s, P[:, 0]), np.interp(q, s, P[:, 1])], 1)
def main():
    base = json.load(open(D + 'centro_layout.json')); fi = json.load(open(D + 'centro_info.json')); d = {1: libre(1), 2: libre(2)}; ruta = []; leg = 0; S[:] = [(*s[:5], list(s[5]), s[6]) for s in S]; cortes = []; previa = None
    r3 = lambda v: round(float(v), 3)
    for s in S:
        p = np.array(s[5]); f = s[2]; X, Y = np.meshgrid((np.arange(500) + .5) * H, (np.arange(139) + .5) * H, indexing='ij'); ok = d[f] >= .36
        ok &= np.any([(X > a + .45) & (X < b - .45) & (Y > c + .45) & (Y < e - .45) for a, b, c, e in s[4]], 0); q = np.where(ok, np.hypot(X - p[0], Y - p[1]), 99); i = np.unravel_index(q.argmin(), q.shape); assert q[i] < 1.3, (s[1], q[i])
        if q[i] > .15: p = np.array([X[i], Y[i]])
        s[5][:] = [float(p[0]), float(p[1])]; print(s[1], p.round(2), 'movida %.2f' % q[i])
        C = next((c for c in (camino(d[f], previa[0], p, r) for r in (.24, .18, .1)) if c is not None), None) if previa and previa[1] == f else None
        if previa and C is None: leg += 1; cortes.append(s[1])
        if C is not None: ruta += [dict(x=r3(x), z=r3(t), y=r3(suelo(f, x)), floor=f, stop=-1, leg=leg) for x, t in C[1:-1]]
        ruta.append(dict(x=r3(p[0]), z=r3(p[1]), y=r3(suelo(f, p[0])), floor=f, stop=s[0], leg=leg)); previa = (p, f)
    print('cortes', cortes, 'puntos', len(ruta))
    for s in S:
        x, t = s[5]; assert any(a + .4 <= x <= b - .4 and c + .4 <= t <= e - .4 for a, b, c, e in s[4]), s[1]
    base.update(notes='Distribución de los planos 2026 (Piso 1 y Piso -1). Generado por tools/planos/recorrido.py sobre la escena Centro_Planos.', route=[s[0] for s in S], path=ruta, floors=[dict(id=1, name='Piso -1', y=B), dict(id=2, name='Piso 1', y=0.)],
        rooms=[dict(id=i, name=n, kind='route', lighting=l, rects=[dict(x0=a, x1=b, z0=c, z1=e) for a, b, c, e in q], zones=[], hallOverlaps=[], note='', hasAnchor=True, anchorX=p[0], anchorZ=p[1], hasLook=True, lookX=m[0], lookZ=m[1], lookY=m[2], floor=f) for i, n, f, l, q, p, m in S])
    F = {s['id']: s for s in fi['salas']}; c = lambda i, **k: F[i].update(k)
    c(2, titulo='Recibidor', queSeHace='Punto de encuentro con sofás, butacas y puffs para esperar, conversar y compartir antes de entrar a las salas.', tecnologia='Conexión a internet y mesas altas con enchufes.', resguardos=['Paso despejado hacia todas las salas', 'Mobiliario estable y sin cantos vivos'])
    c(11, titulo='Realidad aumentada y virtual', tecnologia='Cuatro pilares con visores Oculus, cada uno con su zona marcada en el piso, y estación de carga.', resguardos=['Visores solo desde la edad mínima que indica el fabricante', 'Sesiones cortas con pausa', 'Un monitor por zona y área libre con borde marcado'])
    c(7, titulo='Sala de constelaciones', queSeHace='Los jóvenes se sientan en puffs y cojines bajo un cielo estrellado. Al tocar las estrellas se dibujan constelaciones como la Cruz del Sur y Orión.')
    c(3, titulo='Sala de aprendizaje'); c(10, titulo='Sala de innovación', queSeHace='Trabajo en equipo para diseñar, programar y crear proyectos y videojuegos propios.', tecnologia='Mesas de equipo, computadores para diseño y desarrollo, y pantallas.')
    c(12, titulo='Taller de fabricación'); c(13, titulo='Escenario de exposición'); c(6, titulo='Recepción inmersiva y maqueta viva'); c(1, titulo='Galería holográfica')
    F[9] = dict(id=9, titulo='Hub de Innovación', queSeHace='Acceso por Melgarejo: escenario con auditorio, zona de descanso, café, mesas de trabajo y salas de reuniones.', tecnologia='Pantallas de escenario, audio y puestos de trabajo con computador.', resguardos=['Pasillos despejados hacia las salidas', 'Canto del escenario iluminado', 'Mobiliario estable y sin cantos vivos'], edad='12 a 25 años')
    fi['salas'] = [F[s[0]] for s in S]
    for n, j in (('centro_planos_layout', base), ('centro_planos_info', fi)):
        json.dump(j, open(D + n + '.json', 'w', encoding='utf8', newline='\n'), ensure_ascii=False, indent=1); open(D + n + '.json.meta', 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {hashlib.md5(n.encode()).hexdigest()}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
if __name__ == '__main__': main()
