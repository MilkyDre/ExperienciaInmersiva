"""Genera Assets/_Project/Scenes/Centro_Planos.unity a partir de Centro_Tour.unity segun los planos nuevos (piso 1 y piso -1).
x: metros desde Aldunate (0) a Melgarejo (49,8). t: metros hacia abajo en el plano (0 a 13,8) = -Z de Unity.
El edificio IFC no se toca: ya coincide con los planos. Cambian tabiques, mobiliario y la posicion de las experiencias.
Uso: python3 tools/planos/distribucion.py"""
import os, sys, re, hashlib, numpy as np
sys.path.insert(0, os.path.dirname(__file__))
import escena as E, escritura as W
A = E.ROOT + '/Assets/_Project/'; ORIGEN, DESTINO, MALLAS = A + 'Scenes/Centro_Tour.unity', A + 'Scenes/Centro_Planos.unity', A + 'Art/Models/Planos/Planos.asset'
B, TECHO, ALTO = -3.55, -.34, .6                   # piso -1, cielo del piso -1, sector elevado del piso 1
GUID_MALLAS = hashlib.md5(b'Centro_Planos/Planos.asset').hexdigest(); GUID_ESCENA = hashlib.md5(b'Centro_Planos.unity').hexdigest()
s = W.Escena(ORIGEN, (A + 'Scenes/Tour.unity', A + 'Scenes/Centro_IFC.unity')); mallas = {}; g = None
CHOCAN = {}          # (piso, x0, x1, t0, t1) de todo lo que ocupa suelo; lo usan las colisiones y la ruta
ocupado = []

# ---------------------------------------------------------------- utilidades
def y_alto(x): return 0. if x < 18 else (ALTO if x > 25.65 else (x - 18) * .0785)
@__import__('functools').lru_cache(None)
def medidas(clave):
    src = s.G[E.guid(E.field(s.molde[clave], 'm_SourcePrefab'))]
    it = E.model_items(src, {}, np.eye(4), '')[0] if src.lower().endswith('.fbx') else E.read(src)['items']
    V = np.concatenate([i['mesh']['v'] @ i['M'][:3, :3].T + i['M'][:3, 3] for i in it]); return V.min(0), V.max(0)
SIN_CHOQUE = ('persona', 'alfombra', 'foco', 'macetero', 'cercha', 'ducto', 'luminaria', 'panel_pantalla')
def m(clave, x, t, mira=0, esc=1, mats=None, y=None, piso=None, choca=None):
    """mira: hacia donde da el frente. 0 = arriba en el plano, 90 = Melgarejo, 180 = abajo, 270 = Aldunate"""
    piso = piso or PISO; y0 = (B if piso == 1 else y_alto(x)) if y is None else y
    s.modelo(clave, x, y0, t, mira, g, esc, mats)
    lo, hi = medidas(clave); e = np.broadcast_to(esc, 3); c, sn = np.cos(np.radians(mira)), np.sin(np.radians(mira))
    P = np.array([(a * e[0] * c + b * e[2] * sn, -a * e[0] * sn + b * e[2] * c) for a in (lo[0], hi[0]) for b in (lo[2], hi[2])]); x0, x1, t0, t1 = x + P[:, 0].min(), x + P[:, 0].max(), t - P[:, 1].max(), t - P[:, 1].min()
    if choca if choca is not None else not clave.startswith(SIN_CHOQUE):
        ocupado.append((piso, x0, x1, t0, t1, y0 + lo[1] * e[1], y0 + hi[1] * e[1]))
        if not clave.startswith('silla'): s.choque('Colisión ' + clave, x0, x1, y0, y0 + hi[1] * e[1], t0, t1, COL)
def caja(nombre, x0, x1, y0, y1, t0, t1, mat, choca=True, sombras=1, piso=None):
    if choca: ocupado.append((piso or PISO, x0, x1, t0, t1, y0, y1))
    return s.caja(nombre, x0, x1, y0, y1, t0, t1, mat, g, choca, sombras)
def muro(eje, c, a, b, puertas=(), mat='Mod_Grafito', e=.14, y0=B, y1=-.30, alto=2.3, nombre='Tabique'):
    """eje 't': muro a lo largo de x en t=c; eje 'x': a lo largo de t en x=c. puertas: [(desde, hasta)]"""
    def cj(n_, p, q, u, v, ch=True):
        if q - p > .01: caja(n_, *((p, q, u, v, c - e / 2, c + e / 2) if eje == 't' else (c - e / 2, c + e / 2, u, v, p, q)), mat, ch)
    p = a
    for d0, d1 in sorted(puertas): cj(nombre, p, d0, y0, y1); cj('Dintel', d0, d1, y0 + alto, y1, False); p = d1
    cj(nombre, p, b, y0, y1)
    for d0, d1 in puertas:          # marco luminoso de cada entrada
        for q in (d0 + .012, d1 - .012): cj_ = ((q - .012, q + .012, y0, y0 + alto, c - e / 2 - .012, c + e / 2 + .012) if eje == 't' else (c - e / 2 - .012, c + e / 2 + .012, y0, y0 + alto, q - .012, q + .012)); caja('Marco de luz', *cj_, 'Mod_Led_cian', False, 0)
        caja('Marco de luz', *((d0, d1, y0 + alto - .024, y0 + alto, c - e / 2 - .012, c + e / 2 + .012) if eje == 't' else (c - e / 2 - .012, c + e / 2 + .012, y0 + alto - .024, y0 + alto, d0, d1)), 'Mod_Led_cian', False, 0)
def vidrio(eje, c, a, b, puertas=(), y0=B, y1=-.30):
    p = a
    for d0, d1 in sorted(puertas) + [(b, b)]:
        if d0 - p > .05:
            n_ = max(1, round((d0 - p) / 1.2)); w = (d0 - p) / n_
            caja('Mampara de vidrio', *((p, d0, y0 + .06, y1 - .06, c - .012, c + .012) if eje == 't' else (c - .012, c + .012, y0 + .06, y1 - .06, p, d0)), 'Mod_Vidrio', True, 0)
            for k in range(n_ + 1): q = p + k * w; caja('Perfil', *((q - .02, q + .02, y0, y1, c - .03, c + .03) if eje == 't' else (c - .03, c + .03, y0, y1, q - .02, q + .02)), 'Mod_Negro', False)
        p = d1
    for u, v in ((y0, y0 + .06), (y1 - .06, y1)):
        for q0, q1 in zip([a] + [d[1] for d in sorted(puertas)], [d[0] for d in sorted(puertas)] + [b]) if u == y0 else [(a, b)]: caja('Perfil', *((q0, q1, u, v, c - .03, c + .03) if eje == 't' else (c - .03, c + .03, u, v, q0, q1)), 'Mod_Negro', False)
def malla(nombre, V, N, U, T, mat, sombras=0):
    V, N, U, T = np.array(V, float), np.array(N, float), np.array(U, float), np.array(T, int)
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; inv = (np.cross(b - a, c - a) * N[T[:, 0]]).sum(1) < 0; T[inv] = T[inv][:, [0, 2, 1]]
    i = 4300000000000000 + len(mallas) + 1; mallas[i] = (nombre, V, N, U, T); return s.malla(nombre, '{fileID: %d, guid: %s, type: 2}' % (i, GUID_MALLAS), mat, g, sombras=sombras)
