"""Musica propia y animada (sintetizada, sin derechos de terceros). python musica.py VIDEO.mp4 SALIDA.mp4 1|2|3
Cambia solo el audio del video: la imagen se copia sin recomprimir."""
import sys, os, subprocess, wave, numpy as np
SR = 48000; f = lambda m: 440 * 2 ** ((m - 69) / 12)
BASE = {1: (120, [(57, 60, 64), (53, 57, 60), (48, 52, 55), (55, 59, 62)]), 2: (124, [(52, 55, 59), (48, 52, 55), (55, 59, 62), (50, 54, 57)]), 3: (116, [(50, 53, 57), (58, 62, 65), (53, 57, 60), (48, 52, 55)]), 4: (122, [(53, 57, 60), (55, 59, 62), (57, 60, 64), (48, 52, 55)])}
def paso(x, fc, alto=False):
    X = np.fft.rfft(x, axis=0); q = np.fft.rfftfreq(len(x), 1 / SR); g = 1 / np.sqrt(1 + (q / fc) ** 6); g = np.sqrt(np.maximum(1 - g * g, 0)) if alto else g; return np.fft.irfft(X * (g if x.ndim == 1 else g[:, None]), len(x), axis=0)
def sierra(fr, t, n=14): return sum(np.sin(2 * np.pi * fr * k * t) / k for k in range(1, n) if fr * k < 9000)
def compone(T, n):
    bpm, AC = BASE[n]; b = 60 / bpm; N = int(T * SR); rng = np.random.default_rng(n); L = {k: np.zeros((N, 2)) for k in ('bombo', 'caja', 'hat', 'bajo', 'pluck', 'pad', 'mel')}
    def pon(p, t0, x, pan=.5):
        i = int(t0 * SR); k = min(len(x), N - i)
        if k > 0 and i >= 0: L[p][i:i + k, 0] += x[:k] * np.cos(pan * np.pi / 2); L[p][i:i + k, 1] += x[:k] * np.sin(pan * np.pi / 2)
    s = lambda d: np.arange(int(d * SR)) / SR; compases = int(np.ceil(T / (4 * b)))
    t = s(.32); bombo = np.sin(2 * np.pi * (46 * t + 95 * .028 * (1 - np.exp(-t / .028)))) * np.exp(-t * 9) + .25 * np.exp(-t * 300) * rng.normal(size=len(t))
    t = s(.2); r = paso(rng.normal(size=len(t)), 1100, True); palma = r * (np.exp(-t * 26) + .7 * np.exp(-np.maximum(t - .012, 0) * 30) * (t > .012)) * .5
    t = s(.07); hat = paso(rng.normal(size=len(t)), 7000, True) * np.exp(-t * 70); t = s(.22); hab = paso(rng.normal(size=len(t)), 6500, True) * np.exp(-t * 17)
    ARP = [0, 2, 1, 2, 0, 1, 2, 1, 0, 2, 1, 2, 0, 2, 1, 2]; MEL = [(0, 2, 1.5), (1.5, 1, .5), (2, 2, 1), (3, 0, 1)], [(0, 1, 1), (1, 2, 1), (2, 1, .5), (2.5, 0, 1.5)]
    for c in range(compases):
        t0 = c * 4 * b; ac = AC[c % 4]; fin = t0 > T - 8 * b; lleno = c >= 2 and not fin; quiebre = c % 16 in (14, 15)
        for m in ac + (ac[0] + 12,):
            x = s(4 * b + .25); e = np.minimum(1, x / .08) * np.minimum(1, (x[-1] - x) / .25)
            for k, d in enumerate((-.09, .09)): pon('pad', t0, sierra(f(m + d), x, 9) * e * .05, .25 + .5 * k)
        for q in range(4):
            if lleno and not quiebre: pon('bombo', t0 + q * b, bombo)
            if c >= 1 and q % 2: pon('caja', t0 + q * b, palma, .5)
        for q in range(16):
            if c >= 1: pon('hat', t0 + q * b / 4, hab * .3 if q % 4 == 2 else hat * (.22 if q % 2 else .13), .62 if q % 2 else .4)
            x = s(.34); nota = ac[ARP[q]] + 12 + (12 if q % 8 in (3, 6) else 0); pon('pluck', t0 + q * b / 4, sierra(f(nota), x, 7) * np.exp(-x * 13) * np.minimum(1, x / .003) * (.16 if q % 4 == 0 else .11), .3 + .4 * (q % 2))
        if c >= 2:
            for q in range(8):
                if q == 0 or (q % 2 and not fin) or q == 6: x = s(b / 2 * .92); nota = ac[0] - 24 + (12 if q in (3, 7) else 0); nota += 12 if nota < 28 else 0; pon('bajo', t0 + q * b / 2, (np.sin(2 * np.pi * f(nota) * x) + .35 * sierra(f(nota), x, 6)) * np.minimum(1, x / .006) * np.minimum(1, (x[-1] - x) / .03) * .3)
        if c >= 4 and c % 8 >= 4 and not fin:
            for q, g, d in MEL[c % 2]: x = s(d * b + .3); pon('mel', t0 + q * b, (np.sin(2 * np.pi * f(ac[g] + 24) * x + .02 * np.sin(2 * np.pi * 5 * x)) + .3 * np.sin(4 * np.pi * f(ac[g] + 24) * x)) * np.minimum(1, x / .01) * np.exp(-x * 2.4) * .16, .55)
        if c % 8 == 7 and lleno:
            for q in range(4): pon('caja', t0 + 3 * b + q * b / 4, palma * (.25 + .15 * q), .5)
    x = np.arange(N) / SR; du = 1 - .55 * np.exp(-((x % b) / b) * 5) * ((x > 8 * b) & (x < T - 8 * b)); L['pad'] = paso(L['pad'], 2200)
    for k, d in (('pluck', .75), ('mel', .75)): z = int(d * b * SR); e = np.zeros_like(L[k]); e[z:] += L[k][:-z, ::-1] * .33; e[2 * z:] += L[k][:-2 * z] * .14; L[k] += e
    mix = .85 * L['bombo'] + .6 * L['caja'] + .55 * L['hat'] + (.8 * L['bajo'] + 1.1 * L['pad'] + 1.0 * L['pluck'] + .9 * L['mel']) * du[:, None]
    mix = np.tanh(mix / np.percentile(np.abs(mix), 99.7) * .95) * .8; return mix * (np.clip(x / .4, 0, 1) * np.clip((T - x) / 3, 0, 1))[:, None]
if __name__ == '__main__':
    v, sal, n = sys.argv[1], sys.argv[2], int(sys.argv[3]); T = float(subprocess.check_output(['ffprobe', '-v', 'error', '-select_streams', 'v', '-show_entries', 'stream=duration', '-of', 'csv=p=0', v], text=True)); m = compone(T, n); tmp = sal + '.wav'
    w = wave.open(tmp, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(m, -1, 1) * 32767).astype('<i2').tobytes()); w.close()
    subprocess.check_call(['ffmpeg', '-y', '-loglevel', 'error', '-i', v, '-i', tmp, '-map', '0:v', '-map', '1:a', '-c:v', 'copy', '-af', 'loudnorm=I=-15:TP=-1.5:LRA=9', '-ar', '48000', '-c:a', 'aac', '-b:a', '224k', '-movflags', '+faststart', sal]); os.remove(tmp)
