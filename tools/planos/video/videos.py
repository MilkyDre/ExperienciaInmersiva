"""Los tres recorridos. python videos.py 1|2|3 DIR_HORNEADO SALIDA [prueba]   (prueba: 3 fotogramas por toma en una hoja)"""
import sys, os, json, subprocess, time, wave, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import motor, salas, vivo
from PIL import Image, ImageDraw, ImageFont
FPS, FUN = 24, 14; AZ = os.path.join(motor.A, 'Fonts'); y = -1.95
# toma: titulo, bajada, segundos, exposicion, fov, [(ojo, objetivo), ...] con (x, t del plano, altura)
V = {
1: dict(piso='alto', portada=('Piso 1 · Primera sección', 'Centro de Innovación · Coquimbo'), nombre='Video_1_Piso_1_recibidor', tomas=[
    ('Recepción', 'Bienvenida y orientación', 6.5, 1.15, 66, [((12.9, 9.0, 1.65), (6.6, 7.2, 1.15)), ((10.4, 7.0, 1.62), (6.0, 7.3, 1.2))]),
    ('Recibidor', 'Sofás, puffs y plantas para esperar y compartir', 7, 1.15, 66, [((7.6, 7.9, 1.6), (12.5, 10.2, 1.0)), ((8.6, 7.2, 1.6), (12.4, 11.2, 1.05))]),
    ('Realidad aumentada y virtual', 'Cuatro pilares con visores Oculus', 8.5, 1.15, 62, [((6.0, 11.0, 1.62), (10.6, 12.3, 1.2)), ((8.6, 10.7, 1.6), (12.6, 12.3, 1.15))]),
    ('', '', 6, 1.15, 52, [((13.9, 10.7, 1.55), (12.2, 12.6, 1.2)), ((12.6, 10.5, 1.5), (10.4, 12.6, 1.2))]),
    ('Sala de aprendizaje', 'Clases y talleres con computadores', 8, 1.15, 66, [((15.0, 4.3, 1.75), (21.5, 1.6, 1.0)), ((16.7, 4.45, 1.8), (22.5, 1.8, 1.1))]),
    ('Cowork', 'Mesas compartidas para equipos y proyectos', 8, 1.12, 66, [((14.7, 9.5, 1.85), (21, 11.9, 1.0)), ((17.8, 9.45, 1.95), (24, 12, 1.15))]),
    ('Corredor central', 'Conecta la primera sección con talleres y exposición', 6.5, 1.1, 64, [((13.6, 6.5, 1.7), (22, 6.9, 1.35)), ((17.0, 6.9, 1.7), (25, 6.9, 1.6))]),
    ('Recibidor', 'El punto de encuentro del centro', 6.5, 1.15, 68, [((9.0, 6.9, 1.7), (12.6, 10.6, 1.05)), ((7.0, 9.2, 1.75), (12.0, 11.5, 1.05))])]),
2: dict(piso='alto', portada=('Piso 1 · Crear y exponer', 'Taller de fabricación, sala de innovación y escenario'), nombre='Video_2_Taller_innovacion_exposicion', tomas=[
    ('Taller de fabricación', 'Impresión 3D, prototipos y herramientas', 8, 1.4, 66, [((26.3, 4.3, 2.3), (31.5, .9, 1.6)), ((28.4, 4.3, 2.25), (32.5, 1.0, 1.6))]),
    ('Impresoras 3D', 'De la idea a la pieza terminada', 7, 1.4, 52, [((30.1, 2.5, 2.05), (27.6, .8, 1.5)), ((28.9, 2.35, 1.95), (27.5, .8, 1.5))]),
    ('', '', 6, 1.4, 64, [((34.9, 4.2, 2.3), (29.5, 1.8, 1.5)), ((33.4, 4.3, 2.3), (28.5, 1.8, 1.5))]),
    ('Sala de innovación', 'Trabajo en equipo, diseño y desarrollo', 8, 1.4, 66, [((34.9, 9.6, 2.35), (29.5, 12.2, 1.5)), ((32.6, 9.3, 2.35), (28.0, 12.2, 1.5))]),
    ('', '', 6, 1.4, 64, [((26.2, 9.5, 2.3), (31.5, 12.3, 1.5)), ((27.4, 9.3, 2.3), (32.5, 12.3, 1.5))]),
    ('Escenario de exposición', 'Charlas, muestras y presentaciones junto al taller', 8.5, 1.4, 66, [((35.7, 6.9, 2.35), (46.5, 6.8, 1.9)), ((38.3, 6.9, 2.45), (47.5, 6.8, 1.9))]),
    ('', '', 7, 1.4, 62, [((47.6, 10.6, 2.4), (42, 6.2, 1.6)), ((45.9, 11.3, 2.5), (41, 6.2, 1.7))]),
    ('Lugares para compartir', 'Puffs, sofás y mesas alrededor del escenario', 7, 1.4, 66, [((48.8, 12.9, 2.3), (40, 6.4, 1.7)), ((48.0, 11.9, 2.4), (38, 7.6, 1.8))])]),
3: dict(piso='bajo', portada=('Piso -1 · Experiencia inmersiva', 'Entrada por Aldunate · Espacio Inmersivo y Hub de Innovación'), nombre='Video_3_Piso_menos_1_experiencia_inmersiva', vivo=1, tomas=[
    ('Recepción inmersiva', 'Entrada por calle Aldunate', 7.5, 1.5, 68, [((2.3, 5.9, y), (8.5, 4.6, -2.3)), ((3.5, 5.6, y), (9.5, 5.6, -2.2))]),
    ('Maqueta viva de la bahía', 'Sofás y puffs para esperar y conversar', 6.5, 1.5, 62, [((3.0, 8.0, -1.9), (7.8, 4.6, -2.5)), ((5.0, 7.9, -1.9), (8.4, 4.9, -2.4))]),
    ('Espacio 1 · Bajo el mar', 'Peces y océano proyectados en muros y piso', 9, 1.5, 70, [((10.4, 5.5, y), (12.6, 11, -2.1)), ((11.0, 7.7, -1.9), (12.8, 13, -2.1))]),
    ('Espacio 2 · Sala de constelaciones', 'Un cielo estrellado para mirar desde cojines y puffs', 8, 2.0, 70, [((15.0, 9.8, -2.3), (20, 12.2, -1.1)), ((15.8, 10.9, -2.3), (21, 11.6, -.95))]),
    ('Espacio 3 · Galería holográfica', 'Drake, el guía y el galeón cobran vida', 8, 1.5, 62, [((21.6, 8.3, -1.9), (17.0, 5.3, -2.15)), ((19.0, 8.3, -1.9), (17.1, 5.2, -2.1))]),
    ('Espacio 4 · Navega en barco', 'Muelle pirata y barco inmersivo', 9, 1.6, 72, [((10.6, 2.6, y), (18.5, 2.5, -2.1)), ((13.0, 2.0, -1.9), (19.5, 2.5, -2.05))]),
    ('Barco inmersivo', 'Timón, mástil y horizonte en movimiento', 9, 1.6, 72, [((15.6, 3.7, -1.9), (20.0, 2.2, -2.15)), ((16.2, 2.45, -1.8), (21.0, 2.4, -1.95))]),
    ('Hub de Innovación', 'Acceso Melgarejo: escenario y auditorio', 8, 1.5, 68, [((35.0, 6.9, -1.85), (23, 6.5, -2.15)), ((32.0, 6.9, -1.8), (23, 6.4, -2.1))]),
    ('Zona de descanso', 'Sofás, butacas y puffs para compartir', 6.5, 1.5, 66, [((28.6, 12.7, -1.9), (34.4, 10.2, -2.35)), ((30.2, 10.3, -1.85), (34.2, 12.0, -2.45))]),
    ('Trabajo y café', 'Mesas de equipo, barra y salas de reuniones', 8, 1.5, 68, [((48.8, 7.9, -1.9), (38, 4.6, -2.35)), ((46.8, 6.9, -1.85), (37, 5.0, -2.35))])])}