def piso(nombre, x0, x1, t0, t1, y, mat, abajo=False):
    return malla(nombre, [(x0, y, -t0), (x1, y, -t0), (x1, y, -t1), (x0, y, -t1)], [(0, -1 if abajo else 1, 0)] * 4, [(x0, t0), (x1, t0), (x1, t1), (x0, t1)], [(0, 1, 2), (0, 2, 3)], mat)
def piel(nombre, x0, t0, x1, t1, y0, y1, mat, hacia, u0=0, paso=None):
    """Superficie vertical con uv en metros (proyecciones y tablas)."""
    L = float(np.hypot(x1 - x0, t1 - t0)); return malla(nombre, [(x0, y0, -t0), (x1, y0, -t1), (x1, y1, -t1), (x0, y1, -t0)], [(hacia[0], 0, -hacia[1])] * 4, [(u0, 0), (u0 + L, 0), (u0 + L, y1 - y0), (u0, y1 - y0)], [(0, 1, 2), (0, 2, 3)], mat)
def listones(x0, x1, t, y0, y1, frente, mat='Mod_Roble_liston', paso=.09, ancho=.045, prof=.035, fondo='Mod_Fieltro_oscuro', eje='t'):
    """Muro de listones de madera en una sola malla. frente: +1 mira hacia t mayor (o x mayor), -1 al reves"""
    V, N, U, T = [], [], [], []
    def quad(P, nn, w, h):
        k = len(V); V.extend(P); N.extend([nn] * 4); U.extend([(0, 0), (w, 0), (w, h), (0, h)]); T.extend([(k, k + 1, k + 2), (k, k + 2, k + 3)])
    tr = (lambda a, y, d: (a, y, -(t + frente * d))) if eje == 't' else (lambda a, y, d: (t + frente * d, y, -a))
    nf = (0, 0, -frente) if eje == 't' else (frente, 0, 0); nl = (1, 0, 0) if eje == 't' else (0, 0, -1)
    quad([tr(x0, y0, 0), tr(x1, y0, 0), tr(x1, y1, 0), tr(x0, y1, 0)], nf, x1 - x0, y1 - y0); kf = len(T)
    malla(('Fondo ' if 1 else '') + 'listones', V, N, U, T, fondo, 1); V, N, U, T = [], [], [], []
    for a in np.arange(x0 + paso / 2, x1 - ancho / 2, paso):
        a0, a1 = a - ancho / 2, a + ancho / 2
        quad([tr(a0, y0, prof), tr(a1, y0, prof), tr(a1, y1, prof), tr(a0, y1, prof)], nf, ancho, y1 - y0)
        quad([tr(a0, y0, 0), tr(a0, y0, prof), tr(a0, y1, prof), tr(a0, y1, 0)], tuple(-np.array(nl)), prof, y1 - y0); quad([tr(a1, y0, 0), tr(a1, y0, prof), tr(a1, y1, prof), tr(a1, y1, 0)], nl, prof, y1 - y0)
    malla('Listones', V, N, U, T, mat, 1)
luces = []
def luz(x, t, inten, alcance, color=(1, .93, .82), y=-.75): luces.append(s.luz('Luz', x, y, t, color, inten, alcance, g))
def linea(x0, x1, t0, t1, y=TECHO, mat='Mod_Led'):
    """Luminaria lineal empotrada en el cielo"""
    caja('Luminaria', x0, x1, y - .03, y, t0, t1, mat, False, 0)
def texto(tx, x, y, t, mira, alto=.03, color=(158, 238, 255)): s.rotulo(tx, x, y, t, (mira + 180) % 360, g, alto, color)
def grupo(nombre):
    global g; g = s.grupo(nombre, RAIZ)
def plantas(*l):
    for x, t, e in l: m('potted_plant_02', x, t, (x * 97) % 360, e)
def puffs(*l, a=0):
    for k, (x, t) in enumerate(l): m(('puff', 'puff_b')[(k + a) % 2], x, t, (k * 47) % 360, 1.35)
def cojines(*l):
    for k, (x, t) in enumerate(l): m('cojin_0', x, t, (k * 33) % 90, 1, {0: ('Mod_Tela_arena', 'Mod_Tela_salvia', 'Mod_Plastico_terracota', 'Util_Tela_azul')[k % 4]})
for k in list(s.molde):
    if k.startswith('cojin_0.9'): s.molde['cojin_0'] = s.molde[k]

RAIZ = s.grupo('Planos_2026'); COL = s.grupo('Colisiones', RAIZ)
# ================================================================ LIMPIEZA
s.quita(1577558797)                                            # tabiques, luces y rotulos anteriores del piso -1
for t_ in (836302638, 1283732457, 1221037868, 1415084562): s.quita(t_)          # fondo galeria y rotulos sueltos
for t_ in (1007439015, 1369075965, 1339123243, 852316358, 415344772, 1237929339, 817499410): s.quita(t_)   # paneles y telones que quedaban a medio muro
for t_ in (503908847, 1878023145, 1382751476, 738974344, 2019614073): s.quita(t_)   # pisos y cielos proyectados: se rehacen al tamano nuevo
for t_ in (214775523, 564655004, 968654855, 1437490035, 1545848647, 1700035228, 2079422082): s.vacia(t_)     # muebles del piso superior que cambian de sala
for t_ in (1006740103, 130952799, 143913574, 1571641296): s.quita(t_)
for t_ in (940751010, 1620939096, 1251914345, 263881887, 1364266345): s.quita(t_)       # muros sueltos de listones entre agora y aula
for p in (6172523, 553344681, 647765833, 1005322168, 1362041002, 1717265276): s.quita_prefab(p)

# ================================================================ PISO -1 (nivel Melgarejo)
PISO = 1
grupo('Piso -1 · Tabiques')
muro('t', 4.65, 9.79, 22.52, [(14.75, 16.65)])                              # entre Espacio 4 y Espacios 1-3
muro('x', 9.72, 1.98, 10.22, [(2.2, 4.2), (5.9, 7.9)])                      # hall / Espacios 4 y 1
muro('x', 14.40, 4.72, 13.48, [(11.2, 13.1)])                              # Espacio 1 / Espacios 2 y 3
muro('t', 9.15, 14.47, 22.52, [(14.75, 16.65)])                             # Espacio 3 / Espacio 2
muro('t', 9.0, 2.25, 9.65, [(3.6, 4.6), (8.2, 9.5)], 'Mod_Muro_blanco')       # hall / bodega y banos
caja('Bodega fondo', 4.65, 4.75, B, -.6, 9.07, 10.2, 'Mod_Muro_blanco')
muro('x', 44.8, 9.3, 13.48, [(9.5, 10.5)], 'Mod_Muro_blanco'); muro('t', 9.22, 44.8, 49.45, [(45.1, 46.3)], 'Mod_Muro_blanco')
vidrio('t', 9.15, 35.3, 44.75, [(35.8, 36.8), (43.4, 44.4)]); vidrio('x', 35.3, 9.3, 13.48); vidrio('x', 40.05, 9.3, 13.48)
# --- interior oscuro de los espacios inmersivos
grupo('Piso -1 · Cielos y pieles')
for n_, x0, x1, t0, t1 in (('Espacio 1', 9.8, 14.32, 4.73, 13.47), ('Espacio 3', 14.48, 22.5, 4.73, 9.07), ('Espacio 4', 9.8, 22.5, .32, 4.57)): piso('Cielo negro ' + n_, x0, x1, t0, t1, -.325, 'Mod_Cielo_grafito', True)

