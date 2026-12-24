"""Imágenes de las pantallas de la sala de exposiciones y la recepción. Uso: python texturas_exposicion.py <Art/Textures/Moderno>"""
import sys, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = sys.argv[1]; S = 2
def lienzo(w, h, a, b):
    i = Image.new('RGB', (w * S, h * S)); d = ImageDraw.Draw(i)
    for y in range(h * S): t = y / (h * S); d.line([(0, y), (w * S, y)], fill=tuple(int(p + (q - p) * t) for p, q in zip(a, b)))
    return i, d
def F(z, b=True): return ImageFont.truetype('C:/Windows/Fonts/' + ('segoeuib.ttf' if b else 'segoeui.ttf'), int(z * S))
def T(d, x, y, m, z, c, b=True, a='la'): d.text((x * S, y * S), m, font=F(z, b), fill=c, anchor=a)
def R(d, x, y, w, h, c, r=0): d.rounded_rectangle([x * S, y * S, (x + w) * S, (y + h) * S], r * S, fill=c)
def marca(d, x, y, k=1.0, c='#ffffff'):
    for i in range(6): a = i * math.pi / 3; d.line([(x * S, y * S), ((x + 15 * k * math.cos(a)) * S, (y + 15 * k * math.sin(a)) * S)], fill='#5fd6e6', width=int(3 * k * S)); q = (x + 15 * k * math.cos(a), y + 15 * k * math.sin(a)); r = 4.2 * k; d.ellipse([(q[0] - r) * S, (q[1] - r) * S, (q[0] + r) * S, (q[1] + r) * S], fill='#5fd6e6')
    T(d, x + 28 * k, y - 17 * k, 'CENTRO DE', 13 * k, c); T(d, x + 28 * k, y - 2 * k, 'INNOVACIÓN', 13 * k, c)
def ondas(d, x, y, n, c):
    for k in range(n): d.line([((x + t * 7) * S, (y + k * 9 + 16 * math.sin(t * .16 + k * .12)) * S) for t in range(60)], fill=c, width=S)
def guarda(i, n, w, h): i.resize((w, h), Image.LANCZOS).save(f'{OUT}/Pantalla_{n}.png')
A, B = (15, 30, 74), (22, 58, 118)
i, d = lienzo(1280, 720, A, B); ondas(d, 760, 20, 14, '#2a5aa0')
d.polygon([(p[0] * S, p[1] * S) for p in ((800, 720), (930, 120), (1280, 60), (1280, 720))], fill='#6a4fd0'); d.polygon([(p[0] * S, p[1] * S) for p in ((850, 720), (970, 170), (1280, 110), (1280, 720))], fill='#2fb4cf')
R(d, 905, 270, 330, 214, '#101a38', 14); R(d, 919, 284, 302, 184, '#f3f6fb', 6); R(d, 875, 484, 390, 20, '#c9d3e6', 9)
for k, (w, c) in enumerate(((150, '#e8743b'), (210, '#3a78c8'), (110, '#2f9f86'), (180, '#6a4fd0'), (130, '#e2a53b'))): R(d, 940 + (k % 3) * 16, 306 + k * 30, w, 17, c, 5)
d.ellipse([1128 * S, 384 * S, 1200 * S, 456 * S], fill='#e8743b'); d.ellipse([1148 * S, 404 * S, 1180 * S, 436 * S], fill='#f3f6fb')
marca(d, 78, 84, 1.7); T(d, 60, 238, 'TECNOLOGÍA', 82, '#fff'); T(d, 60, 330, 'Y JÓVENES', 82, '#fff'); T(d, 64, 446, 'Ideas, experiencias y preguntas', 33, '#d5e4fb', False); R(d, 64, 540, 236, 58, '#3d7be0', 29); T(d, 182, 569, 'Charla abierta', 24, '#fff', a='mm'); guarda(i, 'charla', 1280, 720)
i, d = lienzo(1280, 720, (13, 27, 62), (17, 48, 98)); ondas(d, 880, 560, 12, '#2a5aa0'); d.pieslice([1010 * S, -170 * S, 1400 * S, 220 * S], 0, 360, fill='#2f8fc0'); d.pieslice([1100 * S, -130 * S, 1430 * S, 200 * S], 0, 360, fill='#5fd6e6')
T(d, 64, 48, 'AGENDA DEL CENTRO', 62, '#fff'); T(d, 66, 128, 'Talleres, charlas y puertas abiertas', 32, '#d5e4fb', False)
for k, (t, s, c) in enumerate((('Inteligencia artificial', 'Aprendizaje digital', '#5fd6e6'), ('Robótica e impresión 3D', 'Taller de fabricación', '#f2a45d'), ('Videojuegos', 'Sala de videojuegos', '#a68bff'), ('Charla abierta y muestra de proyectos', 'Sala de exposiciones', '#7fd6a2'))):
    y = 214 + k * 96; R(d, 64, y, 8, 72, c, 4); T(d, 94, y - 4, t, 34, '#fff'); T(d, 94, y + 40, s, 25, '#b9cdea', False)
marca(d, 86, 652, 1.35); guarda(i, 'agenda', 1280, 720)
i, d = lienzo(1280, 720, (16, 34, 82), (26, 74, 132)); ondas(d, 850, 60, 16, '#3a6db8'); d.polygon([(p[0] * S, p[1] * S) for p in ((900, 720), (1280, 380), (1280, 720))], fill='#6a4fd0'); d.polygon([(p[0] * S, p[1] * S) for p in ((1020, 720), (1280, 500), (1280, 720))], fill='#2fb4cf')
marca(d, 86, 92, 1.7); T(d, 64, 226, 'Recorre, explora,', 78, '#fff'); T(d, 64, 318, 'crea y exhibe', 78, '#fff'); T(d, 68, 434, 'Aquí se muestran los proyectos del centro', 32, '#d5e4fb', False); R(d, 68, 530, 250, 56, '#3d7be0', 28); T(d, 193, 558, 'Muestra abierta', 24, '#fff', a='mm'); guarda(i, 'explora', 1280, 720)
i, d = lienzo(720, 1280, (13, 27, 62), (20, 60, 112)); marca(d, 84, 92, 1.8); T(d, 56, 176, '¡Te damos la', 62, '#fff'); T(d, 56, 246, 'bienvenida!', 62, '#fff')
def lista(y, t, c, xs):
    T(d, 58, y, t, 30, c)
    for k, x in enumerate(xs): R(d, 58, y + 50 + k * 58, 604, 48, '#1d3f7c', 10); R(d, 58, y + 50 + k * 58, 8, 48, c, 4); T(d, 84, y + 74 + k * 58, x, 25, '#fff', False, 'lm')
lista(350, 'PISO 2 · INNOVACIÓN', '#5fd6e6', ('Ágora y conversatorio', 'Aprendizaje digital', 'Cowork', 'Realidad virtual', 'Videojuegos', 'Taller de fabricación', 'Sala de exposiciones'))
lista(822, 'PISO 1 · EXPERIENCIAS INMERSIVAS', '#f2a45d', ('Galería holográfica', 'Bajo el mar · Cielo de Elqui', 'Maqueta de la bahía · Bahía pirata', 'Navega en barco')); T(d, 360, 1200, 'Pregunta en el mesón', 28, '#d5e4fb', a='mm'); guarda(i, 'directorio', 720, 1280)
