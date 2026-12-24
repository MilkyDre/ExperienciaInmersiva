"""Texturas propias del Piso 2: imágenes de las pantallas, piso de tablas (con la chapa de roble de Poly Haven, CC0), microcemento y telas."""
import sys, os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
PH, OUT = sys.argv[1], sys.argv[2]; W, H = 1024, 576; S = 2
def F(s, b=False, mono=False): return ImageFont.truetype('C:/Windows/Fonts/' + ('consola.ttf' if mono else 'segoeuib.ttf' if b else 'segoeui.ttf'), s * S)
class D:
    def __init__(s, bg): s.i = Image.new('RGB', (W * S, H * S), bg); s.d = ImageDraw.Draw(s.i)
    def r(s, x, y, w, h, c, rad=0): s.d.rounded_rectangle([x * S, y * S, (x + w) * S, (y + h) * S], rad * S, fill=c)
    def t(s, x, y, m, z, c, b=False, mono=False, a='la'): s.d.text((x * S, y * S), m, font=F(z, b, mono), fill=c, anchor=a)
    def l(s, p, c, w=2): s.d.line([(a * S, b * S) for a, b in p], fill=c, width=w * S, joint='curve')
    def p(s, p, c): s.d.polygon([(a * S, b * S) for a, b in p], fill=c)
    def e(s, x, y, r, c): s.d.ellipse([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], fill=c)
    def save(s, n, img=None): (img or s.i).resize((W, H), Image.LANCZOS).save(f'{OUT}/Pantalla_{n}.png')
def codigo():
    q = D('#15181f'); q.r(0, 0, W, 30, '#1d222c'); q.r(0, 30, 190, H, '#191d26'); q.t(14, 6, 'sensores.py — Proyecto Humedal', 13, '#aab4c4')
    for i, f in enumerate(['proyecto', '  datos', '  sensores.py', '  mapa.py', '  panel.html', '  README']): q.r(6, 44 + i * 26, 178, 23, '#2b3445', 4) if i == 2 else 0; q.t(16 + 8 * f.count('  '), 45 + i * 26, f.strip(), 13, '#c9d2e0' if i == 2 else '#7d889b')
    code = [('import', ' csv, time', 0), ('from', ' placa import Sensor, Led', 0), ('', '', 0), ('def', ' leer_humedad(pin):', 0), ('', 'sensor = Sensor(pin)', 1), ('return', ' sensor.leer() / 1023', 1), ('', '', 0), ('def', ' guardar(fila):', 0), ('with', ' open("humedal.csv", "a") as f:', 1), ('', 'csv.writer(f).writerow(fila)', 2), ('', '', 0), ('while', ' True:', 0), ('', 'h = leer_humedad(2)', 1), ('if', ' h < 0.35:', 1), ('', 'Led(5).encender()', 2), ('', 'guardar([time.time(), h])', 1), ('', 'time.sleep(60)', 1)]
    for i, (k, r, n) in enumerate(code):
        y = 42 + i * 24; q.t(222, y, str(i + 1), 14, '#4a5568', mono=True, a='ra'); x = 240 + n * 30; q.t(x, y, k, 15, '#e58fb4', mono=True); q.t(x + 8.3 * len(k), y, r, 15, '#9fd0ff' if i % 3 else '#d7dce5', mono=True)
    q.r(200, 470, W, H, '#10131a'); q.t(216, 480, 'TERMINAL', 11, '#7d889b', True); [q.t(216, 500 + 20 * i, s, 13, c, mono=True) for i, (s, c) in enumerate([('> python sensores.py', '#d7dce5'), ('humedad 0.41  guardado', '#7fd6a2'), ('humedad 0.39  guardado', '#7fd6a2')])]; q.save('codigo')