# --- Espacio 1: Bajo el mar
def sala(nombre, x0, x1, t0, t1, mat, vanos, y0=B + .02, y1=-.36, alto=2.33):
    """Proyecciones en las cuatro paredes, abriendo los vanos. vanos: {lado: [(a, b)]} con lados N S O E"""
    u = 0
    for lado, (xa, ta, xb, tb), h in (('N', (x0, t0, x1, t0), (0, 1)), ('E', (x1, t0, x1, t1), (-1, 0)), ('S', (x1, t1, x0, t1), (0, -1)), ('O', (x0, t1, x0, t0), (1, 0))):
        hor = lado in 'NS'; v = sorted(vanos.get(lado, [])); ini, fin = (xa, xb) if hor else (ta, tb); sg = 1 if fin > ini else -1; p = ini
        for a, b in (v if sg > 0 else [(q, p_) for p_, q in reversed(v)]) + [(fin, fin)]:
            if abs(a - p) > .02: piel('Proyección ' + nombre, *((p, ta, a, ta) if hor else (xa, p, xa, a)), y0, y1, mat, h, u + abs(p - ini))
            if a != b:
                L = abs(b - a); k = u + abs(a - ini); P = [(a, ta), (b, ta)] if hor else [(xa, a), (xa, b)]
                malla('Proyección ' + nombre, [(P[0][0], B + alto, -P[0][1]), (P[1][0], B + alto, -P[1][1]), (P[1][0], y1, -P[1][1]), (P[0][0], y1, -P[0][1])], [(h[0], 0, -h[1])] * 4, [(k, B + alto - y0), (k + L, B + alto - y0), (k + L, y1 - y0), (k, y1 - y0)], [(0, 1, 2), (0, 2, 3)], mat)
            p = b
        u += abs(fin - ini)
sala('Bajo el mar', 9.81, 14.31, 4.74, 13.46, 'Ref_Oceano', {'O': [(5.86, 7.94), (10.3, 13.46)], 'E': [(11.16, 13.14)]})
piel('Proyección Bajo el mar', 9.81, 13.46, 9.81, 10.3, B + .02, -.36, 'Ref_Oceano', (1, 0), 23)
piso('Piso océano', 9.8, 14.32, 4.73, 13.47, B + .012, 'Ref_Causticas')
s.corre(506626230, 0, 0); s.coloca(457379665, 10.45, None, 12.85); s.coloca(1996308221, 11.25, None, 13.05); s.coloca(460574966, 13.72, None, 5.35)
s.pon(599099515, 'bounds', '{x: 9.9, y: 14.3, z: 4.8, w: 13.4}'); s.pon(599099515, 'fishCount', '60')
g_ = g; grupo('Piso -1 · Espacio 1 Bajo el mar')
cojines((10.55, 9.3), (11.5, 9.0), (12.5, 9.35), (13.45, 9.1), (10.9, 10.4), (12.0, 10.5), (13.1, 10.35)); puffs((10.3, 8.35), (13.75, 8.3), (13.8, 10.0), (10.3, 5.2), (13.0, 5.15), (12.4, 5.1))
luz(12.05, 6.9, 2.2, 6.5, (.35, .85, 1)); luz(12.05, 11, 2.2, 6.5, (.3, .75, 1))
m('persona_publico3', 10.3, 8.35, 90); m('persona_visita2', 12.7, 7.0, 250); m('persona_publico1', 13.75, 8.3, 270)
texto('ESPACIO 1 · BAJO EL MAR', 9.63, -1.02, 6.9, 270, .021); texto('ESPACIO 4 · NAVEGA EN BARCO', 9.63, -1.02, 3.2, 270, .02)

# --- Espacio 2: Cielo de Elqui
grupo('Piso -1 · Espacio 2 Cielo de Elqui')
sala('Cielo de Elqui', 14.49, 22.49, 9.24, 13.46, 'Ref_Constelaciones', {'N': [(14.71, 16.69)], 'O': [(11.16, 13.14)]})
piso('Cielo de estrellas', 14.48, 22.5, 9.23, 13.47, -.34, 'Ref_Constelaciones', True); piso('Piso Elqui', 14.48, 22.5, 9.23, 13.47, B + .012, 'Mod_Alfombra')
s.corre(336986911, 1.1, 0)
s.pon(1460324549, 'bounds', '{x: 14.5, y: 22.5, z: 9.2, w: 13.5}'); s.pon(1460324549, 'orionCenter', '{x: 17.2, y: 11.4}'); s.pon(1460324549, 'cruzCenter', '{x: 20.2, y: 11.4}')
cojines((17.6, 10.3), (18.6, 10.25), (19.6, 10.3), (20.6, 10.25), (18.1, 11.4), (20.1, 11.45), (21.4, 11.2)); puffs((16.9, 11.5), (21.7, 10.1), (22.0, 12.3), (15.2, 10.0), (17.1, 9.75))
m('persona_visita1', 18.0, 12.75, 170); luz(18.5, 11.4, 2.2, 7, (.55, .65, 1)); luz(15.6, 10.4, .8, 4, (.6, .7, 1)); texto('ESPACIO 2 · CIELO DE ELQUI', 15.7, -1.02, 9.05, 0, .022)

# --- Espacio 3: Galeria holografica y arenero
grupo('Piso -1 · Espacio 3 Galería holográfica')
s.corre(1273015720, 4.75, .05); s.pon(1273015719, 'bounds', '{x: 14.5, y: 22.5, z: 4.7, w: 9.1}')
s.coloca(18376386, -.2, None, None)
listones(17.0, 20.15, 4.725, B, -.36, 1); listones(17.0, 22.48, 9.075, B, -.36, -1, 'Mod_Roble_oscuro_veta')
piel('Muro cálido', 22.495, 4.73, 22.495, 9.07, B, -.36, 'Ref_MuroCalido', (-1, 0)); piel('Muro cálido', 14.485, 4.73, 14.485, 9.07, B, -.36, 'Ref_MuroCalido', (1, 0))
piso('Tablas galería', 14.48, 22.5, 4.73, 9.07, B + .012, 'Mod_Tablas_oscuras')
puffs((16.9, 6.6), (17.7, 6.75), (18.5, 6.6), (19.3, 6.75)); m('butaca', 21.7, 6.5, 300); m('butaca', 21.75, 7.8, 250); m('mesa_centro', 20.9, 7.2, 20, .8); plantas((22.0, 8.6, 1.4), (14.95, 5.1, 1.3))
m('persona_publico2', 17.7, 6.75, 0); m('persona_publico5', 19.3, 6.75, 0); m('persona_visita1', 19.55, 5.75, 300); puffs((15.1, 8.3), (15.9, 8.45))
luz(16.8, 6.4, 3.4, 6, (.85, .94, 1)); luz(20.4, 6.6, 3.8, 6, (1, .88, .72)); luz(18.6, 8.1, 2.6, 5, (1, .9, .75)); luz(21.4, 5.6, 2.2, 4)
texto('ESPACIO 3', 15.7, -1.02, 9.26, 180); texto('GALERÍA HOLOGRÁFICA', 17.95, -.72, 4.80, 180, .026)

