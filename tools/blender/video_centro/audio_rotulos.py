"""Genera la mezcla de audio (voz + musica propia), los subtitulos .srt y los rotulos PNG.
python audio_rotulos.py VOCES SALIDA"""
import sys, os, json, wave, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont
AQ = os.path.dirname(os.path.abspath(__file__)); VOC, OUT = sys.argv[1:3]; os.makedirs(OUT, exist_ok=True)
FPS, SR, INI = 24, 48000, 10; G = json.load(open(AQ + '/guion.json', encoding='utf8')); plan = []; t = 0; voces = []
for g in G:
    w = wave.open(f'{VOC}/{g["id"]}.wav'); r = w.getframerate(); a = np.frombuffer(w.readframes(w.getnframes()), np.int16) / 32768; d = len(a) / r; n = math.ceil((d + INI / FPS + .75) * FPS)
    a = np.interp(np.arange(int(d * SR)) / SR, np.arange(len(a)) / r, a); plan.append(dict(id=g['id'], ini=t, n=n, voz=[INI / FPS, d], titulo=g['titulo'], texto=g['texto'])); voces.append(a); t += n
T = t / FPS; N = int(T * SR) + SR; mus = np.zeros((N, 2)); voz = np.zeros(N); rng = np.random.default_rng(3)
for p, a in zip(plan, voces): i = int((p['ini'] + INI) / FPS * SR); voz[i:i + len(a)] += a
voz *= .80 / np.abs(voz).max()
# musica original: acordes suaves y arpegio
AC = [(57, 64, 69, 72, 76), (53, 60, 65, 69, 72), (48, 60, 64, 67, 76), (55, 62, 67, 71, 74)]; C = 4.0; f = lambda m: 440 * 2 ** ((m - 69) / 12)
def suma(i, x, pan):
    k = min(len(x), N - i)
    if k > 0: mus[i:i + k, 0] += x[:k] * (1 - pan); mus[i:i + k, 1] += x[:k] * pan
for b in range(int(T / C) + 1):
    ac = AC[b % 4]; L = int((C + 1.6) * SR); x = np.arange(L) / SR; env = np.minimum(1, x / 1.3) * np.minimum(1, (L / SR - x) / 1.6)
    for k, m in enumerate(ac):
        for det in (-.12, .12): suma(int(b * C * SR), (np.sin(2 * np.pi * (f(m) + det) * x) + .25 * np.sin(4 * np.pi * (f(m) + det) * x)) * env * .035, .35 + .3 * (det > 0))
    for q in range(8):
        m = ac[[1, 3, 2, 4, 3, 1, 4, 2][q]] + 12; L2 = int(1.6 * SR); y = np.arange(L2) / SR; suma(int((b * C + q * C / 8) * SR), np.sin(2 * np.pi * f(m) * y) * np.exp(-3.4 * y) * np.minimum(1, y / .008) * .040, .3 + .4 * (q % 2))
eco = np.zeros_like(mus); d = int(.375 * SR); eco[d:] += mus[:-d] * .35; eco[2 * d:] += mus[:-2 * d] * .15; mus += eco; mus /= np.abs(mus).max()
e = np.convolve(np.abs(voz)[::480], np.ones(60) / 60, 'same'); act = np.interp(np.arange(N), np.arange(len(e)) * 480, np.clip(e / .03, 0, 1)); mus *= (.30 - .20 * act)[:, None]
x = np.arange(N) / SR; mus *= (np.clip(x / 1.5, 0, 1) * np.clip((T - x) / 2.5, 0, 1))[:, None]; mix = np.clip(mus + voz[:, None], -.98, .98)[:int(T * SR)]
w = wave.open(OUT + '/mezcla.wav', 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype('<i2').tobytes()); w.close()
# subtitulos repartidos por frases
def ts(s): return f'{int(s // 3600):02d}:{int(s // 60) % 60:02d}:{int(s) % 60:02d},{int(s * 1000) % 1000:03d}'
F = lambda b, s: ImageFont.truetype('C:/Windows/Fonts/' + ('segoeuib.ttf' if b else 'segoeui.ttf'), s); srt = []; k = 0
def trozos(s, mx=62):
    out = ['']
    for p in s.split(' '):
        if out[-1] and (len(out[-1]) + len(p) + 1 > mx or out[-1][-1] in '.!' and len(out[-1]) > 22): out.append('')
        out[-1] = (out[-1] + ' ' + p).strip()
    if len(out) > 1 and len(out[-1]) < 14: u = out.pop(); out[-1] += ' ' + u
    return out
for p in plan:
    tr = trozos(p['texto']); tot = sum(map(len, tr)); c = p['ini'] / FPS + p['voz'][0]; p['subs'] = []
    for s in tr:
        d = p['voz'][1] * len(s) / tot; k += 1; vis = s.replace('tres D', '3D'); srt.append(f'{k}\n{ts(c)} --> {ts(c + d)}\n{vis}\n'); im = Image.new('RGBA', (1920, 1080)); dr = ImageDraw.Draw(im); ft = F(0, 40); wd = dr.textlength(vis, ft)
        dr.rounded_rectangle((960 - wd / 2 - 28, 968, 960 + wd / 2 + 28, 1034), 16, fill=(4, 18, 22, 175)); dr.text((960, 1000), vis, (255, 255, 255, 255), ft, 'mm'); fn = f'sub_{k:02d}.png'; im.save(f'{OUT}/{fn}'); p['subs'].append([fn, round(c * FPS), round((c + d) * FPS)]); c += d
    if p['titulo']:
        a, _, b = p['titulo'].partition('|'); im = Image.new('RGBA', (1920, 1080)); dr = ImageDraw.Draw(im); f1, f2 = F(1, 58), F(0, 34); piso = 'Piso 1 · Experiencias inmersivas' if p['id'] < '08' else 'Piso 2 · Salas de innovación'; b = b or piso; wd = max(dr.textlength(a, f1), dr.textlength(b, f2))
        dr.rounded_rectangle((70, 60, 70 + wd + 80, 200), 14, fill=(4, 40, 46, 205)); dr.rectangle((70, 78, 78, 182), fill=(255, 150, 40, 255)); dr.text((104, 108), a, (255, 255, 255, 255), f1, 'lm'); dr.text((106, 164), b, (150, 225, 230, 255), f2, 'lm'); im.save(f'{OUT}/tit_{p["id"]}.png')
im = Image.new('RGBA', (1920, 1080)); dr = ImageDraw.Draw(im); dr.rounded_rectangle((70, 60, 1030, 250), 14, fill=(4, 40, 46, 205)); dr.rectangle((70, 84, 78, 226), fill=(255, 150, 40, 255)); dr.text((106, 122), 'Centro de Innovación', (255, 255, 255, 255), F(1, 84), 'lm'); dr.text((108, 204), 'Recorrido guiado por sus dos pisos', (150, 225, 230, 255), F(0, 38), 'lm'); im.save(OUT + '/tit_00_fachada.png'); im.save(OUT + '/tit_15_cierre.png')
open(OUT + '/subtitulos.srt', 'w', encoding='utf8').write('\n'.join(srt)); json.dump(dict(total=t, plan=plan), open(OUT + '/plan.json', 'w', encoding='utf8'), ensure_ascii=False, indent=1); print('cuadros', t, 'duracion', round(T, 1), 'subs', k, 'pico', round(float(np.abs(mix).max()), 2))
