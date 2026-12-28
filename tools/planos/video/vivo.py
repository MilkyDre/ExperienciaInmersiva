"""Lo que en Unity aparece al jugar: peces de Bajo el mar, figuras holograficas y constelaciones. Mismas medidas que los scripts del proyecto."""
import numpy as np, math
from PIL import Image
import escena as E, fbx_unity
rng = np.random.default_rng(5)
def rot(yaw): c, s = math.cos(yaw), math.sin(yaw); return np.array([[c, 0, s, 0], [0, 1, 0, 0], [-s, 0, c, 0], [0, 0, 0, 1.]])
def tras(x, y, z): M = np.eye(4); M[:3, 3] = x, y, z; return M
def normales(v, tri):
    n = np.zeros_like(v); f = np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]]); [np.add.at(n, tri[:, k], f) for k in range(3)]; return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
ESP = [((.14, .06), (.16, .36, .42), (.86, .9, .92), (.85, .75, .3), .30), ((.11, .055), (.1, .22, .4), (.9, .93, .96), (.55, .65, .75), .20), ((.17, .08), (.45, .22, .14), (.9, .68, .5), (.6, .3, .2), .32), ((.24, .05), (.98, .82, .12), (1, .93, .55), (.98, .78, .1), .20), ((.17, .085), (.98, .42, .06), (1, .6, .25), (.98, .45, .08), .14)]
def perfil(s): d = (s - .6) / (.68 if s < .6 else .42); k = math.sqrt(max(0, 1 - d * d)); return max(.18, k * .85 if s > .97 else k)
def pez(e):
    H, W = ESP[e][0]; v, uv, t = [], [], []
    def aleta(a, b, c): i = len(v); v.extend([a, b, c]); uv.extend([(.02, .3), (.02, .5), (.02, .8)]); t.append((i, i + 1, i + 2))
    for i in range(17):
        s = i / 16; k = perfil(s)
        for j in range(15): a = j / 14 * 2 * math.pi; v.append((math.sin(a) * W * k, math.cos(a) * H * k, s - .5)); uv.append((.06 + .94 * s, .5 + .5 * math.cos(a)))
    for i in range(16):
        for j in range(14): a = i * 15 + j; b = a + 15; t += [(a, a + 1, b), (b, a + 1, b + 1)]
    D = .7 if e == 3 else .45; aleta((0, H * perfil(.33) * .95, -.17), (0, H * perfil(.62) * .95, .12), (0, H * (1 + D), -.12))
    for q in (-1, 1): x = q * W * perfil(.72) * .9; aleta((x, -H * .15, .2), (x, -H * .45, .14), (x + q * W * 1.4, -H * .6, .02))
    cu = (v, uv, t); v, uv, t = [], [], []; r0, r1, ar, me, ab = (0, H * .22, .01), (0, -H * .22, .01), (0, H * 1.25, -.24), (0, 0, -.15), (0, -H * 1.25, -.24)
    for a in ((r0, me, ar), (r0, r1, me), (r1, ab, me)): i = len(v); v.extend(a); uv.extend([(.02, .5)] * 3); t.append((i, i + 1, i + 2))
    f = lambda v, uv, t: dict(v=np.array(v, float), uv=np.array(uv, float), tri=np.array(t), n=normales(np.array(v, float), np.array(t))); return f(*cu), f(v, uv, t)
def piel(e):
    _, lomo, pan, al, _ = ESP[e]; h, w = 64, 128; u, v = np.meshgrid((np.arange(w) + .5) / w, (np.arange(h) + .5) / h); k = np.clip((v - .3) / .5, 0, 1); k = (k * k * (3 - 2 * k))[..., None]; c = np.array(pan) * (1 - k) + np.array(lomo) * k; s = np.clip((u - .06) / .94, 0, 1)
    if e == 0: c[abs(v - .56) < .025] = .7 * np.array([.95, .85, .35]) + .06
    if e == 1: c[(abs(v - .62) < .05) & ((s * 9) % 1 < .35) & (s > .3) & (s < .85)] = np.array(lomo) * .5
    if e == 2: c[(abs(np.sin(s * 18)) > .85) & (v > .35)] *= .7
    if e == 3: c[(abs((s * 4) % 1 - .5) < .09) & (s < .8) | (abs(s - .86) < .03)] = .08
    if e == 4:
        d = np.min([abs(s - b) for b in (.22, .52, .8)], 0); c[d < .075] = .05; c[d < .055] = 1
    r = np.hypot((u - .9) * w, (v - .62) * h); c[r < 5.4] = (.9, .55, .1) if e > 2 else (.85, .85, .8); c[r < 3.4] = .02; c[u < .05] = al
    return Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1')[::-1]).convert('RGBA')