# --- Espacio 4: Navega en barco + muelle pirata
grupo('Piso -1 · Espacio 4 Navega en barco')
DX, DT = -17.6, -6.87; s.corre(971101047, DX, DT); CX, CT = 36.4 + DX, 9.3 + DT
s.pon(1071506984, 'deck', W.q4((CX, -CT, 1.9, 1.3)))
s.quita(2096060358)
def cambia_malla(tid, V, N, U, T, nombre):
    go = E.fid(E.field(s.bl[tid]['body'], 'm_GameObject')); V, N, U, T = np.array(V, float), np.array(N, float), np.array(U, float), np.array(T, int)
    a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; inv = (np.cross(b - a, c - a) * N[T[:, 0]]).sum(1) < 0; T[inv] = T[inv][:, [0, 2, 1]]
    i = 4300000000000000 + len(mallas) + 1; mallas[i] = (nombre, V, N, U, T)
    for c in s.comp[go]:
        if s.bl[c]['cls'] == 33: s.pon(c, 'm_Mesh', '{fileID: %d, guid: %s, type: 2}' % (i, GUID_MALLAS))
        if s.bl[c]['cls'] == 64: s._x(c)
    of, p = np.zeros(3), E.fid(E.field(s.bl[tid]['body'], 'm_Father'))
    while p: of += s.pos(p); p = E.fid(E.field(s.bl[p]['body'], 'm_Father'))      # los padres solo tienen traslacion
    s.pon(tid, 'm_LocalScale', '{x: 1, y: 1, z: 1}'); s.pon(tid, 'm_LocalRotation', '{x: 0, y: 0, z: 0, w: 1}'); s.pon(tid, 'm_LocalPosition', W.v3(-of))
def placa(x0, x1, t0, t1, y, ab): return [(x0, y, -t0), (x1, y, -t0), (x1, y, -t1), (x0, y, -t1)], [(0, -1 if ab else 1, 0)] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], [(0, 1, 2), (0, 2, 3)]
cambia_malla(166566020, *placa(13.9, 22.5, .32, 4.57, B + .012, False), 'Piso de agua'); cambia_malla(1491928915, *placa(9.8, 22.5, .32, 4.57, -.335, True), 'Cielo estrellado')
def panorama():
    """Pantalla envolvente: muro norte completo, fondo curvo y muro sur, con u en grados vistos desde el timon"""
    r = 1.15; X1, TA, TB = 22.44, .36, 4.53; P = [(x, TA) for x in np.linspace(9.82, X1 - r, 90)] + [(X1 - r + r * np.sin(a), TA + r - r * np.cos(a)) for a in np.linspace(0, np.pi / 2, 24)[1:]] + [(X1, t) for t in np.linspace(TA + r, TB - r, 20)[1:]] + [(X1 - r + r * np.cos(a), TB - r + r * np.sin(a)) for a in np.linspace(0, np.pi / 2, 24)[1:]] + [(x, TB) for x in np.linspace(X1 - r, 9.82, 90)[1:]]
    P = np.array(P); ex, et = CX, CT; az = np.degrees(np.unwrap(np.arctan2(P[:, 1] - et, P[:, 0] - ex)))   # t crece a la derecha de quien mira a Melgarejo
    y0, y1 = B + .03, -.37; V, N, U, T = [], [], [], []; vs = (0, (B + 2.36 - y0) / (y1 - y0), 1)
    for (x, t), a in zip(P, az):
        d = np.array([ex - x, 0, -(et - t)]); 
        nn = d / np.linalg.norm(d)
        for v in vs: V.append((x, y0 + v * (y1 - y0), -t)); N.append(nn); U.append((a, v))
    for k in range(len(P) - 1):
        xm = (P[k, 0] + P[k + 1, 0]) / 2; puerta = P[k, 1] > 4.5 and P[k + 1, 1] > 4.5 and 14.7 < xm < 16.7
        for f in (1,) if puerta else (0, 1): q = 3 * k + f; T += [(q, q + 3, q + 4), (q, q + 4, q + 1)]
    return V, N, U, T
cambia_malla(1593132412, *panorama(), 'Horizonte envolvente'); s.pon(1071506984, 'horizonV', W.n((-1.98 - (B + .03)) / (-.37 - B - .03))); s.pon(1071506984, 'verticalDegrees', '48')
for tid in s.hijos(1550522390)[0]:
    if tid not in (667379244, 1018467807, 1476635836, 1825646530): s.quita(tid)
for tid in s.hijos(1550522390)[0]: s.corre(tid, -3.9, -.75)      # consola del timonel, junto a la borda de popa
piso('Muelle', 9.8, 13.95, .32, 4.57, B + .03, 'Mod_Tablas_oscuras'); caja('Canto del muelle', 13.9, 14.02, B, B + .05, .36, 4.53, 'Barco_MaderaOscura', False)
for x, t in ((13.85, .75), (13.85, 4.15), (13.85, 2.45)):
    caja('Pilote', x - .07, x + .07, B, B + (.95 if t != 2.45 else .55), t - .07, t + .07, 'Barco_MaderaOscura')
for (x, t, h) in ((13.85, .75, .8), (13.85, 4.15, .8)): caja('Farol del muelle', x - .06, x + .06, B + .95, B + 1.13, t - .06, t + .06, 'Barco_Farol', False, 0)
for tid, x, t in ((1097786086, 10.25, .85), (1196455551, 10.9, .8), (1816954095, 10.5, 1.45), (1806944943, 11.75, .85)): s.coloca(tid, x, None, t)
s.pon(1665580992, 'bounds', '{x: 9.8, y: 13.8, z: 0.4, w: 4.55}')
piel('Tablas del muelle', 9.80, 4.57, 9.80, 4.27, B, -.36, 'Mod_Tablas_oscuras', (1, 0)); piel('Tablas del muelle', 9.80, 2.13, 9.80, .32, B, -.36, 'Mod_Tablas_oscuras', (1, 0))
puffs((12.6, .95), (13.15, 1.5), (11.0, 3.95), (11.75, 4.1), (12.5, 4.0), (13.2, 3.75)); cojines((12.4, 2.0), (12.6, 3.1))
m('persona_visita2', 13.35, 3.1, 95); luz(11.6, 2.45, 2.6, 5, (1, .75, .48), -1.1); luz(18.6, 2.4, 1.6, 6, (.55, .7, 1), -.9); luz(21, 2.4, .8, 4, (.5, .65, 1), -1.4)
texto('ESPACIO 4 · NAVEGA EN BARCO', 15.7, -1.02, 4.75, 180, .02)