def diseno():
    q = D('#eceef1'); q.r(0, 0, W, 40, '#ffffff'); q.t(18, 9, 'App del Borde Costero', 15, '#20262e', True); q.r(W - 120, 7, 100, 26, '#2f6f5e', 6); q.t(W - 70, 20, 'Compartir', 13, '#fff', True, a='mm')
    q.r(0, 40, 150, H, '#fafbfc'); [q.t(18, 58 + 28 * i, s, 13, '#55606e') for i, s in enumerate(['Inicio', 'Mapa', 'Rutas', 'Perfil', 'Colores', 'Íconos'])]
    for i, (c, t) in enumerate((('#2f6f5e', 'Explora'), ('#ffffff', 'Rutas'), ('#d9714a', 'Tu día'))):
        x = 200 + i * 260; q.r(x + 5, 73, 210, 455, '#cdd2d9', 24); q.r(x, 68, 210, 455, c, 24); k = '#fff' if i != 1 else '#20262e'; q.t(x + 20, 100, t, 26, k, True)
        q.r(x + 18, 150, 174, 150, ['#79b8a4', '#bcd9e6', '#f0b79c'][i], 14); q.p([(x + 18, 290), (x + 70, 215), (x + 110, 260), (x + 150, 200), (x + 192, 290)], ['#3f8a75', '#7fb0c6', '#e18f69'][i]); q.e(x + 160, 180, 12, '#fff3d0')
        for j in range(3): q.r(x + 18, 320 + j * 52, 174, 42, ['#3d8371', '#f0f2f4', '#e58561'][i], 10); q.r(x + 30, 336 + j * 52, 90 - 14 * j, 9, ['#cfe6de', '#9aa4b0', '#ffe2d3'][i], 4)
    q.save('diseno')
def datos():
    q = D('#10212b'); q.t(28, 18, 'Bahía de Coquimbo · datos de ejemplo', 19, '#e8f1f2', True); random.seed(5)
    for i, (n, v, c) in enumerate((('Temperatura del mar', '15,2 °C', '#5cc8d7'), ('Viento', '18 km/h', '#f2b35d'), ('Oleaje', '1,4 m', '#7fd6a2'))): q.r(28 + i * 330, 62, 308, 92, '#18303c', 12); q.t(46 + i * 330, 74, n, 14, '#8fa9b3'); q.t(46 + i * 330, 98, v, 30, c, True)
    q.r(28, 172, 638, 376, '#18303c', 12); q.t(46, 184, 'Últimos 30 días', 14, '#8fa9b3')
    for j in range(5): q.l([(56, 240 + j * 66), (646, 240 + j * 66)], '#24424f', 1)
    for k, c in enumerate(('#5cc8d7', '#f2b35d')): q.l([(56 + i * 20.3, 330 + k * 110 - 50 * math.sin(i * .35 + k) - random.uniform(0, 26)) for i in range(30)], c, 3)
    q.r(688, 172, 308, 376, '#18303c', 12); [q.r(712 + i * 38, 520 - h, 24, h, '#5cc8d7' if i != 4 else '#f2b35d', 5) for i, h in enumerate((120, 180, 150, 230, 280, 210, 170))]; q.save('datos')
def cad():
    q = D('#dfe4e8'); q.r(0, 0, W, 38, '#2b3440'); q.t(16, 8, 'Soporte sensor v3 — modelo 3D', 14, '#e6ebf0'); [q.l([(180 + i * 40, 560), (420 + i * 40, 330)], '#c9d0d6', 1) for i in range(-6, 20)]; [q.l([(60, 560 - i * 26), (W, 560 - i * 26)], '#c9d0d6', 1) for i in range(9)]
    def iso(x, y, z): return (560 + (x - y) * .87, 400 + (x + y) * .5 - z)
    def blk(x, y, z, a, b, h, c):
        q.p([iso(x, y, z + h), iso(x + a, y, z + h), iso(x + a, y + b, z + h), iso(x, y + b, z + h)], c[0]); q.p([iso(x, y + b, z), iso(x + a, y + b, z), iso(x + a, y + b, z + h), iso(x, y + b, z + h)], c[1]); q.p([iso(x + a, y, z), iso(x + a, y + b, z), iso(x + a, y + b, z + h), iso(x + a, y, z + h)], c[2])
    g = ('#f0a070', '#d9774a', '#b85d34'); b = ('#8fc7d6', '#5c9fb3', '#417f92'); blk(-150, -100, 0, 300, 200, 30, g); blk(-130, -80, 30, 40, 160, 150, g); blk(-90, -40, 30, 130, 80, 60, b); a, c = iso(85, 40, 30), 0; q.d.ellipse([(a[0] - 34) * S, (a[1] - 18) * S, (a[0] + 34) * S, (a[1] + 18) * S], fill='#8a4526')
    q.r(18, 56, 190, 250, '#ffffff', 8); q.t(32, 66, 'Piezas', 14, '#2b3440', True); [q.t(32, 94 + 26 * i, s, 13, '#55606e') for i, s in enumerate(('Base 300 × 200', 'Muro 40 mm', 'Caja del sensor', 'Perforación Ø 34', 'Material: PLA'))]; q.save('cad')
