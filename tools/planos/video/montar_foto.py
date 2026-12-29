"""Une tomas externas (2560x1440) con fundidos, titulos y musica. python montar_foto.py 1|2|3|4 CARPETA SALIDA.mp4
Avisa en pantalla que es una visualizacion. AJ corrige el balance de blancos de una toma: ganancias (r, g, b)."""
import sys, os, subprocess, numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import videos as v; from tomas_sel import SEL
from PIL import Image, ImageDraw, ImageFont
AJ = {'v3_t1': (.95, 1.0, 1.08), 'v2_t1': (.97, 1.0, 1.05), 'v2_t2': (.96, 1.0, 1.07), 'v3_t8': (.94, 1.0, 1.1), 'v2_t6': (.97, 1.0, 1.05), 'v1_t2': (.96, 1.0, 1.07), 'v1_t3': (.96, 1.0, 1.07), 'v1_t1': (.96, 1.0, 1.09), 'v1_t5': (.96, 1.0, 1.09)}
GAM = {'v1_t1': .74, 'v1_t5': .78}      # aclara las tomas que volvieron oscuras
TIT = {(1, 1): ('Recepción', 'Bienvenida y orientación'), (3, 7): ('Espacio 4 · Barco inmersivo', 'Timón, mástil y horizonte en movimiento')}
n, C, sal = int(sys.argv[1]), sys.argv[2], sys.argv[3]; W, H, FP, FU = 2560, 1440, 24, 14
INTER = [('barco', 'Barco inmersivo', 'Toma el timón y navega la bahía de noche'), ('mar', 'Bajo el mar', 'Toca el muro y los peces reaccionan'), ('visores', 'Realidad aumentada y virtual', 'Ponte el visor y explora otros mundos'), ('taller', 'Taller de fabricación', 'Programa un robot y míralo moverse'), ('impresoras', 'Impresión 3D', 'Diseña tu idea y llévala en la mano')]      # video 4: personas usando las experiencias
d = v.V[n] if n < 4 else dict(portada=('Vive el Centro de Innovación', 'Explora, crea y comparte · Coquimbo'), tomas=[a[1:] for a in INTER]); nom = lambda t: f'v{n}_t{t}' if n < 4 else INTER[t - 1][0]
def rot(tm, portada=None): a = Image.fromarray((v.rotulo(tm, portada) * 255).astype('u1')).resize((W, H), Image.LANCZOS); return np.asarray(a).astype(np.float32) / 255
f = ImageFont.truetype(os.path.join(v.AZ, 'Roboto-Regular.ttf'), 26); av = Image.new('RGBA', (W, H)); dr = ImageDraw.Draw(av); tx = 'Visualización referencial'; dr.text((W - 50, H - 44), tx, (255, 255, 255, 150), f, 'rm', stroke_width=2, stroke_fill=(0, 0, 0, 90)); av = np.asarray(av).astype(np.float32) / 255
def mezcla(a, L, al): return a if al <= 0 else a * (1 - L[..., 3:] * al) + L[..., :3] * 255 * L[..., 3:] * al
def cuadros(r):
    p = subprocess.Popen(['ffmpeg', '-loglevel', 'error', '-i', r, '-vf', f'scale={W}:{H},fps={FP}', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE)
    while True:
        b = p.stdout.read(W * H * 3)
        if len(b) < W * H * 3: break
        yield np.frombuffer(b, 'u1').reshape(H, W, 3)
S = SEL[n] if n < 4 else (1, 2, 3, 4, 5); K = 168; total = K * len(S) - FU * (len(S) - 1); T = total / FP; tmp = sal + '.v.mp4'
ff = subprocess.Popen(f'ffmpeg -y -loglevel error -f rawvideo -pix_fmt rgb24 -s {W}x{H} -r {FP} -i - -c:v libx264 -preset medium -crf 17 -pix_fmt yuv420p {tmp}'.split(), stdin=subprocess.PIPE); cola = []; fo = 0
for i, t in enumerate(S):
    tm = d['tomas'][t - 1]; ti = TIT.get((n, t), tm[:2]); L = rot(ti); P = rot(ti, d['portada']) if i == 0 else None; g = np.array(AJ.get(f'v{n}_t{t}', (1, 1, 1)), np.float32); nueva = []; LUT = (255 * (np.arange(256) / 255) ** GAM.get(f'v{n}_t{t}', 1)).astype(np.float32)
    for q, a in enumerate(cuadros(f'{C}/{nom(t)}.mp4')):
        if q >= K: break
        a = np.clip(LUT[a] * g, 0, 255)
        if i == 0: a = mezcla(a, P, np.clip(min(q - 8, 84 - q) / 10, 0, 1)); a = mezcla(a, L, np.clip(min(q - 90, K - 18 - q) / 10, 0, 1))
        else: a = mezcla(a, L, np.clip(min(q - 10, K - 18 - q) / 10, 0, 1))
        a = mezcla(a, av, 1.)
        if i and q < FU: w = (q + 1) / (FU + 1); a = cola[q] * (1 - w) + a * w
        if i < len(S) - 1 and q >= K - FU: nueva.append(a); continue
        ff.stdin.write(np.clip(a * min(1, (fo + 1) / 12, (total - fo) / 24), 0, 255).astype('u1').tobytes()); fo += 1
    cola = nueva
ff.stdin.close(); ff.wait(); assert fo == total, (fo, total)
subprocess.check_call([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'musica.py'), tmp, sal, str(n)]); os.remove(tmp); print('LISTO', sal, T)