# --- Hall del Espacio Inmersivo (recepcion por Aldunate)
grupo('Piso -1 · Recepción Espacio Inmersivo')
piso('Tablas hall', 1.9, 9.64, 2.0, 8.92, B + .012, 'Mod_Tablas')
listones(1.95, 9.6, 1.965, B, -.36, 1); listones(4.62, 8.15, 8.925, B, -.36, -1)
listones(4.25, 5.85, 9.64, B, -.36, -1, eje='x'); listones(7.95, 8.9, 9.64, B, -.36, -1, eje='x')
m('meson_recepcion', 3.35, 3.35, 180, mats=None); m('meson_recepcion', 5.15, 3.35, 180); m('panel_recepcion', 4.25, 2.05, 180, (1.0, 1.0, 1)); m('persona_recepcion', 3.5, 2.75, 180); m('silla_trabajo', 5.0, 2.7, 180)
s.corre(218500621, 6.55 - 20.3, 5.55 - 3.4 - .0); s.corre(248011034, 6.55 - 20.3, 5.55 - 3.4)
for f, v in (('bounds', '{x: 4.4, y: 8.8, z: 4.2, w: 7}'), ('boatCenter', '{x: 6.11, y: -2.6, z: -5.48}')): s.pon(218500622, f, v)
m('sofa_modular', 3.6, 8.35, 0); m('butaca', 2.55, 6.6, 60); m('mesa_centro', 3.75, 7.0, 10, .9); m('sofa_modular', 6.55, 8.35, 0); puffs((4.7, 6.9), (5.4, 7.45), (7.4, 7.35), (8.35, 7.6), (8.5, 4.6), (8.9, 5.3)); m('mesa_auxiliar', 5.05, 8.4, 0)
m('alfombra_redonda', 3.7, 7.0, y=B + .018); m('totem_directorio', 9.05, 2.75, 200, piso=1); plantas((2.3, 8.45, 1.5), (8.0, 8.45, 1.3), (9.2, 4.6, 1.2), (2.35, 2.5, 1.6), (7.0, 2.5, 1.5))
for t in (3.0, 5.5, 7.8): linea(2.4, 9.2, t - .03, t + .03)
for x, t in ((3.4, 4.0), (6.6, 4.2), (4.0, 7.2), (7.6, 7.2)): luz(x, t, 2.6, 6)
luz(1.0, 7, 1.6, 5); m('persona_visita1', 6.3, 6.75, 0); m('persona_visita2', 7.4, 6.8, 340)
caja('Friso recepción', 1.95, 9.6, -.98, -.325, 2.12, 2.2, 'Mod_Muro_blanco', False)      # tapa la viga y el muro coplanares
texto('ESPACIO INMERSIVO', 7.75, -1.15, 1.99 + .05, 180, .042, (255, 214, 150)); texto('BAÑOS', 8.85, -.98, 8.91, 0, .022); texto('BODEGA', 4.1, -.98, 8.91, 0, .022)
texto('MAQUETA VIVA DE LA BAHÍA', 6.55, -.9, 8.86, 0, .024)

# --- Hub de Innovacion (Melgarejo)
grupo('Piso -1 · Hub de Innovación')
piso('Tablas hub', 22.72, 49.45, 2.12, 9.1, B + .012, 'Mod_Tablas'); piso('Tablas hub', 22.72, 37.1, .32, 2.12, B + .012, 'Mod_Tablas'); piso('Alfombra auditorio', 26.3, 35.2, 3.2, 10.6, B + .02, 'Mod_Alfombra'); piso('Tablas hub', 22.72, 35.25, 9.1, 13.47, B + .012, 'Mod_Tablas')
piso('Alfombra reuniones', 35.35, 44.72, 9.2, 13.47, B + .012, 'Mod_Alfombra')
caja('Escenario', 22.72, 25.75, B, B + .36, .34, 13.46, 'Mod_Roble_oscuro'); piso('Tablas escenario', 22.72, 25.75, .34, 13.46, B + .365, 'Mod_Tablas'); caja('Luz del escenario', 25.752, 25.765, B + .30, B + .325, .36, 13.44, 'Mod_Led', False, 0)
for t in (4.2, 9.6): caja('Peldaño', 25.75, 26.1, B, B + .18, t - .8, t + .8, 'Mod_Roble_oscuro')
listones(.34, 4.6, 22.70, B + .36, -.36, 1, eje='x'); listones(9.35, 13.46, 22.70, B + .36, -.36, 1, eje='x'); piel('Fondo escenario', 22.70, 4.6, 22.70, 9.35, B + .36, -.36, 'Mod_Fieltro_oscuro', (1, 0))
for t in (5.3, 8.6): m('panel_pantalla', 22.72, t, 90, y=-1.75)
for k, t in enumerate((5.0, 6.35, 7.7)): m('sillon_charla', 23.9, t, 90 + (6.35 - t) * -8, y=B + .365, piso=1); m(f'persona_panel{k + 1}', 23.95, t, 90 + (6.35 - t) * -8, y=B + .365 + .02)
m('atril', 24.9, 9.0, 90, y=B + .365); m('mesa_auxiliar', 24.6, 5.7, y=B + .365); plantas(); m('potted_plant_02', 23.3, 1.2, 0, 1.6, y=B + .365); m('potted_plant_02', 23.3, 12.7, 90, 1.6, y=B + .365)
SV = ('silla_visita', 'silla_visita_b', 'silla_visita_c', 'silla_visita_d'); gente = 0
for c, x in enumerate((27.4, 28.4, 29.4, 30.4, 31.4)):
    for r in range(10 if c < 3 else 6):
        t = (3.9 if c < 3 else 5.2) + r * .66 
        if c < 3 and 4 <= r <= 4: continue        # pasillo central
        m(SV[(c + r) % 4], x, t, 270)
        if (c * 7 + r * 5) % 6 == 0: gente += 1; m(f'persona_publico{gente % 6 + 1}', x, t, 270)