def bloques():
    q = D('#f4f6f8'); q.r(0, 0, W, 40, '#2a7f8e'); q.t(18, 9, 'Programa tu robot', 16, '#fff', True); q.r(0, 40, 150, H, '#e7ecef')
    for i, (c, t) in enumerate((('#d9714a', 'Motores'), ('#e8aa3a', 'Eventos'), ('#3f8f72', 'Sensores'), ('#4a78b8', 'Control'))): q.e(26, 74 + i * 40, 9, c); q.t(44, 64 + i * 40, t, 14, '#3a4552')
    B = [('#e8aa3a', 'al presionar inicio', 0, 270), ('#4a78b8', 'repetir siempre', 0, 230), ('#d9714a', 'avanzar 20 cm', 1, 220), ('#4a78b8', 'si distancia < 10', 1, 250), ('#d9714a', 'girar 90°', 2, 180), ('#3f8f72', 'encender luz cian', 2, 230), ('#d9714a', 'esperar 1 s', 1, 190)]
    for i, (c, t, n, w) in enumerate(B): q.r(190 + n * 26, 66 + i * 50, w, 45, c, 8); q.t(206 + n * 26, 77 + i * 50, t, 16, '#fff', True)
    q.r(600, 66, 396, 340, '#dce9e6', 14); [q.l([(600 + 44 * i, 66), (600 + 44 * i, 406)], '#c5d8d3', 1) for i in range(1, 9)]; q.l([(650, 360), (650, 190), (800, 190), (800, 300), (930, 300)], '#2a7f8e', 5); q.r(908, 276, 48, 48, '#d9714a', 10); q.e(922, 292, 5, '#fff'); q.e(942, 292, 5, '#fff'); q.save('bloques')
def clase():
    q = D('#f7f4ee'); q.t(56, 46, 'De la idea al prototipo', 44, '#1f3b37', True); q.t(58, 108, 'Hoy: diseñamos una solución para nuestro barrio', 21, '#5b6b68')
    for i, (c, t, s) in enumerate((('#2f6f5e', 'Observar', '¿Qué problema vemos?'), ('#d9714a', 'Idear', 'Muchas ideas, sin juzgar'), ('#e2a53b', 'Construir', 'Un prototipo simple'), ('#3f7fa6', 'Probar', 'Con personas reales'))):
        x = 56 + i * 234; q.r(x, 176, 214, 290, '#ffffff', 18); q.e(x + 107, 262, 46, c); q.t(x + 107, 262, str(i + 1), 40, '#fff', True, a='mm'); q.t(x + 107, 346, t, 25, '#1f3b37', True, a='mm'); q.t(x + 107, 386, s, 15, '#5b6b68', a='mm')
    q.r(56, 496, 912, 10, '#e4ded2', 5); q.r(56, 496, 380, 10, '#2f6f5e', 5); q.save('clase')