def peces(m, n=60, sonda=1):
    par = [pez(e) for e in range(5)]; gi = (.55, .85, .9); ma = [(m.malla(a, gi), m.malla(b, gi), dict(modo=0, t=m.imagen(piel(e)), col=(1, 1, 1, 1), suave=.6, doble=1, emi=(.0, .02, .025))) for e, (a, b) in enumerate(par)]
    for i in range(n):
        e = i % 5; L = ESP[e][4] * rng.uniform(.85, 1.2); g = i // 5 % 3; f0 = rng.uniform(0, .9) + g * 2.1 + e * .5; rx, rz = rng.uniform(1.0, 1.85), rng.uniform(2.2, 3.9); y = -3.55 + rng.uniform(1.0, 2.55); w = rng.choice([1, 1, -1]) * rng.uniform(.13, .2); q = rng.uniform(0, 6); fr = rng.uniform(7, 11)
        def P(t, f0=f0, rx=rx, rz=rz, w=w, y=y, q=q): a = f0 + w * t; return np.array([12.08 + rx * math.cos(a) + .12 * math.sin(2.3 * a + q), y + .1 * math.sin(.7 * t + q), -9.1 + rz * math.sin(a)])
        def B(t, P=P, fr=fr, q=q, L=L): p, d = P(t), P(t + .05) - P(t - .05); return tras(*p) @ rot(math.atan2(d[0], d[2]) + .09 * math.sin(fr * t + q)) @ np.diag([L, L, L, 1])
        m.vivo(ma[e][0], ma[e][2], lambda B=B: B(m.fase)); m.vivo(ma[e][1], ma[e][2], lambda B=B, fr=fr, q=q: B(m.fase) @ tras(0, 0, -.5) @ rot(.45 * math.sin(fr * m.fase + q - .8)))
DISCO = dict(v=np.array([(-.5, 0, -.5), (.5, 0, -.5), (-.5, 0, .5), (.5, 0, .5)]), n=np.tile([0., 1, 0], (4, 1)), uv=np.array([(0, 0), (1, 0), (0, 1), (1, 1)], float), tri=np.array([[0, 2, 1], [1, 2, 3]]))
def figura(m, nombre, x, t, y, alto, mira=None, giro=0., fuerza=.75):
    ns = [n for n in fbx_unity.load(E.ROOT + f'/Assets/_Project/Art/Models/Hologramas/{nombre}.fbx') if n['mesh']]; its, _ = E.model_items(E.ROOT + f'/Assets/_Project/Art/Models/Hologramas/{nombre}.fbx', {}, np.eye(4), nombre); mat = dict(modo=6, col=(.45, .95, 1., .85), bri=(fuerza, 0, 4, 0), transp=1, doble=1); D = m.malla(DISCO)
    for it in its:
        me = it['mesh']; v = me['v'] @ it['M'][:3, :3].T + it['M'][:3, 3]; n = me['n'] @ it['M'][:3, :3].T; tr = np.concatenate([np.asarray(q).reshape(-1, 3) for q in (me['tris'] if 'tris' in me else [me['tri']])]); uv = me['uv'] if me.get('uv') is not None else np.zeros((len(v), 2)); mm = m.malla(dict(v=v, n=n, uv=uv, tri=tr))
        def M(): b = giro * m.fase if giro else (0 if mira is None else math.atan2(mira[0] - x, -(mira[1] - t))); return tras(x, y + .03 * math.sin(1.3 * m.fase + x), -t) @ rot(b) @ np.diag([alto, alto, alto, 1])
        m.vivo(mm, mat, M)
    m.vivo(D, dict(modo=6, col=(.45, .95, 1., .9), bri=(1.4, 0, 0, 0), transp=1, doble=1), tras(x, y + .01, -t) @ np.diag([.55, 1, .55, 1]))
def constelaciones(m, y=-.44):
    D = m.malla(DISCO); es = dict(modo=6, col=(.8, .92, 1, 1), bri=(1.7, 0, 0, 0), transp=1, doble=1); li = dict(modo=6, col=(.35, .8, 1, .9), bri=(1.5, 0, 3, 0), transp=1, doble=1)
    for (cx, ct), (w, h), S, A in (((20.2, 11.4), (1.5, 1.8), [(.52, .02), (.50, .98), (.06, .42), (.94, .62), (.80, .26)], [(0, 1), (2, 3)]), ((17.2, 11.4), (1.6, 2.), [(.12, .88), (.88, .86), (.5, 1), (.34, .52), (.5, .48), (.66, .44), (.16, .04), (.86, 0)], [(0, 1), (0, 3), (1, 5), (3, 4), (4, 5), (3, 6), (5, 7), (2, 0), (2, 1)])):
        P = [(cx - (v - .5) * h, -(ct - (u - .5) * w)) for u, v in S]
        for x, z in P: m.vivo(D, es, tras(x, y, z) @ np.diag([.32, 1, .32, 1]))
        for a, b in A: a, b = np.array(P[a]), np.array(P[b]); d = b - a; L = np.linalg.norm(d); m.vivo(D, li, tras((a[0] + b[0]) / 2, y + .005, (a[1] + b[1]) / 2) @ rot(math.atan2(d[0], d[1])) @ np.diag([.05, 1, L, 1]))
def todo_bajo(m):
    peces(m); constelaciones(m)
    for n, x, a, g in (('holo_drake', 15.95, .9, 0), ('holo_guia', 17.25, .9, 0), ('holo_galeon', 18.55, .7, .35)): figura(m, n, x, 5.35, -2.54, a, (x + .4, 8), g)