for t, mir in ((1.0, 180), (12.95, 0)): m('sofa_modular', 33.4, t, mir); m('butaca', 31.7, t + (.9 if t < 5 else -.9), 90); m('butaca', 35.0 if t < 5 else 34.6, t + (1.3 if t < 5 else -1.5), 240 if t < 5 else 290); m('mesa_centro', 33.3, t + (1.35 if t < 5 else -1.35), 0); m('alfombra_redonda', 33.3, t + (1.3 if t < 5 else -1.3), y=B + .028)
puffs((32.2, 2.95), (34.4, 3.0), (29.9, 1.0), (29.2, 1.5), (30.0, 1.9), (32.4, 10.9), (34.3, 10.8), (28.0, 12.6), (28.8, 12.9), (29.5, 12.3), (28.4, 11.9)); m('mesa_centro', 29.2, 12.5, 40, .7)
listones(26.6, 36.9, .33, B, -.36, 1); listones(26.2, 35.1, 13.465, B, -.36, -1)
# bar y cocina
caja('Barra', 37.0, 43.6, B, B + 1.05, 2.45, 2.95, 'Mod_Roble'); caja('Cubierta de la barra', 36.9, 43.7, B + 1.05, B + 1.10, 2.38, 3.05, 'Mod_Blanco_mesa', False); caja('Barra lateral', 36.95, 37.45, B, B + 1.05, 2.12, 2.45, 'Mod_Roble')
piel('Muro cocina', 37.55, 2.10, 46.8, 2.10, B, -.36, 'Mod_Tapete_verde', (0, 1)); 
for y in (B + 1.45, B + 1.85): caja('Repisa', 38.2, 43.2, y, y + .03, 2.10, 2.32, 'Mod_Roble', False)
for k in range(22): x = 38.35 + k * .22; h = (.18, .24, .14, .21)[k % 4]; y = B + (1.48 if k % 3 else 1.88); caja('Frasco', x - .045, x + .045, y, y + h, 2.16, 2.26, ('Mod_Ceramica', 'Mod_Plastico_mostaza', 'Mod_Vidrio_ambar', 'Mod_Ceramica_terracota')[k % 4], False)
for k in range(8): m('taburete_alto', 37.5 + k * .8, 3.45, 0)
for x in (38.4, 40.3, 42.2): caja('Lámpara de barra', x - .11, x + .11, B + 1.95, B + 2.15, 2.62, 2.84, 'Mod_Naranja', False); caja('Cable', x - .006, x + .006, B + 2.15, -.32, 2.724, 2.736, 'Mod_Negro', False); luz(x, 2.75, .9, 3, (1, .85, .6), B + 1.85)
# mesas de trabajo
for i, x in enumerate((34.3, 36.75, 39.2, 41.65, 44.1)):
    for j, t in enumerate((5.15, 7.55)):
        if i == 0: continue
        m(('mesa_equipo', 'mesa_equipo_b')[(i + j) % 2], x, t, 0, (.72, 1, .8))
        for q, (dx, dt, y_) in enumerate(((-.45, -.85, 180), (.45, -.85, 180), (-.45, .85, 0), (.45, .85, 0))): m(('silla_trabajo', 'silla_trabajo_b')[(i + q) % 2], x + dx, t + dt, y_ + (i * 13 + q * 29) % 20 - 10)
        if (i + j) % 2: m(f'persona_laptop{1 + i % 2}', x - .45, t + .82, 0); m(f'persona_publico{(i + j) % 6 + 1}', x + .45, t - .82, 180)
# salas de reunion
for x0, x1, nm in ((35.45, 39.95, 'SALA DE REUNIONES 2'), (40.15, 44.7, 'SALA DE REUNIONES 1')):
    c = (x0 + x1) / 2 + .1; m('mesa_equipo', c, 11.45, 0, (1.05, 1, .95))
    for k in range(3): m('silla_trabajo', c - .95 + k * .95, 10.4, 180); m('silla_trabajo', c - .95 + k * .95, 12.5, 0)
    m('silla_trabajo_b', c - 1.75, 11.45, 90); m('silla_trabajo_b', c + 1.75, 11.45, 270)
    m('panel_pantalla_b', c, 13.46, 0, y=-1.85); texto(nm, c, -.62, 9.10, 0, .024); linea(x0 + .5, x1 - .5, 10.55, 10.61); linea(x0 + .5, x1 - .5, 12.3, 12.36); luz(c, 11.4, 2.6, 5.5)
# recepcion Melgarejo
m('meson_recepcion', 45.3, 3.7, 90); m('panel_recepcion', 46.0, 2.14, 180, (.6, 1, 1)); m('persona_recepcion', 44.6, 3.7, 90); m('sofa_modular', 48.75, 3.6, 270); puffs((47.6, 3.0), (47.5, 4.2)); plantas((49.0, 5.2, 1.5), (49.0, 2.6, 1.3), (45.3, 8.7, 1.3), (36.3, .8, 1.6), (26.6, 1.0, 1.7), (26.7, 12.8, 1.7), (35.0, 9.6, 1.2)); m('totem_directorio', 47.7, 8.7, 330)
listones(46.35, 49.4, 9.14, B, -.36, -1)
for t in (3.6, 5.15, 7.55, 8.8): linea(26.4, 48.8, t - .03, t + .03)
for t in (1.4, 11.9): linea(26.4, 34.8, t - .03, t + .03)
for x in (24.1,): linea(x - .03, x + .03, 1.2, 12.6)
for x, t in ((24.2, 4.8), (24.2, 8.2), (28.5, 5), (28.5, 9), (32, 7), (33, 1.9), (33, 12), (28.5, 1.8), (28.8, 12), (37.5, 6.3), (41, 6.3), (44.5, 6.3), (47.6, 4), (47.6, 7.5)): luz(x, t, 2.6, 6.5)
texto('HUB DE INNOVACIÓN', 22.76, -.72, 6.95, 90, .05, (255, 214, 150)); texto('BIENVENIDOS AL HUB', 46.0, -.75, 2.2, 180, .03, (255, 214, 150)); texto('CAFÉ', 40.7, -.8, 2.13, 180, .035, (255, 214, 150))

# ================================================================ PISO 1 (en Unity: "Piso 2")
PISO = 2
grupo('Piso 1 · Administración')
vidrio('x', 4.9, 6.1, 9.0, [(7.2, 8.3)], 0, 2.9)
for x, t, a in ((1.55, 3.3, 180), (3.55, 3.3, 180), (1.55, 7.6, 0), (3.4, 7.75, 0)): m('puesto_aula', x, t, a); m('silla_trabajo', x, t + (.8 if a == 180 else -.8), 0 if a == 180 else 180)
m('persona_laptop2', 1.55, 4.08, 0); m('gabinete', 2.5, 2.42, 180); m('gabinete', 1.1, 2.42, 180); m('mesa_cafe', 2.4, 5.6); m('silla_visita', 1.75, 5.6, 90); m('silla_visita_b', 3.05, 5.6, 270); plantas((.75, 5.6, 1.3), (4.4, 2.7, 1.4)); texto('ADMINISTRACIÓN', 4.96, 2.55, 6.7, 90, .022, (60, 60, 64))

grupo('Piso 1 · Recepción y recibidor')
m('panel_recepcion', 6.6, 6.12, 180); m('meson_recepcion', 6.6, 7.35, 180); m('persona_recepcion', 6.9, 6.72, 180); m('totem_directorio', 5.55, 10.9, 90)
piso('Tablas recibidor', 9.3, 14.2, 6.05, 9.05, .012, 'Mod_Tablas'); piso('Tablas recibidor', 4.95, 9.3, 6.05, 9.22, .012, 'Mod_Tablas')
listones(9.95, 14.35, 6.05, 0, 2.85, 1); s.coloca(98717800, 12.2, None, 6.13, 180)
# los cuatro pilares con los visores (realidad aumentada y virtual)
for k, x in enumerate((7.35, 9.4, 11.35, 13.35)):
    m('soporte_vr', x, 12.15, 0); piso('Aro', x - .75, x + .75, 11.4, 12.9, .016, 'Mod_Fieltro_oscuro'); caja('Aro de luz', x - .33, x + .33, .0, .035, 11.82, 12.48, 'Mod_Led_cian', False, 0)
    m('foco_cilindro', x, 12.15, y=3.38)
