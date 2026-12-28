"""Lista los muebles de una escena con su posicion en el plano: python3 inventario.py [escena] [filtro]"""
import sys, os, numpy as np, escena as E
def lista(ruta):
    r = E.read(ruta); G = E.guids(); o = []
    for i, b in r['bl'].items():
        if b['cls'] != 1001: continue
        for t, mm in E.mods_of(b['body']).items():
            if 'm_LocalPosition.x' in mm:
                v = lambda k, d=0: float(mm.get(k, (d,))[0]); R = E.quat([v('m_LocalRotation.' + a) for a in 'xyzw'])
                o.append((r['pth'](E.fid(E.field(b['body'], 'm_TransformParent'))), os.path.basename(G.get(E.guid(E.field(b['body'], 'm_SourcePrefab')), '?')).split('.')[0], i, v('m_LocalPosition.x'), v('m_LocalPosition.y'), -v('m_LocalPosition.z'), np.degrees(np.arctan2(R[0, 2], R[2, 2])) % 360, v('m_LocalScale.x', 1)))
    return o
if __name__ == '__main__':
    f = sys.argv[2] if len(sys.argv) > 2 else ''
    for p, n, i, x, y, t, a, s in sorted(lista(E.ROOT + '/Assets/_Project/Scenes/' + (sys.argv[1] if len(sys.argv) > 1 else 'Centro_Tour') + '.unity')):
        if f in p: print(p.split('/')[-1][:14], n, i, '(%.2f, %.2f, t%.2f) y%.0f s%.2f' % (x, y, t, a, s))