def suave(u): return u * u * (3 - 2 * u) * .55 + u * .45
def camara(tm, k, n):
    P = tm[5]; u = suave(k / max(1, n - 1)) * (len(P) - 1); i = min(int(u), len(P) - 2); f = u - i; return [tuple(np.array(P[i][q]) * (1 - f) + np.array(P[i + 1][q]) * f) for q in (0, 1)]
def rotulo(tm, portada=None):
    im = Image.new('RGBA', (1920, 1080)); d = ImageDraw.Draw(im); b = lambda s, g: ImageFont.truetype([os.path.join(AZ, f) for f in sorted(os.listdir(AZ)) if f.endswith('.ttf') and ('Bold' in f) == g][0], s)
    if portada: f1, f2 = b(74, True), b(38, False); a, c = portada; w = max(f1.getlength(a), f2.getlength(c)); d.rounded_rectangle((90, 760, 90 + w + 100, 960), 16, fill=(4, 40, 46, 215)); d.rectangle((90, 784, 99, 936), fill=(255, 150, 40, 255)); d.text((132, 828), a, (255, 255, 255, 255), f1, 'lm'); d.text((134, 906), c, (150, 225, 230, 255), f2, 'lm')
    elif tm[0]: f1, f2 = b(56, True), b(33, False); w = max(f1.getlength(tm[0]), f2.getlength(tm[1])); d.rounded_rectangle((70, 60, 70 + w + 76, 200), 14, fill=(4, 40, 46, 205)); d.rectangle((70, 78, 78, 182), fill=(255, 150, 40, 255)); d.text((104, 108), tm[0], (255, 255, 255, 255), f1, 'lm'); d.text((105, 163), tm[1], (150, 225, 230, 255), f2, 'lm')
    return np.asarray(im).astype(np.float32) / 255