listones(6.3, 14.2, 13.46, 0, 2.85, -1, 'Mod_Roble_oscuro_veta'); s.coloca(1017538948, 9.2 + .0, None, 13.38, 0); texto('REALIDAD AUMENTADA Y VIRTUAL', 12.35, 2.2, 13.40, 0, .03, (158, 238, 255))
m('persona_visita1', 11.35, 11.35, 180); m('persona_guia', 10.3, 11.5, 150)
m('alfombra_redonda', 10.6, 8.55, y=.02); m('sofa_modular', 10.6, 9.75, 0); m('butaca', 9.2, 8.6, 90); m('butaca', 12.0, 8.55, 270); m('mesa_centro', 10.6, 8.6, 15, .85); puffs((13.2, 7.4), (13.75, 8.1), (13.1, 9.3), (13.7, 9.8), (8.0, 9.6), (7.4, 10.0)); m('persona_publico2', 9.2, 8.6, 90)
plantas((5.5, 13.0, 1.6), (13.85, 6.6, 1.4), (5.3, 9.5, 1.2), (8.2, 6.5, 1.2), (13.9, 11.0, 1.2)); m('estante_visores', 5.9, 13.2, 0)

grupo('Piso 1 · Sala de aprendizaje')
for x in (18.0, 19.95, 21.9, 23.85):
    for t in (1.45, 3.45):
        m('puesto_aula', x, t, 90)
        for d in (-.41, .41): m(('silla_trabajo', 'silla_trabajo_b')[int(x * 2) % 2], x + .74, t + d, 270)
for x, t, k in ((18.74, 1.04, 1), (18.74, 3.86, 2), (20.69, 1.86, 2), (20.69, 3.04, 1), (22.64, 1.04, 1), (24.59, 3.86, 2), (22.64, 3.86, 2)): m(f'persona_laptop{k}', x, t, 270)
m('pantalla_movil', 15.2, 2.3, 90); m('mesa_tablets', 15.45, 3.75, 90, .8); m('persona_guia', 16.2, 1.5, 100); m('mesa_robotica', 16.9, .95, 0, .85); plantas((25.2, .8, 1.5), (15.1, .8, 1.4)); texto('SALA DE APRENDIZAJE', 20.2, 2.75, 4.90, 180, .028, (40, 44, 48))

grupo('Piso 1 · Taller de fabricación')
for x in (26.75, 27.5, 28.25, 29.0): m('impresora', x, .72, 180)
m('banco_maker', 30.75, .78, 180); m('banco_maker_b', 33.3, .78, 180); m('gabinete', 35.1, 1.4, 270, .9); m('cortadora', 34.75, 2.75, 270); m('carro', 32.05, .95, 180, .9)
for x in (30.3, 31.2, 32.9, 33.7): m('taburete_alto', x, 1.62, 0)
for x, t in ((27.6, 2.75), (30.0, 3.0), (32.45, 2.9)):
    m('mesa_robotica', x, t, 20)
    for a in (20, 110, 200, 290): m('taburete', x + .86 * np.sin(np.radians(a)), t - .86 * np.cos(np.radians(a)), a)
m('persona_publico3', 27.6 + .86 * np.sin(np.radians(110)), 2.75 - .86 * np.cos(np.radians(110)), 290); m('persona_visita2', 30.3, 1.9, 0); m('persona_visita1', 28.0, 1.45, 10); s.coloca(746394305, 31.9, None, .38, 180); texto('TALLER DE FABRICACIÓN', 30.4, 3.0, 4.90, 180, .028, (40, 44, 48))
texto('IMPRESIÓN 3D', 27.9, 2.5, .36, 180, .035, (255, 170, 90))

grupo('Piso 1 · Cowork')
for t in (10.55, 12.45): linea(15.2, 24.8, t - .03, t + .03, y=2.78)
for x in (16.3, 20.0, 23.7): luz(x, 11.5, 3.6, 7, y=2.7)
listones(15.4, 24.9, 13.44, .75, 2.55, -1)
for i, x in enumerate((16.3, 20.0, 23.7)):
    for j, t in enumerate((10.55, 12.45)):
        y = y_alto(x); m(('mesa_equipo', 'mesa_equipo_b')[(i + j) % 2], x, t, 0, (.8, 1, .72))
        for q, (dx, dt, a) in enumerate(((-.5, -.74, 180), (.5, -.74, 180), (-.5, .74, 0), (.5, .74, 0))): m(('silla_trabajo', 'silla_trabajo_b')[(i + j) % 2], x + dx, t + dt, a + (q * 17 + i * 7) % 16 - 8, y=y) if not (i == 0 and j == 0 and q < 2) else None      # paso libre frente a la puerta de vidrio
m('persona_laptop1', 15.8, 11.26, 0); m('persona_laptop2', 20.5, 9.83, 180); m('persona_laptop1', 23.2, 13.16, 0); plantas((14.8, 13.0, 1.5), (25.2, 9.7, 1.4), (18.1, 13.1, 1.4), (21.85, 13.1, 1.4)); m('butaca', 25.0, 11.6, 270); texto('COWORK', 20.4, 2.75, 8.93, 0, .034, (40, 44, 48))

grupo('Piso 1 · Sala de innovación')
for x in (28.3, 32.6):
    m('mesa_equipo', x, 10.85, 0, (.95, 1, .9))
    for k in (-.85, 0, .85): m('silla_trabajo', x + k, 9.98, 180); m('silla_trabajo', x + k, 11.72, 0)
m('persona_publico4', 28.3, 9.98, 180); m('persona_laptop2', 29.15, 11.72, 0); m('persona_visita2', 30.45, 10.7, 90); m('persona_publico1', 32.6, 11.72, 0); m('persona_laptop1', 31.75, 9.98, 180)
for x, k in ((27.2, ''), (29.0, '_b'), (31.9, ''), (33.7, '_b')): m('puesto_gamer' + k, x, 12.95, 0); m('silla_gamer', x + .05, 12.15, 180)
puffs((30.1, 13.0), (30.65, 12.7), (35.0, 9.6), (35.0, 10.3)); plantas((26.3, 9.6, 1.4), (35.0, 13.0, 1.4)); texto('SALA DE INNOVACIÓN', 31.0, 3.35, 8.93, 0, .028, (40, 44, 48))

grupo('Piso 1 · Corredor')
for x, t in ((16.6, 6.9), (27.6, 6.9), (31.2, 6.9)):
    m('mesa_cafe', x, t, 0, (1.1, 1.08, 1.1))
    for a in (0, 90, 180, 270): m('taburete_alto', x + .78 * np.sin(np.radians(a)), t - .78 * np.cos(np.radians(a)), (a + 180) % 360)