def juego(n, seed, top, bot, sol, capas, auto):
    y = np.linspace(0, 1, H * S)[:, None, None]; g = np.array(top) * (1 - y ** .8) + np.array(bot) * y ** .8; q = D('#000'); q.i = Image.fromarray(np.broadcast_to(g, (H * S, W * S, 3)).astype('uint8').copy()); q.d = ImageDraw.Draw(q.i)
    gl = Image.new('RGB', q.i.size); ImageDraw.Draw(gl).ellipse([(620 - 90) * S, 120 * S, (620 + 90) * S, 300 * S], fill=sol); gl = gl.filter(ImageFilter.GaussianBlur(70)); q.i = Image.fromarray(np.clip(np.asarray(q.i).astype(int) + np.asarray(gl).astype(int), 0, 255).astype('uint8')); q.d = ImageDraw.Draw(q.i); q.e(620, 210, 58, sol); r = random.Random(seed)
    for k, c in enumerate(capas):
        b = 290 + k * 48; f = [(r.uniform(.004, .02), r.uniform(0, 6), r.uniform(8, 42)) for _ in range(4)]; q.p([(0, H)] + [(x, b - abs(sum(a * math.sin(w * x + p) for w, p, a in f))) for x in range(0, W + 4, 4)] + [(W, H)], c)
    if auto:
        q.p([(470, 420), (560, 420), (900, H), (110, H)], '#23262f'); [q.p([(512 - w / 5, y0), (512 + w / 5, y0), (512 + w / 3, y0 + h), (512 - w / 3, y0 + h)], '#f4e6c0') for w, y0, h in ((8, 430, 14), (16, 460, 24), (30, 504, 40))]; q.r(420, 470, 190, 62, '#d8452e', 20); q.p([(450, 474), (474, 438), (556, 438), (580, 474)], '#1b2230'); q.r(432, 490, 36, 12, '#ffd9b0', 5); q.r(562, 490, 36, 12, '#ffd9b0', 5); q.r(440, 526, 40, 20, '#111', 5); q.r(550, 526, 40, 20, '#111', 5)
    else:
        q.r(300, 462, 90, 14, '#e8c77a', 4); q.r(470, 410, 120, 14, '#e8c77a', 4); q.r(690, 440, 140, 14, '#e8c77a', 4); [q.e(500 + 30 * i, 388, 8, '#ffd84a') for i in range(3)]; q.r(330, 420, 26, 36, '#e2603a', 7); q.e(343, 410, 14, '#f3c9a0'); q.r(326, 398, 34, 8, '#27405e', 4)
    q.r(28, 24, 210, 16, '#1a2030', 8); q.r(28, 24, 150, 16, '#5fd38a', 8); q.t(28, 46, 'NIVEL 3', 18, '#fff', True); q.t(W - 28, 22, '02:47' if auto else '12 400', 30, '#fff', True, a='ra'); q.save(n)
codigo(); diseno(); datos(); cad(); bloques(); clase()
juego('juego1', 3, (40, 26, 84), (244, 134, 96), (255, 214, 150), ('#7b4a86', '#57397a', '#38295c', '#1f1a3d'), True)
juego('juego2', 8, (28, 96, 140), (176, 226, 214), (255, 250, 220), ('#6fb3a8', '#3f8f86', '#256a66', '#134645'), False)

rng = np.random.default_rng(2)
def ruido(n, k):   # ruido suave que se repite sin costura
    f = np.fft.fftfreq(n) * n; r = np.hypot(*np.meshgrid(f, f)); a = np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * np.exp(-(r / k) ** 2)).real; return a / a.std()
