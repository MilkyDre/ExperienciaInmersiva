"""Un solo HTML con la maqueta. Uso: python3 maqueta_web.py CARPETA_NPZ visor.min.js SALIDA.html  (visor.min.js: esbuild web/visor.js --bundle --minify)"""
import os, sys, json, base64, numpy as np
D = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, D); import escena as E; from maqueta_unity import carga
L = json.load(open(E.ROOT + '/Assets/_Project/Data/centro_planos_layout.json')); CORTO = {'Recepción inmersiva y maqueta viva': 'Recepción inmersiva', 'Navega en barco': 'Barco inmersivo'}; b = lambda a: base64.b64encode(a.tobytes()).decode(); P = []
for f, piso in (('alto', 2), ('bajo', 1)):
    V, C, T = carga(f'{sys.argv[1]}/maqueta_{f}.npz'); S = []
    for r in L['rooms']:
        if r['floor'] != piso or r['name'] == 'Bahía pirata': continue
        q = r['rects'][0] if r['id'] == 0 else max(r['rects'], key=lambda a: (a['x1'] - a['x0']) * (a['z1'] - a['z0'])); x, t = (q['x0'] + q['x1']) / 2, (q['z0'] + q['z1']) / 2; S.append(dict(nombre=CORTO.get(r['name'], r['name']), x=round(x - 24.9, 2), y=4.2 if piso == 2 else 3.8, z=round(-t + 6.9, 2)))
    P.append(dict(v=b((V * 1000).round().astype('<i2')), c=b(C), i=b(T), salas=S)); print(f, S)
h = open(D + '/web/visor.html', encoding='utf8').read().replace('/*DATOS*/', 'window.MAQUETA=' + json.dumps(dict(pisos=P), ensure_ascii=False)).replace('/*CODIGO*/', open(sys.argv[2], encoding='utf8').read().replace('</script', '<\\/script')); open(sys.argv[3], 'w', encoding='utf8').write(h); print(len(h) // 1024, 'KB')
