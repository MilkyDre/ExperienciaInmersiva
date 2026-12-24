"""Pendones y letrero de la fachada de Aldunate (python con Pillow): genera fachada_img/*.png"""
import os, math
from PIL import Image, ImageDraw, ImageFont
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fachada_img'); B = 'C:/Windows/Fonts/segoeuib.ttf'; N = 'C:/Windows/Fonts/bahnschrift.ttf'
F = lambda s, f=B: ImageFont.truetype(f, s)
VE, AM, AZ, BL = (24, 178, 170), (247, 181, 28), (16, 74, 138), (250, 250, 246)
def ampolleta(d, x, y, r, c, g=8):
    d.ellipse((x - r, y - r, x + r, y + r), outline=c, width=g); d.rounded_rectangle((x - r * .42, y + r * .92, x + r * .42, y + r * 1.5), 6, fill=c)
    for k in range(8):
        a = math.pi * k / 4 + math.pi / 8
        if math.sin(a) > .8: continue
        d.line((x + math.cos(a) * r * 1.3, y + math.sin(a) * r * 1.3, x + math.cos(a) * r * 1.6, y + math.sin(a) * r * 1.6), fill=c, width=g)
def engrane(d, x, y, r, c, f):
    for k in range(8):
        a = math.pi * k / 4; d.line((x, y, x + math.cos(a) * r * 1.3, y + math.sin(a) * r * 1.3), fill=c, width=int(r * .42))
    d.ellipse((x - r, y - r, x + r, y + r), fill=c); d.ellipse((x - r * .45, y - r * .45, x + r * .45, y + r * .45), fill=f)
def red(d, P, L, c, r=13):
    for a, b in L: d.line((*P[a], *P[b]), fill=c, width=5)
    for p in P: d.ellipse((p[0] - r, p[1] - r, p[0] + r, p[1] + r), fill=c)
def pantalla(d, x, y, w, h, c, f):
    d.rounded_rectangle((x, y, x + w, y + h), 12, fill=c); d.rectangle((x + 12, y + 12, x + w - 12, y + h - 12), fill=f); d.rectangle((x + w * .4, y + h, x + w * .6, y + h + 22), fill=c); d.rectangle((x + w * .25, y + h + 22, x + w * .75, y + h + 32), fill=c)
def lineas(d, L, y):
    for k, (t, s, c) in enumerate(L):
        if k: y += (L[k - 1][1] + s) * .56
        d.text((270, y), t, c, F(s), 'mm')
def pendon(n, fondo, L, y, dib):
    im = Image.new('RGB', (540, 1720), fondo); d = ImageDraw.Draw(im); dib(d); lineas(d, L, y); im.save(f'{A}/{n}.png')
def p1(d):
    d.polygon([(0, 0), (540, 0), (540, 130), (0, 330)], fill=(18, 150, 146)); d.polygon([(0, 1720), (540, 1720), (540, 1330), (0, 1560)], fill=BL); d.ellipse((50, 90, 150, 190), outline=BL, width=12); d.line((140, 180, 200, 240), fill=BL, width=14); pantalla(d, 330, 110, 150, 100, BL, VE)
    red(d, [(270, 1010), (150, 1090), (390, 1090), (190, 1220), (350, 1220), (270, 1120)], [(0, 5), (1, 5), (2, 5), (3, 5), (4, 5), (0, 1), (0, 2), (1, 3), (2, 4)], BL, 20); engrane(d, 160, 1590, 62, VE, BL); pantalla(d, 300, 1500, 180, 120, AZ, VE)
def p2(d):
    d.polygon([(0, 0), (540, 0), (540, 210), (0, 390)], fill=AM); d.polygon([(0, 1720), (540, 1720), (540, 1290), (0, 1480)], fill=AM); red(d, [(70, 90), (230, 170), (420, 70), (480, 200), (300, 290)], [(0, 1), (1, 2), (2, 3), (1, 4), (3, 4)], AZ)
    red(d, [(270, 1090), (130, 1010), (410, 1000), (120, 1190), (420, 1200), (270, 1270)], [(0, 1), (0, 2), (0, 3), (0, 4), (0, 5)], VE, 24); pantalla(d, 170, 1450, 200, 130, AZ, BL)
def p3(d):
    d.polygon([(0, 1720), (540, 1720), (540, 1250), (0, 1470)], fill=VE); engrane(d, 130, 140, 62, AM, AZ); engrane(d, 250, 240, 36, VE, AZ); ampolleta(d, 400, 150, 60, AM, 11); engrane(d, 130, 1160, 56, AM, AZ); ampolleta(d, 380, 1130, 66, BL, 11); pantalla(d, 170, 1480, 200, 130, BL, AZ)
pendon('pendon_1', VE, [('Ven a', 96, BL), ('aprender', 92, AZ), ('a usar la', 80, AZ), ('IA', 210, BL)], 470, p1)
pendon('pendon_2', BL, [('El', 90, AZ), ('Futuro', 138, AZ), ('está aquí', 96, AZ)], 560, p2)
pendon('pendon_3', AZ, [('Venir aquí', 86, BL), ('es una', 76, BL), ('gran', 170, VE), ('idea', 170, AM)], 460, p3)
im = Image.new('RGB', (1740, 780), (6, 60, 70)); d = ImageDraw.Draw(im); d.rectangle((14, 14, 1725, 765), outline=(20, 104, 112), width=5); ampolleta(d, 870, 165, 72, BL, 13); d.ellipse((846, 141, 894, 189), fill=(60, 205, 205))
d.text((870, 420), 'CENTRO DE INNOVACIÓN', (86, 208, 212), F(128, N), 'mm'); d.text((870, 555), 'TECNOLÓGICA', (86, 208, 212), F(128, N), 'mm'); d.text((870, 678), 'Municipalidad de Coquimbo', BL, F(58, 'C:/Windows/Fonts/segoeui.ttf'), 'mm'); im.save(A + '/letrero.png')