def normal(h, s):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * s; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * s; v = np.dstack([-dx, dy, np.ones_like(h)]); v /= np.linalg.norm(v, axis=2, keepdims=True); return Image.fromarray(((v * .5 + .5) * 255).astype('uint8'))
# Piso de tablas: 2,4 x 2,4 m, 16 corridas de 15 cm
N = 2048; src = np.asarray(Image.open(PH + '/oak_veneer_01_diff_1k.jpg').convert('RGB').resize((1568, 1568))).astype(float); src = np.tile(src, (3, 3, 1)); vert = src
pl = np.zeros((N, N, 3)); hh = np.zeros((N, N)); w = N // 16
gx, gy = np.abs(np.diff(src[:400, :400].mean(2), axis=1)).mean(), np.abs(np.diff(src[:400, :400].mean(2), axis=0)).mean(); veta_x = gx < gy   # veta a lo largo de x
if not veta_x: vert = src.transpose(1, 0, 2)
for i in range(16):
    cortes = sorted((int(rng.integers(0, N)) + k * N // 2) % N for k in range(2)); segs = [(cortes[0], cortes[1]), (cortes[1], cortes[0] + N)]
    for a, b in segs:
        L = b - a; sy, sx = rng.integers(0, 1568), rng.integers(0, 1568); t = vert[sy:sy + w, sx:sx + L] * (1 + rng.uniform(-.10, .09)) * (1 + rng.uniform(-.02, .02, 3)); idx = np.arange(a, b) % N; pl[i * w:(i + 1) * w, idx] = t; hh[i * w:(i + 1) * w, idx] = rng.uniform(0, .25)
        for q in (0, 1): pl[i * w:(i + 1) * w, (a + q) % N] *= .5; hh[i * w:(i + 1) * w, (a + q) % N] = -1
    pl[i * w:i * w + 2] *= .5; hh[i * w:i * w + 2] = -1
m = pl.mean((0, 1)); pl = (pl - m) * .9 + m; g = pl.mean(2, keepdims=True); pl = g + (pl - g) * .72; pl *= np.array([184, 160, 131]) / pl.mean((0, 1))   # roble claro, menos anaranjado
Image.fromarray(np.clip(pl, 0, 255).astype('uint8')).save(OUT + '/Tablas_color.jpg', quality=93); normal(hh + ruido(N, 300) * .03, .9).save(OUT + '/Tablas_normal.png')
n = 1024; c = ruido(n, 4) * 3.2 + ruido(n, 16) * 1.8 + ruido(n, 90) * 1.0; Image.fromarray(np.clip(np.array([186, 183, 177]) + c[..., None], 0, 255).astype('uint8')).save(OUT + '/Microcemento_color.jpg', quality=93); normal(ruido(n, 40) * .5 + ruido(n, 220) * .1, .25).save(OUT + '/Microcemento_normal.png')
n = 512; yy, xx = np.mgrid[0:n, 0:n]; p = 2 * np.pi / 16; tr = np.where(((xx // 16 + yy // 16) % 2) == 0, np.abs(np.sin(xx * p / 2)), np.abs(np.sin(yy * p / 2))) + .25 * ruido(n, 120)
Image.fromarray(np.clip(205 + tr * 38 + ruido(n, 10) * 4, 0, 255).astype('uint8')).convert('RGB').save(OUT + '/Tela_color.jpg', quality=93); normal(tr, .8).save(OUT + '/Tela_normal.png')
al = np.abs(ruido(n, 170)) * .5 + ruido(n, 60) * .4; band = np.where((xx // 128 + yy // 128) % 2 == 0, 0, 7); Image.fromarray(np.clip(np.dstack([104 + band, 116 + band, 110 + band]) + al[..., None] * 9, 0, 255).astype('uint8')).save(OUT + '/Alfombra_color.jpg', quality=93); normal(al, .8).save(OUT + '/Alfombra_normal.png')
# Chapa de roble claro para muebles y listones (la original de Poly Haven es muy anaranjada)
r = np.asarray(Image.open(PH + '/oak_veneer_01_diff_1k.jpg').convert('RGB')).astype(float); m = r.mean((0, 1)); r = (r - m) * .62 + m; g = r.mean(2, keepdims=True); r = g + (r - g) * .62; r *= np.array([206, 180, 147]) / r.mean((0, 1)); Image.fromarray(np.clip(r, 0, 255).astype('uint8')).save(OUT + '/Roble_color.jpg', quality=93)
