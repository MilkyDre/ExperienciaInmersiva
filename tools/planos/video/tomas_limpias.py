"""Tomas sueltas de 7 s, sin titulos ni musica, para pasarlas por un editor externo. python tomas_limpias.py 1|2|3 HORNEADO SALIDA"""
import sys, os, subprocess; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import videos as v, motor, salas, vivo
SEL = {1: (1, 2, 3, 5, 6), 2: (1, 2, 4, 6, 8), 3: (1, 3, 4, 7, 8)}
n, DH, OUT = int(sys.argv[1]), sys.argv[2], sys.argv[3]; d = v.V[n]; alto = d['piso'] == 'alto'; m = motor.Motor(f'{DH}/{d["piso"]}.npz', salas.ALTO if alto else salas.BAJO); m.sondas(f'{DH}/{d["piso"]}_s.npy'); os.makedirs(OUT, exist_ok=True)
if d.get('vivo'): vivo.todo_bajo(m)
for i in SEL[n]:
    sal = f'{OUT}/v{n}_t{i}.mp4'
    if os.path.exists(sal): continue
    tm = d['tomas'][i - 1]; k = 7 * v.FPS; ff = subprocess.Popen(f'ffmpeg -y -loglevel error -f rawvideo -pix_fmt rgb24 -s 1920x1080 -r 24 -i - -c:v libx264 -preset medium -crf 15 -pix_fmt yuv420p -movflags +faststart {sal}.tmp.mp4'.split(), stdin=subprocess.PIPE); solo = {}
    for q in range(k):
        o, p = v.camara(tm, q, k); pl = (.012 if o[0] < 25.6 else .612) if alto else -3.538; b = q // 8
        if b not in solo: solo = {b: m.visibles([(*v.camara(tm, min(k - 1, b * 8 + z), k), tm[4]) for z in (0, 4, 8)], pl)}
        ff.stdin.write(m.cuadro(o, p, tm[4], tm[3], plano=pl, fase=q / v.FPS + 3 + i * 9, solo=solo[b]).tobytes())
    ff.stdin.close(); ff.wait(); os.rename(sal + '.tmp.mp4', sal); print('toma', n, i, flush=True)
print('LISTO', n)