grupo('Piso 1 · Escenario de exposición')
D = 1.5             # el escenario baja 1,5 m en el plano para quedar centrado como en el plano nuevo
expo = 1071301966
for pi in s.hijos(expo)[1]:
    b = s.bl[pi]['body']; nm = os.path.basename(s.G[E.guid(E.field(b, 'm_SourcePrefab'))])
    x = float(re.search(r'm_LocalPosition\.x\n\s+value: (.*)', b).group(1)); z = -float(re.search(r'm_LocalPosition\.z\n\s+value: (.*)', b).group(1))
    if nm.startswith(('persona_publico', 'silla_visita', 'persona_laptop', 'persona_guia', 'persona_visita', 'exhibidor', 'puff', 'mesa_cafe', 'potted', 'sofa', 'mesa_centro', 'alfombra', 'panel_pantalla_b')): s.quita_prefab(pi)
    elif nm.startswith(('escenario', 'panel_escenario', 'persona_panel', 'sillon_charla', 'mesa_auxiliar', 'atril')): s.corre_prefab(pi, 0, D)
piso('Tablas exposición', 37.85, 49.45, 8.9, 13.45, .612, 'Mod_Tablas')
gente = 0
for c, x in enumerate((39.55, 40.55, 41.55, 42.55, 43.55)):
    for r in range(8):
        t = 4.05 + r * .72 + (.35 if r > 3 else 0)
        if (abs(x - 40.1) < .62 and abs(t - 4.6) < .75) or (c == 0 and r in (0, 7)) or any(abs(x - px) < .55 and abs(t - pt) < .5 for px, pt in ((40.1, 9.15), (44.8, 9.15))): continue
        m(SV[(c + r) % 4], x, t, 90)
        if (c * 5 + r * 3) % 4 < 2: gente += 1; m(f'persona_publico{gente % 6 + 1}', x, t, 90)
for k, (x, t) in enumerate(((38.6, 11.3), (40.3, 12.7), (42.2, 11.3))): m('mesa_cafe' if k % 2 else 'mesa_cafe_b', x, t, 30 * k); [m('silla_visita' + v, x + .8 * np.sin(np.radians(a)), t - .8 * np.cos(np.radians(a)), (a + 180) % 360) for v, a in (('_b', 20), ('_c', 140), ('', 260))]
for k, (x, t) in enumerate(((46.0, 2.6), (47.3, 2.6), (48.5, 2.6), (43.9, 12.9), (45.1, 12.9))): m('exhibidor' + ('', '_b', '_c')[k % 3], x, t)
m('sofa_modular', 48.7, 11.6, 270); m('sofa_modular', 46.9, 13.0, 0); m('mesa_centro', 47.2, 11.6, 10); m('alfombra_redonda', 47.2, 11.7, y=.62); m('butaca', 46.0, 11.3, 90); puffs((47.3, 10.5), (48.1, 10.35), (45.9, 12.3)); m('panel_pantalla_b', 41.7, 13.45, 0, y=2.6)
m('persona_visita1', 46.6, 2.0, 190); m('persona_visita2', 45.0, 12.2, 180); m('persona_publico5', 46.9, 12.95, 0)
plantas((49.0, 4.4, 1.5), (49.0, 9.9, 1.4), (45.6, .8, 1.5), (49.0, 1.0, 1.5), (38.3, 13.0, 1.6)); texto('ESCENARIO DE EXPOSICIÓN', 41.7, 4.05, 13.44, 0, .045, (60, 60, 64))

# ================================================================ REFERENCIAS Y CIERRE
def lista_add(cid, campo, ids):
    b = s.bl[cid]; b['body'] = re.sub(r'(  ' + campo + r':)(?: \[\])?\n', lambda q: q.group(1) + '\n' + ''.join('  - {fileID: %d}\n' % i for i in ids), b['body'], count=1)
def mallas_asset():
    pl = next(b['body'] for b in E.blocks(A + 'Art/Models/Moderno/Terminaciones.asset')[1].values() if E.field(b['body'], 'm_Name') == 'Tablas RV'); out = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
    for i, (nombre, V, N, U, T) in mallas.items():
        V = V.astype('<f4'); n_ = len(V); tg = np.zeros((n_, 4), '<f4'); up = np.abs(N[:, 1]) > .5; tg[up] = (1, 0, 0, -1); w = ~up; tg[w, 0] = -N[w, 2]; tg[w, 2] = N[w, 0]; tg[w, 3] = -1
        lo, hi = V.min(0), V.max(0); ext = float((hi - lo).max()) or 1; U2 = ((V[:, [0, 2]] - lo[[0, 2]]) if up.all() else np.stack([np.linalg.norm(V[:, [0, 2]] - V[0, [0, 2]], axis=1), V[:, 1] - lo[1]], 1)) / ext
        D_ = np.concatenate([V, N.astype('<f4'), tg, U.astype('<f4'), U2.astype('<f4')], 1).astype('<f4'); big = n_ > 65535; I = T.reshape(-1).astype('<u4' if big else '<u2')
        b = pl; box = 'm_Center: %s\n%%sm_Extent: %s' % (W.v3((lo + hi) / 2), W.v3((hi - lo) / 2))
        for pat, val in ((r'm_Name: .*', 'm_Name: ' + W.yq(nombre)), (r'indexCount: \d+', f'indexCount: {len(I)}'), (r'vertexCount: \d+', f'vertexCount: {n_}'), (r'm_VertexCount: \d+', f'm_VertexCount: {n_}'), (r'm_IndexBuffer: \w*', 'm_IndexBuffer: ' + I.tobytes().hex() + 'y'), (r'm_IndexFormat: \d', f'm_IndexFormat: {int(big)}'), (r'm_DataSize: \d+', f'm_DataSize: {D_.nbytes}'), (r'_typelessdata: \w*', '_typelessdata: ' + D_.tobytes().hex())): b = re.sub(pat, lambda _: val, b, count=1)
        b = re.sub(r'm_Center: .*\n(\s+)m_Extent: .*', lambda q: box % q.group(1), b)
        out += '--- !u!43 &%d\n%s' % (i, b)
    os.makedirs(os.path.dirname(MALLAS), exist_ok=True); open(MALLAS, 'w', encoding='utf8', newline='\n').write(out)
    meta(MALLAS, GUID_MALLAS, 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 0\n')
def meta(ruta, guid, resto): open(ruta + '.meta', 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {guid}\n{resto}  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
if __name__ == '__main__':
    lista_add(1798275241, 'lights', luces); mallas_asset()
    for c, n in (('layoutJson', 'centro_planos_layout'), ('roomInfoJson', 'centro_planos_info')): s.pon(416959479, c, '{fileID: 4900000, guid: %s, type: 3}' % hashlib.md5(n.encode()).hexdigest())
    b = s.bl[933917386]; b['body'] = b['body'].rstrip('\n') + '\n  collect: 1\n'
    s.pon(3, 'm_LightingDataAsset', '{fileID: 0}'); s.guarda(DESTINO); meta(DESTINO, GUID_ESCENA, 'DefaultImporter:\n  externalObjects: {}\n')
    d = os.path.dirname(MALLAS); meta(d, hashlib.md5(b'Centro_Planos/dir').hexdigest(), 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    E.guids.cache_clear(); malos = W.revisa(DESTINO); print('referencias rotas:', malos[:10], len(malos)); print('mallas', len(mallas), 'luces', len(luces), 'bloques', len(s.bl), 'ocupado', len(ocupado))
    import json; json.dump([[float(a) for a in o] for o in ocupado], open(os.environ.get('OCUPADO', '/dev/null'), 'w'))