def musica(T, ruta, semilla):
    SR = 48000; N = int(T * SR); mus = np.zeros((N, 2)); C = 4.; f = lambda m: 440 * 2 ** ((m - 69) / 12); AC = [[(57, 64, 69, 72, 76), (53, 60, 65, 69, 72), (48, 60, 64, 67, 76), (55, 62, 67, 71, 74)], [(50, 62, 65, 69, 74), (55, 62, 67, 71, 74), (48, 60, 64, 67, 72), (57, 64, 69, 72, 76)], [(52, 59, 64, 67, 71), (48, 60, 64, 67, 71), (55, 62, 67, 71, 74), (50, 62, 66, 69, 74)]][semilla - 1]
    def suma(i, x, pan):
        k = min(len(x), N - i)
        if k > 0: mus[i:i + k, 0] += x[:k] * (1 - pan); mus[i:i + k, 1] += x[:k] * pan
    for b in range(int(T / C) + 1):
        ac = AC[b % 4]; L = int((C + 1.6) * SR); x = np.arange(L) / SR; env = np.minimum(1, x / 1.3) * np.minimum(1, (L / SR - x) / 1.6)
        for m in ac:
            for det in (-.12, .12): suma(int(b * C * SR), (np.sin(2 * np.pi * (f(m) + det) * x) + .25 * np.sin(4 * np.pi * (f(m) + det) * x)) * env * .035, .35 + .3 * (det > 0))
        if b:
            for q in range(8): z = np.arange(int(1.6 * SR)) / SR; m = ac[[1, 3, 2, 4, 3, 1, 4, 2][q]] + 12; suma(int((b * C + q * C / 8) * SR), np.sin(2 * np.pi * f(m) * z) * np.exp(-3.4 * z) * np.minimum(1, z / .008) * .07, .3 + .4 * (q % 2))
    d = int(.375 * SR); eco = np.zeros_like(mus); eco[d:] += mus[:-d] * .35; eco[2 * d:] += mus[:-2 * d] * .15; mus += eco; x = np.arange(N) / SR; mus *= .5 / np.abs(mus).max() * (np.clip(x / 1.5, 0, 1) * np.clip((T - x) / 2.5, 0, 1))[:, None]
    w = wave.open(ruta, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mus * 32767).astype('<i2').tobytes()); w.close()
if __name__ == '__main__':
    n, DH, OUT = int(sys.argv[1]), sys.argv[2], sys.argv[3]; pr = 'prueba' in sys.argv; v = V[n]; os.makedirs(OUT, exist_ok=True); pl = .012 if v['piso'] == 'alto' else -3.538; esc = 1 if not pr else .3334
    m = motor.Motor(f'{DH}/{v["piso"]}.npz', salas.ALTO if v['piso'] == 'alto' else salas.BAJO, int(1920 * esc), int(1080 * esc)); m.sondas(f'{DH}/{v["piso"]}_s.npy')
    if v.get('vivo'): vivo.todo_bajo(m)
    alt = lambda ojo: pl if v['piso'] == 'bajo' or ojo[0] < 25.6 else .612; inicio = 0; lim = []
    for tm in v['tomas']: k = round(tm[2] * FPS); lim.append((inicio, k)); inicio += k - FUN
    total = inicio + FUN
    if pr:
        ims = [Image.fromarray(m.cuadro(*camara(tm, q, 3), tm[4], tm[3], plano=alt(camara(tm, q, 3)[0]), fase=3. + i * 7)).resize((640, 360), Image.LANCZOS) for i, tm in enumerate(v['tomas']) for q in range(3)]; S = Image.new('RGB', (1920, 360 * len(v['tomas']))); [S.paste(a, (640 * (i % 3), 360 * (i // 3))) for i, a in enumerate(ims)]; S.save(f'{OUT}/prueba_{n}.png'); sys.exit()
    musica(total / FPS, f'{OUT}/m{n}.wav', n); final = f'{OUT}/{v["nombre"]}.mp4'
    ff = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '1920x1080', '-r', str(FPS), '-i', '-', '-i', f'{OUT}/m{n}.wav', '-c:v', 'libx264', '-preset', 'medium', '-crf', '18', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', '-shortest', final], stdin=subprocess.PIPE)
    cola = {}; t0 = time.time(); hechos = 0; K = next((int(a[6:]) for a in sys.argv if a.startswith('desde=')), 1) - 1
    if K:      # reutiliza las tomas anteriores de un video ya terminado (previo=RUTA)
        ini0 = lim[K][0]; dec = subprocess.Popen(['ffmpeg', '-loglevel', 'error', '-i', next(a[7:] for a in sys.argv if a.startswith('previo=')), '-frames:v', str(ini0), '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE)
        H = next((int(a[6:]) for a in sys.argv if a.startswith('hasta=')), len(lim))      # las tomas posteriores tambien se copian
        for _ in range(ini0): b_ = dec.stdout.read(1920 * 1080 * 3); assert len(b_) == 1920 * 1080 * 3; ff.stdin.write(b_)
        dec.wait()
    for i, (tm, (ini, k)) in enumerate(zip(v['tomas'], lim)):
        R = rotulo(tm, v['portada'] if i == 0 else None); R2 = rotulo(tm) if i == 0 else None; solo = {}; paso = 8
        if i < K - 1 or i > (H if K else len(lim)): continue
        for q in range(k - FUN if K and i == K - 1 else 0, FUN if K and i == H else k):
            b = q // paso
            if b not in solo: solo = {b: m.visibles([(*camara(tm, min(k - 1, b * paso + z), k), tm[4]) for z in (0, paso // 2, paso)], alt(camara(tm, q, k)[0]))}
            o, p = camara(tm, q, k); a = m.cuadro(o, p, tm[4], tm[3], plano=alt(o), fase=(ini + q) / FPS + 3, solo=solo[b]).astype(np.float32)
            L, al = (R, np.clip(min(q - 8, k * (.55 if i == 0 else 1) - 18 - q) / 10, 0, 1)); a = a * (1 - L[..., 3:] * al) + L[..., :3] * 255 * L[..., 3:] * al
            if i == 0: al = np.clip(min(q - k * .58, k - 18 - q) / 8, 0, 1); a = a * (1 - R2[..., 3:] * al) + R2[..., :3] * 255 * R2[..., 3:] * al
            f = ini + q
            if i and q < FUN: w = (q + 1) / (FUN + 1); a = cola.pop(f) * (1 - w) + a * w
            if i < len(lim) - 1 and q >= k - FUN: cola[f] = a
            else:
                g = min(1, (f + 1) / 14, (total - f) / 20); ff.stdin.write(np.clip(a * g, 0, 255).astype('u1').tobytes())
            hechos += 1
        print(f'{n}: toma {i + 1}/{len(lim)} {hechos} cuadros {time.time() - t0:.0f} s', flush=True)
    if K and H < len(lim):
        s0 = lim[H][0] + FUN; dec = subprocess.Popen(['ffmpeg', '-loglevel', 'error', '-i', next(a[7:] for a in sys.argv if a.startswith('previo=')), '-vf', f"select='gte(n,{s0})'", '-vsync', '0', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE)
        for _ in range(total - s0): b_ = dec.stdout.read(1920 * 1080 * 3); assert len(b_) == 1920 * 1080 * 3; ff.stdin.write(b_)
        dec.stdout.close(); dec.wait()
    ff.stdin.close(); ff.wait(); print('LISTO', final, total / FPS, 's', ff.returncode)
